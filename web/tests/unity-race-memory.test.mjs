import assert from 'node:assert/strict';
import test from 'node:test';
import { createInMemoryRaceMatch } from '../worker/unity-race.mjs';
import { raceLayoutVersion, raceTracks } from '../worker/unity-race-tracks.mjs';
import { createUnityOnlineApi } from '../worker/unity-online.mjs';
import { createTestD1 } from './d1-adapter.mjs';

const START = 1793620800000;
const rider = (race, id) => race.players.find(player => player.id === id);

test('in-memory races enforce countdown, membership, revisions and expiry', () => {
  const host = 'host', guest = 'guest';
  assert.throws(() => createInMemoryRaceMatch({ hostId: host, hostName: 'Host', track: raceTracks.length, kart: 0, now: START }),
    { code: 'invalid_race_choice' });
  const race = createInMemoryRaceMatch({ hostId: host, hostName: 'Host', track: 0, kart: 0, now: START });
  assert.throws(() => race.start(host, START), { code: 'race_waiting' });
  assert.throws(() => race.join(guest, 'Guest', 4, START), { code: 'invalid_race_choice' });
  race.join(guest, 'Guest', 1, START);
  assert.throws(() => race.start(guest, START), { code: 'race_host_only' });
  const grid = race.start(host, START);
  const position = rider(grid, host);
  const pose = { raceId: grid.id, layoutVersion: raceLayoutVersion,
    x: position.x + .25, y: position.y, z: position.z, yaw: position.yaw };
  assert.equal(grid.startAt, START + 4500);
  assert.equal(race.pulse(host, pose, 1, grid.startAt - 1), false);
  assert.equal(race.pulse('outside', pose, 1, grid.startAt + 80), false);
  assert.equal(race.pulse(host, { ...pose, layoutVersion: raceLayoutVersion - 1 }, 1, grid.startAt + 80), false);
  assert.equal(race.pulse(host, pose, 0, grid.startAt + 80), false);
  assert.equal(race.pulse(host, { ...pose, x: pose.x + 40 }, 1, grid.startAt + 80), false);
  assert.equal(race.view(grid.startAt + 80).revision, grid.revision);
  assert.equal(race.pulse(host, pose, 1, grid.startAt + 80), true);
  assert.equal(race.pulse(host, { ...pose, x: pose.x + .1 }, 1, grid.startAt + 160), false);
  const snapshot = race.view(grid.startAt + 160);
  assert.equal(snapshot.revision, grid.revision + 1);
  assert.equal(rider(snapshot, host).x, pose.x);
  assert.equal(rider(snapshot, host).poseAt, grid.startAt + 80);
  rider(snapshot, host).x = -9999;
  assert.equal(rider(race.view(grid.startAt + 160), host).x, pose.x, 'snapshot does not expose mutable state');
  assert.throws(() => race.join('late', 'Late', 1, grid.startAt + 160), { code: 'race_not_open' });
  assert.equal(rider(race.leave(host, grid.startAt + 200), host).abandoned, true);
  assert.equal(race.pulse(host, pose, 2, grid.startAt + 250), false);
  const completed = race.leave(guest, grid.startAt + 300);
  assert.equal(completed.status, 'finished');
  assert.equal(race.view(grid.startAt + 120300), null, 'completed results expire');
});

test('HTTP and in-memory races use the same grid and gate progression', async () => {
  let now = START;
  const db = createTestD1();
  const http = createUnityOnlineApi({ now: () => now });
  async function post(path, data, profile, status = 200) {
    const headers = { 'Content-Type': 'application/json' };
    if (profile) headers.Authorization = 'Bearer ' + profile.identityToken;
    const response = await http(new Request('https://game.test/api/unity/' + path,
      { method: 'POST', headers, body: JSON.stringify(data) }), { DB: db });
    const result = await response.json();
    assert.equal(response.status, status, path);
    return result;
  }
  const presence = name => ({ name, x: 0, y: 0, z: 12, yaw: 0 });
  const publicState = ({ id, revision, ...rest }) => rest;
  try {
    const host = await post('profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: 'Host' } }) }, null, 201);
    const guest = await post('profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: 'Guest' } }) }, null, 201);
    const code = (await post('rooms/create', { presence: presence('Host') }, host)).room.code;
    await post('rooms/join', { code, presence: presence('Guest') }, guest);
    const httpLobby = (await post('race/create', { code, layoutVersion: raceLayoutVersion, track: 0, kart: 0 }, host)).room.race;
    const args = { code, layoutVersion: raceLayoutVersion, raceId: httpLobby.id };
    const race = createInMemoryRaceMatch({ hostId: host.identityId, hostName: 'Host', track: 0, kart: 0, now });
    await post('race/join', { ...args, kart: 1 }, guest);
    race.join(guest.identityId, 'Guest', 1, now);
    const httpGrid = (await post('race/start', args, host)).room.race;
    const memoryGrid = race.start(host.identityId, now);
    assert.deepEqual(publicState(memoryGrid), publicState(httpGrid));
    now = httpGrid.startAt;

    let sequence = 0, position = rider(httpGrid, host.identityId);
    async function moveTo(target) {
      const start = position;
      const steps = Math.ceil(Math.hypot(target.x - start.x, target.z - start.z) / 1.2);
      for (let index = 1; index <= steps; index++) {
        const t = index / steps;
        const pose = { x: start.x + (target.x - start.x) * t, y: target.y,
          z: start.z + (target.z - start.z) * t, yaw: 90, layoutVersion: raceLayoutVersion };
        now += 125;
        const result = await post('rooms/pulse', { code, sequence: ++sequence, presence: presence('Host'),
          racePose: { ...pose, raceId: httpLobby.id } }, host);
        assert.equal(race.pulse(host.identityId, { ...pose, raceId: memoryGrid.id }, sequence, now), true);
        assert.deepEqual(publicState(race.view(now)), publicState(result.room.race));
      }
      position = target;
    }
    const gate = raceTracks[0].gates[1];
    // Cross to the side of the item crate to keep both simulations deterministic.
    const side = 2.5;
    const gatePoint = forward => ({ x: gate.x + gate.dx * forward + gate.dz * side,
      y: gate.y + .12, z: gate.z + gate.dz * forward - gate.dx * side });
    await moveTo(gatePoint(-.6));
    await moveTo(gatePoint(.6));
    assert.equal(rider(race.view(now), host.identityId).nextGate, 2);
  } finally {
    db.close();
  }
});
