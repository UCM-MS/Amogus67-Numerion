import assert from 'node:assert/strict';
import test from 'node:test';
import { createTestD1 } from './d1-adapter.mjs';
import { createUnityOnlineApi } from '../worker/unity-online.mjs';
import { gateCrossing, raceGateSpawn, raceItemBoxCrossing, raceLayoutVersion, raceTracks } from '../worker/unity-race-tracks.mjs';

const track = raceTracks[0];
const protocol = { layoutVersion: raceLayoutVersion, itemRulesVersion: 1 };
const gatePoint = (gate, forward, sideways = 0) => ({ x: gate.x + gate.dx * forward + gate.dz * sideways,
  y: gate.y + .12, z: gate.z + gate.dz * forward - gate.dx * sideways, yaw: raceGateSpawn(gate).yaw });
const playerState = (race, player) => race.players.find(rider => rider.id === player.identityId);

async function room(t, names) {
  let now = 1793620800000;
  const db = createTestD1();
  t.after(() => db.close());
  const handlers = names.map(() => createUnityOnlineApi({ now: () => now }));
  const presence = name => ({ name, x: 0, y: 0, z: 12, yaw: 0 });
  let code, race;

  async function post(path, data, player, status = 200) {
    const headers = { 'Content-Type': 'application/json' };
    if (player) headers.Authorization = 'Bearer ' + player.identityToken;
    const response = await handlers[player?.handler ?? 0](new Request('https://game.test/api/unity/' + path,
      { method: 'POST', headers, body: JSON.stringify(data) }), { DB: db });
    const result = await response.json();
    assert.equal(response.status, status, path + ' ' + JSON.stringify(result));
    return result;
  }

  const players = [];
  for (const [handler, name] of names.entries()) {
    const result = await post('profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: name } }) }, null, 201);
    players.push({ ...result, name, handler, sequence: 0 });
  }
  code = (await post('rooms/create', { presence: presence(players[0].name) }, players[0])).room.code;
  for (const player of players.slice(1)) await post('rooms/join', { code, presence: presence(player.name) }, player);

  async function command(action, player, fields, status = 200) {
    const result = await post('race/' + action, { code, raceId: race?.id, ...fields }, player, status);
    if (result.room?.race) race = result.room.race;
    return status === 200 ? race : result;
  }

  async function pulse(player, pose) {
    return (await post('rooms/pulse', { code, sequence: ++player.sequence, presence: presence(player.name),
      ...(pose ? { racePose: { ...pose, raceId: race.id, layoutVersion: protocol.layoutVersion } } : {}) }, player)).room.race;
  }

  async function grant(player, item) {
    // Seed specific rare items in the ordinary race row so combat assertions do not depend on luck.
    const id = 'race:' + code;
    const row = await db.prepare('SELECT state_json FROM unity_battles WHERE id=?').bind(id).first();
    const state = JSON.parse(row.state_json);
    const rider = playerState(state, player);
    rider.item = item;
    rider.itemSerial++;
    await db.prepare('UPDATE unity_battles SET state_json=?,revision=revision+1 WHERE id=?').bind(JSON.stringify(state), id).run();
    return rider.itemSerial;
  }

  return { players, command, pulse, grant, now: () => now, advance: ms => { now += ms; } };
}

test('enhanced rooms require item capability, while legacy rooms accept newer clients', async t => {
  const game = await room(t, ['Host', 'Guest']);
  const [host, guest] = game.players;
  const legacy = { layoutVersion: raceLayoutVersion };
  assert.equal((await game.command('create', host, { ...protocol, itemRulesVersion: 2, track: 0, kart: 0 }, 409)).error, 'race_items_mismatch');
  const oldRace = await game.command('create', host, { ...legacy, track: 0, kart: 0 });
  assert.equal(oldRace.itemRulesVersion, undefined);
  assert.equal(oldRace.boxReadyAt, undefined);
  await game.command('join', guest, { ...protocol, kart: 1 });
  await game.command('leave', host, {});
  await game.command('create', host, { ...protocol, track: 0, kart: 0 });
  assert.equal((await game.command('join', guest, { ...legacy, kart: 1 }, 409)).error, 'race_items_mismatch');
  await game.command('join', guest, { ...protocol, kart: 1 });
  assert.equal((await game.command('start', host, legacy, 409)).error, 'race_items_mismatch');
  assert.equal((await game.command('start', host, protocol)).itemRulesVersion, 1);
});

test('the two physical item rows have independent lane centers and dead space between crates', () => {
  for (const track of raceTracks) {
    for (const gateIndex of [1, 2]) {
      const gate = track.gates[gateIndex];
      for (const [lateral, lane] of [[-1.4, 0], [0, 1], [1.4, 2], [-.7, -1], [.7, -1], [2.1, -1]]) {
        const before = gatePoint(gate, -.45, lateral), after = gatePoint(gate, .45, lateral);
        const fraction = gateCrossing(track, gateIndex, before, after);
        assert.notEqual(fraction, null);
        assert.equal(raceItemBoxCrossing(track, gateIndex, before, after, fraction), lane < 0 ? -1 : (gateIndex - 1) * 3 + lane);
      }
    }
  }
});

test('a shared pickup depletes one exact box, resolves concurrent grabs once, and respawns on time', async t => {
  const game = await room(t, ['Host', 'Same lane', 'Next lane', 'Late racer']);
  const [host, sameLane, nextLane, late] = game.players;
  await game.command('create', host, { ...protocol, track: 0, kart: 0 });
  for (const player of game.players.slice(1)) await game.command('join', player, { ...protocol, kart: 1 });
  const grid = await game.command('start', host, protocol);
  assert.deepEqual(grid.boxReadyAt, [0, 0, 0, 0, 0, 0]);
  game.advance(grid.startAt - game.now());

  const gate = track.gates[1];
  const lanes = [0, 0, 1.4, .7];
  const positions = game.players.map(player => playerState(grid, player));
  const goals = lanes.map(side => gatePoint(gate, -.45, side));
  const steps = Math.ceil(Math.max(...positions.map((p, i) => Math.hypot(p.x - goals[i].x, p.z - goals[i].z))) / 1.5);
  for (let i = 1; i <= steps; i++) {
    game.advance(125);
    for (const [index, player] of game.players.entries()) {
      const start = positions[index], end = goals[index], amount = i / steps;
      await game.pulse(player, { ...end, x: start.x + (end.x - start.x) * amount, z: start.z + (end.z - start.z) * amount });
    }
  }

  game.advance(125);
  await Promise.all([host, sameLane].map(player => game.pulse(player, gatePoint(gate, .45))));
  const afterCenter = await game.pulse(host);
  const firstReadyAt = game.now() + 3500;
  assert.deepEqual(afterCenter.boxReadyAt, [0, firstReadyAt, 0, 0, 0, 0]);
  const sameLaneResults = [host, sameLane].map(player => playerState(afterCenter, player));
  assert.equal(sameLaneResults.filter(rider => rider.item > 0).length, 1);
  assert.equal(sameLaneResults.find(rider => rider.item > 0).itemBox, 1);
  assert.equal(sameLaneResults.find(rider => !rider.item).itemSerial, 0);

  game.advance(125);
  const afterSide = await game.pulse(nextLane, gatePoint(gate, .45, 1.4));
  assert.equal(playerState(afterSide, nextLane).itemBox, 2);
  assert.deepEqual(afterSide.boxReadyAt, [0, firstReadyAt, game.now() + 3500, 0, 0, 0]);

  game.advance(firstReadyAt - game.now());
  await game.pulse(late, gatePoint(gate, -.45));
  game.advance(125);
  const respawn = await game.pulse(late, gatePoint(gate, .45));
  assert.equal(playerState(respawn, late).itemBox, 1);
  assert.equal(respawn.boxReadyAt[1], game.now() + 3500);
  assert.equal(respawn.boxReadyAt[0], 0);
});

test('double shield blocks two pulses and the spring clears slow only for a matching item serial', async t => {
  const game = await room(t, ['Host', 'Guest']);
  const [host, guest] = game.players;
  await game.command('create', host, { ...protocol, track: 0, kart: 0 });
  await game.command('join', guest, { ...protocol, kart: 1 });
  const grid = await game.command('start', host, protocol);
  game.advance(grid.startAt - game.now() + 1100);
  const gate = track.gates[0], origin = gatePoint(gate, 1), target = gatePoint(gate, 5);
  await game.pulse(host, origin);
  const shieldSerial = await game.grant(guest, 8);
  let race = await game.pulse(guest, { ...target, itemUse: 1, itemSerial: shieldSerial });
  const shieldUntil = game.now() + 6000;
  assert.equal(playerState(race, guest).shieldUntil, shieldUntil);
  assert.equal(playerState(race, guest).shieldCharges, 2);

  for (let strike = 1; strike <= 3; strike++) {
    game.advance(125);
    const itemSerial = await game.grant(host, 5);
    race = await game.pulse(host, { ...origin, itemUse: strike, itemSerial });
    const defended = playerState(race, guest);
    assert.equal(defended.pulseBlocks, Math.min(strike, 2));
    assert.equal(defended.shieldCharges, Math.max(0, 2 - strike));
    assert.equal(defended.shieldUntil, strike === 1 ? shieldUntil : 0);
    assert.equal(defended.pulseHits, strike === 3 ? 1 : 0);
  }

  const springSerial = await game.grant(guest, 7);
  const expectedSlow = game.now() + 1650;
  game.advance(125);
  race = await game.pulse(guest, { ...target, itemUse: 2, itemSerial: shieldSerial });
  assert.equal(playerState(race, guest).item, 7);
  assert.equal(playerState(race, guest).slowUntil, expectedSlow);
  game.advance(125);
  race = await game.pulse(guest, { ...target, itemUse: 2, itemSerial: springSerial });
  assert.equal(playerState(race, guest).slowUntil, 0);
  assert.equal(playerState(race, guest).lastItem, 7);
  assert.equal(playerState(race, guest).itemUsed, 2);
  game.advance(125);
  race = await game.pulse(guest, { ...target, itemUse: 2, itemSerial: springSerial });
  assert.equal(playerState(race, guest).itemUsed, 2);
});
