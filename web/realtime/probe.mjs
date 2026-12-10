import assert from 'node:assert/strict';
import { randomInt, randomUUID } from 'node:crypto';
import { setTimeout as sleep } from 'node:timers/promises';
import { arenaLayoutVersion } from '../worker/unity-arena-layout.mjs';
import { signRealtimeTicket } from './ticket.mjs';

// Example: node realtime/probe.mjs ws://127.0.0.1:8788 12 both
// Supply the server's ticket signing key in NUMERION_REALTIME_SECRET.
const endpoint = new URL(process.argv[2] ?? 'ws://127.0.0.1:8788');
const seconds = Number(process.argv[3] ?? 12);
const selected = process.argv[4] ?? 'both';
const secret = process.env.NUMERION_REALTIME_SECRET;
const intervalMs = 33;
const timeoutMs = 8000;
const alphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
const finitePose = pose => ['x', 'y', 'z', 'yaw'].every(key => Number.isFinite(pose?.[key]));
const keyOf = ({ x, z }) => x + ',' + z;
const members = snapshot => (snapshot.mode === 'arena' ? snapshot.arena?.players : snapshot.players) ?? [];

assert(endpoint.protocol === 'wss:' || (endpoint.protocol === 'ws:'
  && ['127.0.0.1', '[::1]', 'localhost'].includes(endpoint.hostname)), 'Use WSS for a remote server.');
assert(endpoint.pathname === '/' && !endpoint.search && !endpoint.hash && !endpoint.username && !endpoint.password,
  'Supply only the realtime server origin.');
assert(Number.isInteger(seconds) && seconds >= 2 && seconds <= 60, 'Choose a run of 2–60 seconds.');
assert(['arena', 'wild', 'both'].includes(selected), 'Choose arena, wild, or both.');
assert(typeof secret === 'string' && new TextEncoder().encode(secret).length >= 32,
  'Set NUMERION_REALTIME_SECRET to the server key.');

function connect(url, ticket, id) {
  const socket = new WebSocket(url);
  const waiters = new Set();
  const client = { id, snapshot: null, sent: new Map(), seen: new Set(), latency: [], gaps: [] };
  let failure;
  let snapshotObserver;
  let lastCommand = -Infinity;

  function rejectAll(reason) {
    failure ??= reason;
    for (const waiter of [...waiters]) waiter.finish(failure);
  }

  function waitFor(test, description) {
    if (failure) return Promise.reject(failure);
    if (client.snapshot && test(client.snapshot)) return Promise.resolve(client.snapshot);
    return new Promise((resolve, reject) => {
      const waiter = {
        test,
        finish(error, message) {
          clearTimeout(timer);
          waiters.delete(waiter);
          if (error) reject(error);
          else resolve(message);
        },
      };
      const timer = setTimeout(() => waiter.finish(new Error('Timed out waiting for ' + description + '.')), timeoutMs);
      waiters.add(waiter);
    });
  }

  socket.addEventListener('message', event => {
    let message;
    try { message = JSON.parse(event.data); } catch { rejectAll(new Error('Invalid realtime response.')); return; }
    if (message.type === 'snapshot') {
      client.snapshot = message;
      snapshotObserver?.(message);
    }
    for (const waiter of [...waiters]) if (waiter.test(message)) waiter.finish(null, message);
  });
  socket.addEventListener('error', () => rejectAll(new Error('WebSocket connection failed.')));
  socket.addEventListener('close', event => rejectAll(new Error('WebSocket closed (' + event.code + ').')));

  const welcome = waitFor(message => message.type === 'welcome' || (message.type === 'error' && !message.requestId), 'welcome')
    .then(message => {
      if (message.type !== 'welcome') throw new Error('Realtime ticket was rejected.');
      return message;
    });
  socket.addEventListener('open', () => socket.send(JSON.stringify({ type: 'hello', ticket })), { once: true });

  return Object.assign(client, {
    welcome,
    waitFor,
    onSnapshot(observer) { snapshotObserver = observer; },
    send(payload) {
      if (failure || socket.readyState !== WebSocket.OPEN) throw failure ?? new Error('WebSocket is closed.');
      socket.send(JSON.stringify(payload));
    },
    async command(action, payload = {}) {
      const remaining = 120 - (performance.now() - lastCommand);
      if (remaining > 0) await sleep(remaining);
      const requestId = randomUUID();
      const reply = waitFor(message => message.requestId === requestId && ['ack', 'error'].includes(message.type), action + ' acknowledgement');
      lastCommand = performance.now();
      try { this.send({ type: 'command', requestId, action, ...payload }); }
      catch (error) { rejectAll(error); }
      const message = await reply;
      assert(message.type === 'ack' && message.ok !== false, 'Realtime command rejected: ' + action);
    },
    async close() {
      if (socket.readyState === WebSocket.CLOSED) return;
      await new Promise(resolve => {
        const timer = setTimeout(resolve, 1500);
        socket.addEventListener('close', () => { clearTimeout(timer); resolve(); }, { once: true });
        try { socket.close(1000); } catch { clearTimeout(timer); resolve(); }
      });
    },
  });
}

