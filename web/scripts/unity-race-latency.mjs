import assert from 'node:assert/strict';
import http from 'node:http';
import { setTimeout as sleep } from 'node:timers/promises';
import { createTestD1 } from '../tests/d1-adapter.mjs';
import { createUnityOnlineApi } from '../worker/unity-online.mjs';
import { raceLayoutVersion, raceTracks } from '../worker/unity-race-tracks.mjs';

// Run from any directory with Node 24+: node web/scripts/unity-race-latency.mjs [db-delay-ms]
// Optional synthetic delay applies once per database call or transaction, never per SQL statement.
const dbDelay = Number(process.argv[2] ?? 0);
assert(Number.isInteger(dbDelay) && dbDelay >= 0 && dbDelay <= 200, 'Use a database delay of 0–200 ms.');
const durationMs = 12_000, intervalMs = 90, minimumSpacingMs = 80;
const db = createTestD1();
const isolatedWorkers = [createUnityOnlineApi(), createUnityOnlineApi()];
const slowDb = dbDelay === 0 ? db : {
  prepare(sql) {
    const wrap = statement => ({
      statement,
      bind: (...args) => wrap(statement.bind(...args)),
      async first(...args) { await sleep(dbDelay); return statement.first(...args); },
      async all() { await sleep(dbDelay); return statement.all(); },
      async run() { await sleep(dbDelay); return statement.run(); },
    });
    return wrap(db.prepare(sql));
  },
  async batch(statements) {
    await sleep(dbDelay);
    return db.batch(statements.map(({ statement }) => statement));
  },
};
let origin, code;
const server = http.createServer(async (request, response) => {
  try {
    const input = await new Response(request).arrayBuffer();
    const worker = isolatedWorkers[request.headers['x-numerion-probe-client'] === '1' ? 1 : 0];
    const result = await worker(new Request(new URL(request.url, origin), {
      method: request.method, headers: request.headers, body: input,
    }), { DB: slowDb });
    response.writeHead(result.status, Object.fromEntries(result.headers));
    response.end(Buffer.from(await result.arrayBuffer()));
  } catch {
    response.writeHead(500);
    response.end();
  }
});

const clients = [];
const presence = client => ({ name: client.name, x: 0, y: 0, z: 12, yaw: 0 });
const positionKey = ({ x, z }) => x + ',' + z;
const atGate = (gate, forward, lane) => ({
  x: gate.x + gate.dx * forward + gate.dz * lane,
  y: gate.y + .12,
  z: gate.z + gate.dz * forward - gate.dx * lane,
});

function racingPath(track, spawn, lane) {
  // Cross gates in order and maintain two separate lanes in the active race.
  const points = [spawn, ...[1, 2, 3, 0].flatMap(index =>
    [-1.5, 1.5].map(forward => atGate(track.gates[index], forward, lane)))];
  return elapsedMs => {
    let distance = elapsedMs * .0085;
    for (let i = 1; i < points.length; i++) {
      const a = points[i - 1], b = points[i];
      const dx = b.x - a.x, dz = b.z - a.z, length = Math.hypot(dx, dz);
      if (distance > length && i < points.length - 1) { distance -= length; continue; }
      const t = Math.min(1, distance / length);
      return {
        x: Number((a.x + dx * t).toFixed(7)),
        y: a.y + (b.y - a.y) * t,
        z: Number((a.z + dz * t).toFixed(7)),
        yaw: Math.atan2(dx, dz) * 180 / Math.PI,
      };
    }
  };
}

async function post(client, path, data, expected = 200) {
  const headers = { 'content-type': 'application/json', 'x-numerion-probe-client': String(client.index) };
  if (client.token) headers.authorization = 'Bearer ' + client.token;
  const response = await fetch(origin + '/api/unity/' + path, {
    method: 'POST', headers, body: JSON.stringify(data), signal: AbortSignal.timeout(5000),
  });
  assert.equal(response.status, expected, path);
  const result = await response.json();
  assert.equal(result.ok, true, path);
  return result;
}

