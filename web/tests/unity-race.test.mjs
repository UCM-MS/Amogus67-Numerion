import assert from 'node:assert/strict';
import { createTestD1 } from './d1-adapter.mjs';
import { createUnityOnlineApi } from '../worker/unity-online.mjs';
import { canyonRaceLayoutVersion, gateCrossing, raceGateSpawn, raceLayoutVersion, raceTracks } from '../worker/unity-race-tracks.mjs';

let time = 1793620800000;
const db = createTestD1();
// Two independent Worker handlers share the database; no race state lives in an isolate.
const apis = [0, 1].map(() => createUnityOnlineApi({ now: () => time }));
const looks = {
  Host: { skin: 2, outfit: 5, hair: 1, accessory: 6, pet: 'ratio', petGear: 2 },
  Priateľ: { skin: 4, outfit: 8, hair: 3, accessory: 3, pet: 'bolt', petGear: 1 },
};
const presence = name => ({ name, ...looks[name], party: ['ember'], x: 0, y: 0, z: 12, yaw: 0 });
const rider = (race, player) => race.players.find(p => p.id === player.identityId);

function assertRaceLook(room, player) {
  const entry = rider(room.race, player);
  assert.ok(entry, 'racer is part of the shared grid');
  const peer = room.players.find(p => p.id === entry.id);
  assert.ok(peer, 'grid ID resolves to an authenticated room peer');
  assert.equal(peer.name, player.name);
  for (const [field, value] of Object.entries(looks[player.name])) {
    assert.equal(peer[field], value, `race room retains ${player.name}'s ${field}`);
  }
}

async function request(path, data, player, expected = 200) {
  const headers = { 'Content-Type': 'application/json' };
  if (player) headers.Authorization = 'Bearer ' + player.identityToken;
  const response = await apis[player?.isolate || 0](new Request('https://game.test/api/unity/' + path,
    { method: 'POST', headers, body: JSON.stringify(data) }), { DB: db });
  const result = await response.json();
  assert.equal(response.status, expected, path + ' ' + JSON.stringify(result));
  return result;
}

