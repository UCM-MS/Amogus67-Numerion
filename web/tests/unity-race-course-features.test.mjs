import assert from 'node:assert/strict';
import test from 'node:test';
import { createTestD1 } from './d1-adapter.mjs';
import { createUnityOnlineApi } from '../worker/unity-online.mjs';
import { raceCourseSample, raceObstacleCenter, raceTracks } from '../worker/unity-race-tracks.mjs';

const mainRampSamples = [5, 14, 14, 16];
const mainRampOffsets = [0, -1.15, .86, -.94];
const deckHeight = .28, rampSpeed = 5.15, jumpGravity = 19;
const riderIn = (race, player) => race.players.find(rider => rider.id === player.identityId);
const point = (mark, forward, lateral, lift = 0) => ({
  x: mark.x + forward * mark.dx + lateral * mark.dz,
  y: mark.y + .12 + lift,
  z: mark.z + forward * mark.dz - lateral * mark.dx,
  yaw: Math.atan2(mark.dx, mark.dz) * 180 / Math.PI,
});

async function setup(t, trackIndex, legacy = false) {
  const db = createTestD1();
  t.after(() => db.close());
  let now = 1793620800000;
  const handlers = [0, 1].map(() => createUnityOnlineApi({ now: () => now }));
  const track = raceTracks[trackIndex];
  const layoutVersion = legacy ? track.previousLayoutVersion : track.layoutVersion;
  const auth = (name, pose = {}) => ({ name, party: ['ember'], x: 0, y: 0, z: 12, yaw: 0, ...pose });
  async function post(path, data, player, expected = 200) {
    const headers = { 'Content-Type': 'application/json' };
    if (player) headers.Authorization = 'Bearer ' + player.identityToken;
    const response = await handlers[player?.worker ?? 0](new Request('https://game.test/api/unity/' + path,
      { method: 'POST', headers, body: JSON.stringify(data) }), { DB: db });
    const result = await response.json();
    assert.equal(response.status, expected, path + ' ' + JSON.stringify(result));
    return result;
  }
  async function profile(name, worker) {
    const saved = await post('profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: name } }) }, null, 201);
    return { ...saved, name, worker, sequence: 0 };
  }
  const players = [await profile('Nina test', 0), await profile('Adam test', 1)];
  const code = (await post('rooms/create', { presence: auth(players[0].name) }, players[0])).room.code;
  await post('rooms/join', { code, presence: auth(players[1].name) }, players[1]);
  const launch = { code, layoutVersion, itemRulesVersion: 1 };
  const created = await post('race/create', { ...launch, track: trackIndex, kart: 0 }, players[0]);
  const raceId = created.room.race.id;
  const wrong = await post('race/join', {
    ...launch, raceId, kart: 1, layoutVersion: legacy ? track.layoutVersion : track.previousLayoutVersion,
  }, players[1], 409);
  assert.equal(wrong.error, 'race_layout_mismatch');
  await post('race/join', { ...launch, raceId, kart: 1 }, players[1]);
  let race = (await post('race/start', { ...launch, raceId }, players[0])).room.race;
  assert.equal(race.layoutVersion, layoutVersion);
  now = race.startAt;
  async function step(positions, dt = 95) {
    now += dt;
    const responses = await Promise.all(players.map((player, index) => post('rooms/pulse', {
      code, sequence: ++player.sequence, presence: auth(player.name),
      racePose: { layoutVersion, raceId, ...positions[index] },
    }, player)));
    race = responses.map(value => value.room.race).sort((a, b) => b.revision - a.revision)[0];
    for (const result of responses) {
      assert.equal(result.room.race.id, raceId);
      assert.equal(result.room.race.startAt, race.startAt);
    }
    return race;
  }
  async function drive(positions) {
    const starts = players.map(player => riderIn(race, player));
    const count = Math.max(1, ...positions.map((end, index) => {
      const start = starts[index];
      return Math.ceil(Math.hypot(end.x - start.x, end.z - start.z) / 1.15);
    }));
    for (let frame = 1; frame <= count; frame++) {
      const alpha = frame / count;
      await step(positions.map((end, index) => ({
        x: starts[index].x + (end.x - starts[index].x) * alpha,
        y: starts[index].y + (end.y - starts[index].y) * alpha,
        z: starts[index].z + (end.z - starts[index].z) * alpha,
        yaw: end.yaw,
      })));
    }
  }
  return { track, players, drive, step, get race() { return race; }, get elapsed() { return now - race.startAt; } };
}

function expectPosition(actual, expected) {
  assert.deepEqual([actual.x, actual.y, actual.z], [expected.x, expected.y, expected.z],
    'accepted position should match the driving sample');
}

for (let index = 0; index < raceTracks.length; index++) {
  test('two authenticated clients share the jump and obstacle on circuit ' + index, async t => {
    const context = await setup(t, index);
    const { track, players, step, drive } = context;
    const ramp = raceCourseSample(index, mainRampSamples[index]);
    const lanes = [-.69, .69].map(lane => lane + mainRampOffsets[index]);
    await drive(lanes.map(lane => point(ramp, -1, lane, .19)));

    let maxY = 0;
    for (let frame = 0; frame <= 8; frame++) {
      const seconds = frame * .095;
      const height = Math.max(0, deckHeight + rampSpeed * seconds - jumpGravity * seconds * seconds / 2);
      const poses = lanes.map(lane => point(ramp, seconds * 14, lane, height));
      const state = await step(poses);
      players.forEach((player, seat) => expectPosition(riderIn(state, player), poses[seat]));
      maxY = Math.max(maxY, height);
    }
    assert.ok(maxY > .9 && maxY + .12 < 1.25, 'both accepted kick-up, apex and landing inside the existing Y bound');
    const baseline = players.map(player => riderIn(context.race, player));
    const bad = { ...point(ramp, 11, lanes[0]), y: track.island[1] + 1.4 };
    let state = await step([bad, point(ramp, 11, lanes[1])]);
    expectPosition(riderIn(state, players[0]), baseline[0]);

    const hazard = track.obstacle;
    await drive([point(hazard, -5, -2.5), point(hazard, -5, 2.5)]);
    const hits = players.map(player => riderIn(context.race, player).courseHits ?? 0);
    const before = raceObstacleCenter(hazard, context.elapsed + 100);
    const beforeMark = { ...hazard, ...before };
    await step([point(beforeMark, -2, 0), point(beforeMark, -2, 0, .71)], 155);
    const crossing = raceObstacleCenter(hazard, context.elapsed + 180);
    const center = { ...hazard, ...crossing };
    const grounded = point(center, 1.6, 0);
    const airborne = point(center, 1.6, 0, .71);
    state = await step([grounded, airborne], 180);
    expectPosition(riderIn(state, players[0]), grounded);
    expectPosition(riderIn(state, players[1]), airborne);
    assert.equal(riderIn(state, players[0]).courseHits, hits[0] + 1, 'grounded kart hits the obstacle and slows');
    assert.ok(riderIn(state, players[0]).slowUntil > state.startAt + context.elapsed);
    assert.equal(riderIn(state, players[1]).courseHits ?? 0, hits[1], 'jumping teammate clears the same obstacle');
    assert.equal(riderIn(state, players[1]).slowUntil, 0);
    assert.equal(riderIn(state, players[0]).penaltyMs, baseline[0].penaltyMs, 'crossing does not trigger a rescue');
  });
}

for (const index of [0, 3]) {
  test('legacy rooms keep their original course edition ' + index, async t => {
    const context = await setup(t, index, true);
    const { track, players, step, drive } = context;
    const obstacle = track.obstacle;
    await drive([point(obstacle, -5, -2.5), point(obstacle, -5, 2.5)]);
    const middle = { ...obstacle, ...raceObstacleCenter(obstacle, context.elapsed + 250) };
    await step([point(middle, -2, 0), point(middle, -2, 2)], 150);
    const ground = point(middle, 1.6, 0);
    const state = await step([ground, point(middle, 1.6, 2)], 175);
    assert.equal(state.layoutVersion, track.previousLayoutVersion);
    expectPosition(riderIn(state, players[0]), ground);
    assert.equal(riderIn(state, players[0]).courseHits, undefined);
    assert.equal(riderIn(state, players[0]).slowUntil, 0);
  });
}