function summary(values) {
  const ordered = [...values].sort((a, b) => a - b);
  assert(ordered.length > 0);
  const percentile = p => Math.round(ordered[Math.ceil(p * ordered.length) - 1] * 10) / 10;
  return { samples: ordered.length, p50: percentile(.5), p95: percentile(.95), max: percentile(1) };
}

try {
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  origin = 'http://127.0.0.1:' + server.address().port;
  for (const [index, name] of ['QA Race A', 'QA Race B'].entries()) {
    const client = { index, name, sequence: 0, sent: new Map(), seen: new Set(), lag: [], gaps: [], rtt: [], accepted: 0 };
    const identity = await post(client, 'profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: name } }) }, 201);
    clients.push(Object.assign(client, { id: identity.identityId, token: identity.identityToken }));
  }
  const [host, guest] = clients;
  code = (await post(host, 'rooms/create', { presence: presence(host) })).room.code;
  await post(guest, 'rooms/join', { code, presence: presence(guest) });
  const raceCommand = (client, name, data) => post(client, 'race/' + name, { code, layoutVersion: raceLayoutVersion, ...data });
  const raceId = (await raceCommand(host, 'create', { track: 0, kart: 1 })).room.race.id;
  await raceCommand(guest, 'join', { raceId, kart: 2 });
  const race = (await raceCommand(host, 'start', { raceId })).room.race;
  assert.equal(race.status, 'running');
  const path = clients.map((client, i) => racingPath(raceTracks[race.track], race.players.find(p => p.id === client.id), i ? 1.5 : -1.5));
  await sleep(Math.max(0, race.startAt - Date.now()) + minimumSpacingMs);

  const start = performance.now(), end = start + durationMs;
  const results = await Promise.allSettled(clients.map(async (client, i) => {
    const peer = clients[1 - i];
    let next = start + (i ? 43 : 0), lastSeen;
    while (performance.now() < end) {
      if (performance.now() < next) await sleep(next - performance.now());
      const sentAt = performance.now();
      if (sentAt >= end) break;
      next = Math.max(sentAt + minimumSpacingMs, next + intervalMs);
      const pose = path[i](sentAt - start);
      client.sent.set(positionKey(pose), sentAt);
      const { room } = await post(client, 'rooms/pulse', {
        code, presence: presence(client), sequence: ++client.sequence,
        racePose: { ...pose, raceId, layoutVersion: raceLayoutVersion },
      });
      const receivedAt = performance.now();
      client.rtt.push(receivedAt - sentAt);
      const own = room.race.players.find(p => p.id === client.id);
      const remote = room.race.players.find(p => p.id === peer.id);
      assert(own && remote, 'Both racers remain in the authoritative snapshot.');
      if (positionKey(own) === positionKey(pose)) client.accepted++;
      const key = positionKey(remote), peerSentAt = peer.sent.get(key);
      if (peerSentAt === undefined || client.seen.has(key)) continue;
      client.seen.add(key);
      client.lag.push(receivedAt - peerSentAt);
      if (lastSeen !== undefined) client.gaps.push(receivedAt - lastSeen);
      lastSeen = receivedAt;
    }
  }));
  for (const result of results) if (result.status === 'rejected') throw result.reason;
  assert(clients.every(client => client.lag.length >= 8), 'Fresh race movement reaches both peers.');
  console.log(JSON.stringify({
    transport: 'loopback HTTP', durationMs, intervalMs, simulatedDbDelayMs: dbDelay,
    sent: clients.map(client => client.sent.size), accepted: clients.map(client => client.accepted),
    rttMs: summary(clients.flatMap(client => client.rtt)),
    movementVisibleMs: summary(clients.flatMap(client => client.lag)),
    peerUpdateGapMs: summary(clients.flatMap(client => client.gaps)),
  }, null, 2));
} finally {
  try {
    if (code) for (const client of clients) await post(client, 'rooms/leave', { code });
  } finally {
    await new Promise(resolve => server.close(resolve));
    db.close();
  }
}
