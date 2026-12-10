import assert from 'node:assert/strict';
import test from 'node:test';
import { createTestD1 } from './d1-adapter.mjs';
import { createUnityOnlineApi } from '../worker/unity-online.mjs';
import { raceLayoutVersion } from '../worker/unity-race-tracks.mjs';

test('accepted race poses share a D1 transaction with presence and the snapshot, and stale writes retry safely', { timeout: 5000 }, async () => {
  const db = createTestD1();
  let now = 1793620800000;
  const workers = [0, 1].map(() => createUnityOnlineApi({ now: () => now }));
  const presence = name => ({ name, x: 0, y: 0, z: 12, yaw: 0 });
  const poseFor = (race, player, step) => {
    const { x, y, z, yaw } = race.players.find(p => p.id === player.identityId);
    return { x: x + step, y, z, yaw, raceId: race.id, layoutVersion: raceLayoutVersion };
  };
  async function post(index, path, data, player = null, database = db, status = 200) {
    const headers = { 'Content-Type': 'application/json' };
    if (player) headers.Authorization = 'Bearer ' + player.identityToken;
    const response = await workers[index](new Request('https://test.invalid/api/unity/' + path, {
      method: 'POST', headers, body: JSON.stringify(data),
    }), { DB: database });
    const result = await response.json();
    assert.equal(response.status, status, JSON.stringify(result));
    return result;
  }

  try {
    const [host, guest] = await Promise.all(['Host', 'Guest'].map(async (name, index) => ({
      name,
      ...await post(index, 'profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: name } }) }, null, db, 201),
    })));
    const code = (await post(0, 'rooms/create', { presence: presence(host.name) }, host)).room.code;
    await post(1, 'rooms/join', { code, presence: presence(guest.name) }, guest);
    const raceId = (await post(0, 'race/create', { code, track: 0, kart: 0, layoutVersion: raceLayoutVersion }, host)).room.race.id;
    await post(1, 'race/join', { code, raceId, kart: 1, layoutVersion: raceLayoutVersion }, guest);
    const started = (await post(0, 'race/start', { code, raceId, layoutVersion: raceLayoutVersion }, host)).room.race;
    now = started.startAt + 125;

    const calls = [];
    let overlapReads = false, joinedReads = 0, unblock;
    const initialReads = new Promise(resolve => { unblock = resolve; });
    const tracedDb = {
      prepare: sql => db.prepare(sql),
      async batch(statements) {
        const sql = statements.map(statement => statement.sql);
        const results = await db.batch(statements);
        calls.push({ sql, results });
        if (overlapReads && sql[0].includes('SELECT p.id,m.room_code')) {
          if (++joinedReads === 2) unblock();
          await initialReads;
        }
        return results;
      },
    };
    const pulse = (index, player, sequence, racePose) => post(index, 'rooms/pulse', {
      code, sequence, racePose, presence: { ...presence(player.name), x: 1 },
    }, player, tracedDb);
    const firstPose = poseFor(started, host, .18);
    const first = (await pulse(0, host, 1, firstPose)).room;
    assert.equal(calls.length, 2, 'an accepted pose needs two batches');
    assert.match(calls[1].sql[0], /UPDATE unity_battles/);
    assert.match(calls[1].sql[1], /UPDATE unity_room_members.*changes\(\)=1/);
    assert.match(calls[1].sql[2], /ORDER BY player_id/);
    assert.equal(first.race.players.find(p => p.id === host.identityId).x, firstPose.x);
    assert.deepEqual(first.players.find(p => p.id === host.identityId).x, 0, 'race pose keeps the academy anchor');

    now += 125;
    calls.length = 0;
    overlapReads = true;
    const hostPose = poseFor(first.race, host, .18), guestPose = poseFor(first.race, guest, -.18);
    await Promise.all([pulse(0, host, 2, hostPose), pulse(1, guest, 1, guestPose)]);
    overlapReads = false;
    const attempts = calls.filter(call => call.sql[0].startsWith('UPDATE unity_battles'));
    assert.deepEqual(attempts.map(call => call.results.slice(0, 2).map(result => result.meta.changes)), [[1, 1], [0, 0], [1, 1]],
      'a stale race revision cannot spend the dependent presence sequence');
    assert.ok(calls.some(call => call.sql.length === 2 && call.sql[0].includes('SELECT state_json,revision')
      && call.sql[1].includes('FROM unity_room_members')), 'conflict retry reads latest state and roster together');

    now += 125;
    const replay = (await pulse(0, host, 2, poseFor(first.race, host, .35))).room.race;
    assert.equal(replay.revision, first.race.revision + 2, 'two accepted poses each changed the race once');
    assert.equal(replay.players.find(p => p.id === host.identityId).x, hostPose.x, 'same sequence cannot apply again');
    assert.equal(replay.players.find(p => p.id === guest.identityId).x, guestPose.x, 'the other rider survived the revision conflict');
  } finally {
    db.close();
  }
});
