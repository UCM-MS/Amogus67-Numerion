import assert from 'node:assert/strict';
import { setTimeout as sleep } from 'node:timers/promises';
import { arenaLayoutVersion } from '../worker/unity-arena-layout.mjs';
import { raceLayoutVersion } from '../worker/unity-race-tracks.mjs';

// node web/scripts/unity-movement-latency.mjs <game-origin> [http|websocket|both] [seconds] [all|lobby|arena|wild|race]
// Creates two synthetic profiles and a fresh private room per mode, then leaves each room.
const origin = new URL(process.argv[2] ?? 'http://127.0.0.1:8787');
const transport = process.argv[3] ?? 'http';
const durationMs = Number(process.argv[4] ?? 10) * 1000;
const selectedMode = process.argv[5] ?? 'all';
const modes = ['lobby', 'arena', 'wild', 'race'];
assert(['http:', 'https:'].includes(origin.protocol) && origin.href === origin.origin + '/', 'Pass a game origin without a path or credentials.');
assert(origin.protocol === 'https:' || ['127.0.0.1', 'localhost', '[::1]'].includes(origin.hostname), 'Use HTTPS for remote games.');
assert(['http', 'websocket', 'both'].includes(transport), 'Choose http, websocket or both.');
assert(Number.isInteger(durationMs) && durationMs >= 5000 && durationMs <= 30000, 'Measure for 5–30 seconds per mode.');
assert(selectedMode === 'all' || modes.includes(selectedMode), 'Choose all, lobby, arena, wild or race.');

const presence = (client, position = { x: 0, y: 0, z: 12, yaw: 0 }) => ({ name: client.name, ...position });
const positionKey = ({ x, z }) => `${x.toFixed(5)},${z.toFixed(5)}`;
const round = value => Math.round(value * 10) / 10;
const pulseInterval = mode => mode === 'arena' || mode === 'race' ? 90 : 105;
const clients = [];

async function post(client, path, data, expected = 200) {
  const headers = { 'content-type': 'application/json' };
  if (client.token) headers.authorization = 'Bearer ' + client.token;
  const response = await fetch(new URL('/api/unity/' + path, origin), {
    method: 'POST', headers, body: JSON.stringify(data), signal: AbortSignal.timeout(5000),
  });
  const result = await response.json();
  assert(response.status === expected && result.ok === true, `${path}: HTTP ${response.status}${result.error ? ` (${result.error})` : ''}`);
  return result;
}

function summary(values) {
  if (!values.length) return null;
  const ordered = [...values].sort((a, b) => a - b);
  const percentile = fraction => round(ordered[Math.ceil(fraction * ordered.length) - 1]);
  return { samples: ordered.length, p50: percentile(.5), p95: percentile(.95), max: percentile(1) };
}

function position(room, mode, playerId) {
  if (mode === 'arena' || mode === 'race') return room[mode]?.players.find(player => player.id === playerId);
  const player = room.players.find(player => player.id === playerId);
  return mode === 'wild' ? player?.wild : player;
}

async function enterMode(code, mode, room) {
  const [host, guest] = clients;
  if (mode === 'wild') {
    await post(host, 'wild/enter', { code });
    room = (await post(guest, 'wild/enter', { code })).room;
  }
  if (mode === 'arena') {
    const command = (client, name, options = {}) => post(client, 'arena/' + name, { code, layoutVersion: arenaLayoutVersion, ...options });
    const arenaId = (await command(host, 'create')).room.arena.id;
    await command(guest, 'join', { arenaId });
    await command(host, 'ready', { arenaId, ready: true });
    await command(guest, 'ready', { arenaId, ready: true });
    room = (await command(host, 'start', { arenaId })).room;
  }
  if (mode === 'race') {
    const command = (client, name, options = {}) => post(client, 'race/' + name, { code, layoutVersion: raceLayoutVersion, ...options });
    const raceId = (await command(host, 'create', { track: 0, kart: 1 })).room.race.id;
    await command(guest, 'join', { raceId, kart: 2 });
    room = (await command(host, 'start', { raceId })).room;
  }
  if (mode === 'arena' || mode === 'race') {
    assert.equal(room[mode].status, 'running', `${mode} started`);
    await sleep(Math.max(0, room[mode].startAt - Date.now()) + 180);
  }
  return room;
}

function pulse(client, code, mode, room, pose) {
  const data = { code, sequence: ++client.sequence, presence: presence(client, mode === 'lobby' ? pose : undefined) };
  if (mode === 'wild') data.wildPose = pose;
  if (mode === 'arena') data.arenaPose = { ...pose, pitch: 0, arenaId: room.arena.id, layoutVersion: arenaLayoutVersion };
  if (mode === 'race') data.racePose = { ...pose, raceId: room.race.id, layoutVersion: raceLayoutVersion };
  return post(client, 'rooms/pulse', data);
}