async function profile(name, isolate) {
  const result = await request('profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: name } }) }, null, 201);
  return { ...result, isolate, name, sequence: 0 };
}

const gatePoint = (gate, forward, sideways = 0) => ({ x: gate.x + gate.dx * forward + gate.dz * sideways,
  y: gate.y + .12, z: gate.z + gate.dz * forward - gate.dx * sideways, yaw: 90 });

try {
  const host = await profile('Host', 0), friend = await profile('Priateľ', 1), outside = await profile('Niekto', 1);
  const code = (await request('rooms/create', { presence: presence(host.name) }, host)).room.code;
  await request('rooms/join', { code, presence: presence(friend.name) }, friend);
  let selectedLayout = raceLayoutVersion;
  const command = (kind, player, data = {}, expected) => request('race/' + kind,
    { code, layoutVersion: selectedLayout, ...data }, player, expected);
  const pulse = (player, race, pose = null, sequence = ++player.sequence) => request('rooms/pulse', { code, sequence,
    presence: pose ? { ...presence(player.name), ...pose } : presence(player.name),
    ...(pose ? { racePose: { layoutVersion: race.layoutVersion, ...pose, raceId: race.id } } : {}),
  }, player);
  function assertLayoutMismatch(result) {
    assert.equal(result.error, 'race_layout_mismatch');
    assert.match(result.message, /^Obnov Numerion na verziu 0\.36/);
  }

  await command('create', outside, { track: 0, kart: 0 }, 404);
  await command('create', host, { track: raceTracks.length, kart: 0 }, 400);
  assert.equal((await command('create', host, { track: 3, kart: 0 }, 409)).error, 'race_layout_mismatch',
    'a legacy client cannot accidentally create the canyon');
  assertLayoutMismatch(await command('create', host, { track: 0, kart: 0, layoutVersion: undefined }, 409));

  for (const [trackIndex, track] of raceTracks.entries()) {
    selectedLayout = track.layoutVersion;
    const gates = track.gates;
    for (const gate of gates) {
      const index = gates.indexOf(gate), before = gatePoint(gate, -.4), after = gatePoint(gate, .4);
      assert.ok(Math.abs(gateCrossing(track, index, before, after) - .5) < 1e-8);
      assert.equal(gateCrossing(track, index, after, before), null, 'backward crossing');
      assert.equal(gateCrossing(track, index, gatePoint(gate, -.4, track.width + .5), gatePoint(gate, .4, track.width + .5)), null);
    }

    let race = (await command('create', host, { track: trackIndex, kart: 1 })).room.race;
    const id = race.id;
    assert.equal(race.status, 'lobby'); assert.equal(race.hostId, host.identityId); assert.equal(race.track, trackIndex);
    assert.equal(race.layoutVersion, selectedLayout);
    assertLayoutMismatch(await command('join', friend, { raceId: id, kart: 3, layoutVersion: 35 }, 409));
    if (selectedLayout === canyonRaceLayoutVersion) {
      assert.equal((await command('join', friend, { raceId: id, kart: 3, layoutVersion: raceLayoutVersion }, 409)).error,
        'race_layout_mismatch', 'the canyon rejects a known legacy client too');
    }
    assertLayoutMismatch(await command('start', host, { raceId: id, layoutVersion: undefined }, 409));
    await command('create', friend, { track: trackIndex, kart: 0 }, 409);
    await command('start', host, { raceId: id }, 409);
    await command('join', friend, { raceId: id, kart: 4 }, 400);
    race = (await command('join', friend, { raceId: id, kart: 3 })).room.race;
    assert.equal(rider(race, friend).kart, 3);
    await command('start', friend, { raceId: id }, 403);
    await request('battle/challenge', { code, targetId: host.identityId }, friend, 409);
    await request('battle/accept', { code, battleId: 'race:' + code }, host, 400);

    const started = (await command('start', host, { raceId: id })).room;
    race = started.race;
    assert.equal(started.battle, null, 'race state does not appear in the existing battle flow');
    assert.equal(race.startAt, time + 4500);
    assert.equal(race.status, 'running');
    assert.equal(rider(race, host).grid, 0); assert.equal(rider(race, friend).grid, 1);
    assertRaceLook(started, host);
    assertRaceLook(started, friend);
    assert.equal(Math.hypot(rider(race, host).x - rider(race, friend).x, rider(race, host).z - rider(race, friend).z).toFixed(3), '3.000');
    time += 125;
    const preStart = (await pulse(host, race, gatePoint(gates[1], .6))).room;
    assert.equal(rider(preStart.race, host).nextGate, 1, 'countdown rejects movement');
    assert.equal(preStart.players.find(p => p.id === host.identityId).z, 12, 'race pose does not move the academy avatar');
    time = race.startAt + 125;
    let hostPosition = raceGateSpawn(gates[0], 0);
    const friendPosition = raceGateSpawn(gates[0], 1);
    const oldPose = (await request('rooms/pulse', { code, sequence: ++friend.sequence, presence: presence(friend.name),
      racePose: { ...gatePoint(gates[0], -.5, 1.5), raceId: race.id,
        layoutVersion: selectedLayout === canyonRaceLayoutVersion ? raceLayoutVersion : 35 },
    }, friend)).room.race;
    assert.equal(rider(oldPose, friend).x, friendPosition.x, 'old race poses cannot alter a current-layout race');
    assert.equal(rider(oldPose, friend).z, friendPosition.z);
    const skipped = await pulse(host, race, gatePoint(gates[3], .6));
    assert.equal(rider(skipped.room.race, host).nextGate, 1, 'distant or out-of-order gate cannot advance the race');
    let recovery = 0, itemUse = 0;

    async function moveTo(end) {
      const start = hostPosition;
      const steps = Math.max(1, Math.ceil(Math.hypot(end.x - start.x, end.z - start.z) / 1.25));
      for (let i = 1; i <= steps; i++) {
        const t = i / steps;
        hostPosition = { x: start.x + (end.x - start.x) * t, y: end.y,
          z: start.z + (end.z - start.z) * t, yaw: end.yaw, recovery, itemUse };
        time += 125;
        race = (await pulse(host, race, hostPosition)).room.race;
        if (i % 5 === 1) {
          const peerView = await pulse(friend, race, friendPosition);
          assert.equal(peerView.room.race.id, id, 'peer sees the same race through another Worker instance');
          assert.equal(peerView.room.race.startAt, started.race.startAt);
          assertRaceLook(peerView.room, host);
          assertRaceLook(peerView.room, friend);
        }
      }
    }

    for (let lap = 1; lap <= 2; lap++) {
      for (const index of [1, 2, 3, 0]) {
        await moveTo(gatePoint(gates[index], -.75));
        assert.equal(rider(race, host).nextGate, index);
        await moveTo(gatePoint(gates[index], .75));
        assert.equal(rider(race, host).nextGate, (index + 1) % gates.length);
        if (index === 1 || index === 2) {
          const item = rider(race, host).item;
          assert.ok(Number.isInteger(item) && item >= 1 && item <= (selectedLayout === canyonRaceLayoutVersion ? 6 : 5),
            'crossing center gives an item supported by the track');
          itemUse++;
          await moveTo(hostPosition);
          assert.equal(rider(race, host).item, 0); assert.equal(rider(race, host).lastItem, item);
          assert.equal(rider(race, host).itemUsed, itemUse);
          await moveTo(hostPosition);
          assert.equal(rider(race, host).itemUsed, itemUse, 'duplicate request cannot reapply an item');
        }
        if (lap === 1 && index === 1) {
          recovery++;
          await moveTo(hostPosition);
          assert.equal(rider(race, host).penaltyMs, 2000);
          await moveTo(hostPosition);
          assert.equal(rider(race, host).penaltyMs, 2000, 'a repeated recovery is idempotent');
        }
      }
      assert.equal(rider(race, host).lap, 2);
    }

    const finisher = rider(race, host);
    assert.ok(finisher.finishedAt > race.startAt);
    assert.equal(finisher.timeMs, finisher.finishedAt - race.startAt + 2000);
    assert.equal(finisher.itemUsed, 4, 'item pickups reset for the second lap');
    assert.equal(race.status, 'running', 'first finisher does not end the peer run');
    if (trackIndex === 2) {
      // The other participant keeps driving on the same shared clock after the first finish.
      let position = friendPosition;
      for (const gate of [1, 2, 3, 0, 1, 2, 3, 0]) {
        const itemGate = gate === 1 || gate === 2;
        for (const offset of [-.75, .75]) {
          const end = gatePoint(gates[gate], offset, itemGate ? 2.35 : 0), start = position;
          const steps = Math.ceil(Math.hypot(end.x - start.x, end.z - start.z) / 1.5);
          for (let i = 1; i <= steps; i++) {
            const t = i / steps;
            position = { x: start.x + (end.x - start.x) * t, y: end.y,
              z: start.z + (end.z - start.z) * t, yaw: end.yaw };
            time += 125;
            race = (await pulse(friend, race, position)).room.race;
            if (i % 6 === 1) await pulse(host, race);
          }
        }
        if (itemGate) {
          assert.equal(rider(race, friend).nextGate, (gate + 1) % gates.length,
            'a rider in the outer lane still passes the checkpoint');
          assert.equal(rider(race, friend).item, 0, 'only the center lane collects a race item');
        }
      }
      assert.equal(race.status, 'finished');
      assert.equal(rider(race, friend).abandoned, false);
      assert.ok(rider(race, friend).timeMs > finisher.timeMs);
      assert.equal(rider(race, host).timeMs, finisher.timeMs);
    } else {
      const last = (await command('leave', friend, { raceId: id })).room.race;
      assert.equal(last.status, 'finished'); assert.equal(rider(last, friend).abandoned, true);
      assert.equal(rider(last, host).timeMs, finisher.timeMs);
    }
  }

  selectedLayout = raceLayoutVersion;
  const lobby = (await command('create', host, { track: 0, kart: 0 })).room.race;
  const cancelled = (await command('leave', host, { raceId: lobby.id })).room.race;
  assert.equal(cancelled.status, 'cancelled');
  const fresh = (await command('create', friend, { track: 2, kart: 0 })).room.race;
  assert.notEqual(fresh.id, lobby.id);
  await command('join', host, { raceId: lobby.id, kart: 0 }, 409);

  const { state_json: stored } = await db.prepare('SELECT state_json FROM unity_battles WHERE id=?').bind('race:' + code).first();
  const legacy = JSON.parse(stored);
  delete legacy.layoutVersion;
  await db.prepare('UPDATE unity_battles SET state_json=? WHERE id=?').bind(JSON.stringify(legacy), 'race:' + code).run();
  const campus = (await pulse(host, legacy)).room;
  assert.equal(campus.race, null, 'a pending lobby from old geometry is hidden and retired');
  assert.equal(campus.players.length, 2, 'old clients can still see peers on campus');
  const retired = await db.prepare('SELECT status FROM unity_battles WHERE id=?').bind('race:' + code).first('status');
  assert.equal(retired, 'race_cancelled');
  const replacement = (await command('create', host, { track: 1, kart: 0 })).room.race;
  assert.notEqual(replacement.id, legacy.id);
  assert.equal(replacement.layoutVersion, raceLayoutVersion);

  // Seed held items in the test database to exercise every combat outcome independently of the RNG.
  async function holdItem(player, item) {
    const { state_json } = await db.prepare('SELECT state_json FROM unity_battles WHERE id=?').bind('race:' + code).first();
    const state = JSON.parse(state_json);
    rider(state, player).item = item;
    await db.prepare('UPDATE unity_battles SET state_json=? WHERE id=?').bind(JSON.stringify(state), 'race:' + code).run();
  }

  await command('join', friend, { raceId: replacement.id, kart: 0 });
  let hazardRace = (await command('start', host, { raceId: replacement.id })).room.race;
  time = hazardRace.startAt;
  const hazardStart = raceTracks[1].gates[0];
  const lane = (forward, sideways = 0) => ({ ...gatePoint(hazardStart, forward, sideways), yaw: raceGateSpawn(hazardStart).yaw });
  async function moveHazardRider(player, pose, elapsed = 125) {
    time += elapsed;
    hazardRace = (await pulse(player, hazardRace, pose)).room.race;
  }

  await holdItem(host, 4);
  await moveHazardRider(host, { ...lane(4), itemUse: 1, shieldUntil: time + 9000, slowUntil: time + 9000 });
  const [firstTrap] = hazardRace.traps;
  assert.equal(firstTrap.ownerId, host.identityId);
  assert.equal(firstTrap.armedAt, time + 400);
  assert.equal(firstTrap.expiresAt, time + 12000);
  assert.ok(Math.hypot(firstTrap.x - lane(2.65).x, firstTrap.z - lane(2.65).z) < 1e-8, 'trap drops behind the accepted pose');
  assert.equal(rider(hazardRace, host).lastItem, 4);
  assert.equal(rider(hazardRace, host).shieldUntil, 0, 'a client cannot grant itself a shield');
  assert.equal(rider(hazardRace, host).slowUntil, 0);
  await moveHazardRider(friend, lane(.95));
  await moveHazardRider(friend, lane(4.35));
  assert.equal(hazardRace.traps[0].id, firstTrap.id, 'crossing before arming does not consume a trap');
  assert.equal(rider(hazardRace, host).kartBumps, 0, 'start grace prevents grid contact during launch');
  assert.equal(rider(hazardRace, friend).kartBumps, 0);
  await moveHazardRider(host, { ...lane(2.65), itemUse: 1 }, 175);
  assert.equal(rider(hazardRace, host).trapHits, 0, 'a trap never hits its owner');
  assert.equal(rider(hazardRace, host).itemUsed, 1, 'retries cannot drop another trap');

  await holdItem(friend, 3);
  await moveHazardRider(friend, { ...lane(4.35), itemUse: 1 });
  assert.equal(rider(hazardRace, friend).shieldUntil, time + 6000);
  await moveHazardRider(friend, lane(.95));
  assert.equal(hazardRace.traps.length, 0, 'a swept crossing consumes the trap even if neither pose lies inside its radius');
  assert.equal(rider(hazardRace, friend).shieldUntil, 0);
  assert.equal(rider(hazardRace, friend).trapBlocks, 1);
  assert.equal(rider(hazardRace, friend).trapHits, 0);
  assert.equal(rider(hazardRace, friend).slowUntil, 0, 'a shield prevents the slow');

  await holdItem(host, 4);
  await moveHazardRider(host, { ...lane(4), itemUse: 2 });
  assert.ok(hazardRace.traps[0].id > firstTrap.id, 'trap ids do not repeat after consumption');
  await moveHazardRider(friend, { ...lane(.95), yaw: lane(.95).yaw + 1 }, 450);
  await moveHazardRider(friend, lane(4.35));
  assert.equal(hazardRace.traps.length, 0);
  assert.equal(rider(hazardRace, friend).trapHits, 1);
  assert.equal(rider(hazardRace, friend).slowUntil, time + 1650);
  await moveHazardRider(friend, lane(.95));
  assert.equal(rider(hazardRace, friend).trapHits, 1, 'the consumed trap cannot hit twice');

  await holdItem(host, 4);
  await moveHazardRider(host, { ...lane(4), itemUse: 3 });
  assert.equal(hazardRace.traps.length, 1);
  await moveHazardRider(friend, lane(.95), 12000);
  assert.equal(hazardRace.traps.length, 0, 'expired traps are removed from shared snapshots');
  assert.equal(rider(hazardRace, friend).trapHits, 1);

  await moveHazardRider(host, lane(6));
  await holdItem(friend, 3);
  await moveHazardRider(friend, { ...lane(2), itemUse: 2 }, 350);
  const hostBumps = rider(hazardRace, host).kartBumps, friendBumps = rider(hazardRace, friend).kartBumps;
  const shieldUntil = rider(hazardRace, friend).shieldUntil;
  await moveHazardRider(friend, lane(7.2), 250);
  assert.equal(rider(hazardRace, host).kartBumps, hostBumps + 1, 'swept contact reaches the parked kart');
  assert.equal(rider(hazardRace, friend).kartBumps, friendBumps + 1, 'both participants see one bump');
  assert.equal(rider(hazardRace, host).bumpUntil, time + 380);
  assert.equal(rider(hazardRace, friend).bumpUntil, time + 380);
  const hostBump = rider(hazardRace, host), friendBump = rider(hazardRace, friend);
  assert.ok(Math.abs(Math.hypot(hostBump.bumpX, hostBump.bumpZ) - 1) < 1e-8, 'a head-on overlap has a finite unit normal');
  assert.ok(Math.abs(Math.hypot(friendBump.bumpX, friendBump.bumpZ) - 1) < 1e-8);
  assert.ok(Math.abs(hostBump.bumpX + friendBump.bumpX) < 1e-8 && Math.abs(hostBump.bumpZ + friendBump.bumpZ) < 1e-8,
    'both karts get opposite away directions for the same contact');
  assert.equal(rider(hazardRace, friend).shieldUntil, shieldUntil, 'gentle contact cannot spend the item shield');
  assert.equal(rider(hazardRace, friend).slowUntil < time, true, 'contact is shorter than the attack slow');
  assert.equal(rider(hazardRace, friend).x, lane(7.2).x, 'contact does not teleport either kart');
  await moveHazardRider(friend, lane(4.5));
  assert.equal(rider(hazardRace, host).kartBumps, hostBumps + 1, 'contact cooldown prevents repeat bumps');

  await moveHazardRider(host, { ...lane(.75), recovery: 1 }, 1000);
  await moveHazardRider(friend, lane(.65), 250);
  assert.equal(rider(hazardRace, host).recovery, 1);
  assert.equal(rider(hazardRace, host).kartBumps, hostBumps + 1, 'a rescued rider cannot be bumped at the checkpoint');
  await moveHazardRider(friend, lane(5), 550);

  await holdItem(host, 5);
  await moveHazardRider(host, { ...lane(.75), recovery: 1, itemUse: 4 });
  assert.equal(rider(hazardRace, host).lastItem, 5);
  assert.equal(rider(hazardRace, friend).pulseBlocks, 1);
  assert.equal(rider(hazardRace, friend).pulseHits, 0);
  assert.equal(rider(hazardRace, friend).shieldUntil, 0, 'the pulse spends one shield instead of slowing');

  await holdItem(host, 5);
  await moveHazardRider(host, { ...lane(.75), recovery: 1, itemUse: 5 });
  assert.equal(rider(hazardRace, friend).pulseHits, 1);
  assert.equal(rider(hazardRace, friend).slowUntil, time + 1650);
  await moveHazardRider(host, { ...lane(.75), recovery: 1, itemUse: 5 });
  assert.equal(rider(hazardRace, friend).pulseHits, 1, 'duplicate pulse request cannot hit twice');

  await moveHazardRider(friend, lane(5, 2));
  await holdItem(host, 5);
  await moveHazardRider(host, { ...lane(.75), recovery: 1, itemUse: 6 });
  assert.equal(rider(hazardRace, friend).pulseHits, 1, 'pulse misses a kart outside the lane');
  await moveHazardRider(friend, lane(12, 0), 500);
  await holdItem(host, 5);
  await moveHazardRider(host, { ...lane(.75), recovery: 1, itemUse: 7 });
  assert.equal(rider(hazardRace, friend).pulseHits, 1, 'pulse misses a kart beyond its range');

  await command('leave', host, { raceId: hazardRace.id });
  await command('leave', friend, { raceId: hazardRace.id });
  selectedLayout = canyonRaceLayoutVersion;
  let canyon = (await command('create', host, { track: 3, kart: 0 })).room.race;
  await command('join', friend, { raceId: canyon.id, kart: 1 });
  canyon = (await command('start', host, { raceId: canyon.id })).room.race;
  const canyonStart = raceTracks[3].gates[0];
  const canyonLane = forward => ({ ...gatePoint(canyonStart, forward), yaw: raceGateSpawn(canyonStart).yaw });
  async function canyonMove(player, forward, itemUse, elapsed = 125) {
    time += elapsed;
    canyon = (await pulse(player, canyon, { ...canyonLane(forward), itemUse })).room.race;
  }

  time = canyon.startAt + 1100;
  await holdItem(friend, 3);
  await canyonMove(friend, 5, 1);
  const shield = rider(canyon, friend).shieldUntil;
  assert.ok(shield > time, 'shield is active before the magnet check');
  await holdItem(friend, 2);
  await holdItem(host, 6);
  await canyonMove(host, 1, 1);
  assert.equal(rider(canyon, host).item, 0, 'magnet is spent even without a target');
  assert.equal(rider(canyon, friend).item, 2, 'shield protects the held item');
  assert.equal(rider(canyon, friend).shieldUntil, shield, 'magnet does not consume a shield');

  await holdItem(host, 6);
  await canyonMove(host, 1, 2, 6100);
  assert.equal(rider(canyon, host).lastItem, 6);
  assert.equal(rider(canyon, host).item, 2, 'magnet transfers the item once');
  assert.equal(rider(canyon, friend).item, 0);
  await canyonMove(host, 1, 2);
  assert.equal(rider(canyon, host).item, 2, 'retry cannot consume the stolen item');
  await canyonMove(friend, 12, 1, 500);
  await holdItem(friend, 1);
  await holdItem(host, 6);
  await canyonMove(host, 1, 3);
  assert.equal(rider(canyon, friend).item, 1, 'magnet cannot reach beyond eight meters');
  assert.equal(rider(canyon, host).item, 0);
  console.log('UNITY_RACE_ONLINE_PASS: all four courses, shared clock, random pickups, authoritative shields, traps, pulses, magnet and contacts, two finishers, and old-layout isolation.');
} finally { db.close(); }