function percentiles(samples) {
  const sorted = [...samples].sort((a, b) => a - b);
  assert(sorted.length > 0, 'No matched movement snapshots.');
  const p = q => Math.round(sorted[Math.ceil(q * sorted.length) - 1] * 10) / 10;
  return { samples: sorted.length, p50: p(.5), p95: p(.95), max: p(1) };
}

async function run(mode) {
  const code = Array.from({ length: 6 }, () => alphabet[randomInt(alphabet.length)]).join('');
  const url = new URL('/v1/rooms/' + code, endpoint);
  const identities = await Promise.all(['QA Realtime A', 'QA Realtime B'].map(async name => {
    const id = randomUUID();
    return { id, ticket: await signRealtimeTicket(secret, { code, playerId: id, name, mode }) };
  }));
  const clients = identities.map(({ id, ticket }) => connect(url, ticket, id));
  const [host, guest] = clients;
  let arenaId;
  try {
    for (const result of await Promise.allSettled(clients.map(client => client.welcome))) {
      if (result.status === 'rejected') throw result.reason;
      assert.equal(result.value.mode, mode, 'Joined the selected mode.');
    }
    if (mode === 'arena') {
      await host.command('create', { map: 0, mode: 0, weapon: 0 });
      const created = await host.waitFor(message => message.type === 'snapshot' && message.arena?.status === 'lobby', 'new arena');
      arenaId = created.arena.id;
      await guest.command('join', { arenaId, weapon: 0 });
      await host.command('ready', { arenaId, ready: true });
      await guest.command('ready', { arenaId, ready: true });
      await host.command('start', { arenaId });
    }
    const startSnapshot = await host.waitFor(message => message.type === 'snapshot'
      && clients.every(client => finitePose(members(message).find(member => member.id === client.id)))
      && (mode === 'wild' || message.arena.status === 'running'), 'two active players');
    const anchors = clients.map(client => members(startSnapshot).find(member => member.id === client.id));
    if (mode === 'arena') {
      const countdown = Math.max(0, startSnapshot.arena.startAt - startSnapshot.serverTime);
      assert(Number.isFinite(countdown) && countdown < timeoutMs, 'Invalid arena countdown.');
      await sleep(countdown + 120);
    }
    for (const [index, client] of clients.entries()) {
      const peer = clients[1 - index];
      let last;
      client.onSnapshot(snapshot => {
        const remote = members(snapshot).find(member => member.id === peer.id);
        if (!remote) return;
        const key = keyOf(remote);
        const sentAt = peer.sent.get(key);
        if (sentAt === undefined || client.seen.has(key)) return;
        const receivedAt = performance.now();
        client.seen.add(key);
        client.latency.push(receivedAt - sentAt);
        if (last !== undefined) client.gaps.push(receivedAt - last);
        last = receivedAt;
      });
    }
    const started = performance.now(), endsAt = started + seconds * 1000;
    const results = await Promise.allSettled(clients.map(async (client, index) => {
      const anchor = anchors[index];
      let next = started + index * 16;
      let sequence = 0;
      while (performance.now() < endsAt) {
        if (performance.now() < next) await sleep(next - performance.now());
        const sentAt = performance.now();
        if (sentAt >= endsAt) break;
        next = Math.max(sentAt + 28, next + intervalMs);
        const time = (sentAt - started) / 1000;
        const pose = {
          x: Number((anchor.x + 1.2 * Math.sin(time * 1.3)).toFixed(7)),
          y: anchor.y,
          z: Number((anchor.z + time * .09).toFixed(7)),
          yaw: anchor.yaw,
        };
        if (mode === 'arena') Object.assign(pose, { arenaId, layoutVersion: arenaLayoutVersion, pitch: anchor.pitch ?? 0 });
        client.sent.set(keyOf(pose), sentAt);
        client.send({ type: 'pose', sequence: ++sequence, pose });
      }
    }));
    for (const result of results) if (result.status === 'rejected') throw result.reason;
    await sleep(250);
    assert(clients.every(client => client.latency.length >= 8), 'Fresh positions did not reach both peers.');
    console.log(JSON.stringify({
      mode, transport: endpoint.protocol === 'wss:' ? 'WSS' : 'loopback WS', seconds, targetInputIntervalMs: intervalMs,
      sent: clients.map(client => client.sent.size),
      observed: clients.map(client => client.latency.length),
      movementVisibleMs: percentiles(clients.flatMap(client => client.latency)),
      peerUpdateGapMs: percentiles(clients.flatMap(client => client.gaps)),
    }, null, 2));
  } finally {
    await Promise.allSettled(clients.map(client => client.close()));
  }
}

for (const mode of selected === 'both' ? ['arena', 'wild'] : [selected]) await run(mode);