function movement(anchor, index, sequence, mode) {
  // Move independently near the legal spawn. Every sample has its own reproducible position.
  if (mode === 'race') {
    const forward = anchor.yaw * Math.PI / 180, distance = sequence * .014;
    return { x: anchor.x + Math.sin(forward) * distance, y: anchor.y, z: anchor.z + Math.cos(forward) * distance, yaw: anchor.yaw };
  }
  return { x: anchor.x, y: anchor.y, z: anchor.z + (index === 0 ? 1 : -1) * sequence * .004, yaw: anchor.yaw };
}

function statistics() {
  return { sent: new Map(), seen: new Set(), lag: [], gaps: [], rtt: [], accepted: new Set(), previous: undefined };
}

function recordRemote(receiver, sender, remote, receivedAt) {
  if (!remote) return;
  const key = positionKey(remote);
  const sentAt = sender.sent.get(key);
  if (sentAt === undefined || receiver.seen.has(key)) return;
  receiver.seen.add(key);
  receiver.lag.push(receivedAt - sentAt);
  if (receiver.previous !== undefined) receiver.gaps.push(receivedAt - receiver.previous);
  receiver.previous = receivedAt;
}

async function sampleHttp(code, mode, room, anchors, stats) {
  const intervalMs = pulseInterval(mode);
  const startedAt = performance.now(), end = startedAt + durationMs;
  const results = await Promise.allSettled(clients.map(async (client, index) => {
    const own = stats[index], peer = stats[1 - index], peerId = clients[1 - index].id;
    let next = startedAt + index * intervalMs / 2, sequence = 0;
    while (next < end) {
      if (performance.now() < next) await sleep(next - performance.now());
      const sentAt = performance.now();
      if (sentAt >= end) break;
      next = sentAt + intervalMs;
      const pose = movement(anchors[index], index, ++sequence, mode), key = positionKey(pose);
      own.sent.set(key, sentAt);
      const reply = (await pulse(client, code, mode, room, pose)).room;
      const receivedAt = performance.now();
      own.rtt.push(receivedAt - sentAt);
      const local = position(reply, mode, client.id);
      assert(local, `${mode}: local player present in HTTP snapshot`);
      if (positionKey(local) === key) own.accepted.add(key);
      recordRemote(own, peer, position(reply, mode, peerId), receivedAt);
    }
  }));
  for (const result of results) if (result.status === 'rejected') throw result.reason;
  return intervalMs;
}

function connect(ticket, onSnapshot) {
  const endpoint = new URL(ticket.url);
  const loopback = ['127.0.0.1', 'localhost', '[::1]'].includes(endpoint.hostname);
  assert(endpoint.protocol === 'wss:' || (origin.protocol === 'http:' && loopback && endpoint.protocol === 'ws:'), 'Invalid relay protocol.');
  assert(!endpoint.username && !endpoint.password && !endpoint.search && !endpoint.hash, 'Invalid relay endpoint.');
  const socket = new WebSocket(endpoint, { headers: { Origin: origin.origin } });
  const send = payload => {
    if (failure || socket.readyState !== WebSocket.OPEN) throw failure ?? new Error('WebSocket is closed.');
    socket.send(JSON.stringify(payload));
  };
  let failure, closing = false, renewals = 0;
  const welcome = new Promise((resolve, reject) => {
    const timer = setTimeout(() => fail('WebSocket welcome timed out.'), 5000);
    function fail(reason) {
      failure ??= new Error(reason);
      clearTimeout(timer);
      reject(failure);
    }
    socket.addEventListener('open', () => send({ type: 'hello', ticket: ticket.ticket }), { once: true });
    socket.addEventListener('error', () => fail('WebSocket connection failed.'));
    socket.addEventListener('close', event => {
      if (!closing) fail(`WebSocket closed (${event.code}).`);
    });
    socket.addEventListener('message', event => {
      try {
        const receivedAt = performance.now(), message = JSON.parse(event.data);
        if (message.type === 'welcome') {
          assert(message.mode === ticket.mode && message.activityId === ticket.activityId, 'Unexpected WebSocket activity.');
          clearTimeout(timer);
          resolve();
        }
        if (message.type === 'renewed') renewals++;
        if (message.type === 'error') fail(`WebSocket rejected a message (${message.error ?? 'unknown'}).`);
        if (message.type === 'snapshot' && message.mode === ticket.mode && message.activityId === ticket.activityId)
          onSnapshot(message.players, receivedAt);
      } catch (error) { fail(error.message); }
    });
  });
  return {
    endpoint: endpoint.origin, welcome, send,
    get renewals() { return renewals; },
    check() { if (failure) throw failure; },
    async close() {
      if (socket.readyState === WebSocket.CLOSED) return;
      closing = true;
      await new Promise(resolve => {
        const timer = setTimeout(resolve, 1500);
        socket.addEventListener('close', () => { clearTimeout(timer); resolve(); }, { once: true });
        socket.close(1000);
      });
    },
  };
}

async function sampleWebSocket(code, mode, room, anchors, stats) {
  const intervalMs = 1000 / 60, httpIntervalMs = pulseInterval(mode);
  const requestTicket = client => post(client, 'rooms/realtime-ticket', { code, realtimeMode: mode === 'lobby' ? 'academy' : mode });
  const tickets = await Promise.all(clients.map(requestTicket));
  const peers = [];
  try {
    for (const [index, client] of clients.entries()) {
      const own = stats[index], peer = stats[1 - index], peerId = clients[1 - index].id;
      peers.push(connect(tickets[index], (players, receivedAt) => {
        const local = players.find(player => player.id === client.id);
        if (local) {
          const key = positionKey(local);
          if (own.sent.has(key)) own.accepted.add(key);
        }
        recordRemote(own, peer, players.find(player => player.id === peerId), receivedAt);
      }));
    }
    await Promise.all(peers.map(peer => peer.welcome));
    const start = performance.now(), end = start + durationMs;
    const poses = [...anchors];
    const renewalRequests = [0, 0];
    const results = await Promise.allSettled([
      ...peers.map(async (peer, index) => {
        let next = start + index * intervalMs / 2, sequence = 0;
        while (next < end) {
          if (performance.now() < next) await sleep(next - performance.now());
          const sentAt = performance.now();
          if (sentAt >= end) break;
          const pose = movement(anchors[index], index, ++sequence, mode);
          poses[index] = pose;
          stats[index].sent.set(positionKey(pose), sentAt);
          peer.send({ type: 'pose', sequence, ...pose });
          next = Math.max(next + intervalMs, sentAt + intervalMs / 2);
        }
      }),
      ...clients.map(async (client, index) => {
        let nextPulse = start + index * httpIntervalMs / 2, nextRenewal = start + 8000;
        while (nextPulse < end) {
          if (performance.now() < nextPulse) await sleep(nextPulse - performance.now());
          const sentAt = performance.now();
          if (sentAt >= end) break;
          await pulse(client, code, mode, room, poses[index]);
          stats[index].rtt.push(performance.now() - sentAt);
          if (performance.now() >= nextRenewal) {
            const renewed = await requestTicket(client);
            assert(renewed.mode === tickets[index].mode && renewed.activityId === tickets[index].activityId && renewed.epoch === tickets[index].epoch, 'Relay admission changed during measurement.');
            peers[index].send({ type: 'renew', ticket: renewed.ticket });
            renewalRequests[index]++;
            nextRenewal += 8000;
          }
          nextPulse = sentAt + httpIntervalMs;
        }
      }),
    ]);
    for (const result of results) if (result.status === 'rejected') throw result.reason;
    // Count the final packets, which can arrive just after the last send.
    await sleep(350);
    peers.forEach(peer => peer.check());
    const renewals = peers.map(peer => peer.renewals);
    assert.deepEqual(renewals, renewalRequests, 'Relay did not acknowledge all lease renewals.');
    return { intervalMs: round(intervalMs), httpIntervalMs, relay: peers[0].endpoint, renewals };
  } finally { await Promise.allSettled(peers.map(peer => peer.close())); }
}

async function measure(mode, protocol) {
  const [host, guest] = clients;
  const stats = clients.map(statistics);
  const code = (await post(host, 'rooms/create', { presence: presence(host) })).room.code;
  try {
    let room = (await post(guest, 'rooms/join', { code, presence: presence(guest) })).room;
    room = await enterMode(code, mode, room);
    const anchors = clients.map(client => position(room, mode, client.id));
    assert(anchors.every(Boolean), `${mode}: both players have a starting position`);
    const cadence = protocol === 'http'
      ? { intervalMs: await sampleHttp(code, mode, room, anchors, stats) }
      : await sampleWebSocket(code, mode, room, anchors, stats);
    assert(stats.every(result => result.lag.length >= 4), `${mode}: fewer than four fresh peer poses per client`);
    console.log(JSON.stringify({
      origin: origin.origin, transport: protocol, mode, durationMs, ...cadence,
      sent: stats.map(result => result.sent.size), selfEchoed: stats.map(result => result.accepted.size),
      httpRoundTripMs: summary(stats.flatMap(result => result.rtt)),
      movementVisibleMs: summary(stats.flatMap(result => result.lag)),
      peerUpdateGapMs: summary(stats.flatMap(result => result.gaps)),
    }));
  } finally {
    const results = await Promise.allSettled(clients.map(client => post(client, 'rooms/leave', { code })));
    for (const result of results) if (result.status === 'rejected') console.error(`QA room cleanup: ${result.reason.message}`);
  }
}

const releaseResponse = await fetch(new URL('/numerion-release.json', origin), { signal: AbortSignal.timeout(5000) });
if (releaseResponse.ok) console.log(JSON.stringify({ release: (await releaseResponse.json()).version }));
for (const name of ['QA Motion A', 'QA Motion B']) {
  const client = { name, sequence: 0 };
  const profile = await post(client, 'profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: name } }) }, 201);
  clients.push(Object.assign(client, { id: profile.identityId, token: profile.identityToken }));
}
for (const mode of selectedMode === 'all' ? modes : [selectedMode]) {
  for (const protocol of transport === 'both' ? ['http', 'websocket'] : [transport]) await measure(mode, protocol);
}
