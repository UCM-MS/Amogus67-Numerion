import { spawn } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { createServer } from 'node:http';
import { createRequire } from 'node:module';
import { createConnection, createServer as createTcpServer } from 'node:net';
import { resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { createTestD1 } from '../tests/d1-adapter.mjs';
import { createUnityOnlineApi } from '../worker/unity-online.mjs';

// node web/scripts/unity-movement-local.mjs [seconds] [all|lobby|arena|wild|race] [miniflare-entry]
// Runs the real HTTP handlers against disposable SQLite and the real relay Worker in Miniflare.
// Set NUMERION_PROBE_ONE_WAY_MS to add the same one-way latency to HTTP and WebSocket bytes.
const [, , seconds = '10', mode = 'all', dependency] = process.argv;
const oneWayDelayMs = Number(process.env.NUMERION_PROBE_ONE_WAY_MS ?? 0);
if (!Number.isInteger(oneWayDelayMs) || oneWayDelayMs < 0 || oneWayDelayMs > 250) throw new Error('Use a one-way delay of 0–250 ms.');
const require = createRequire(import.meta.url);
const miniflarePath = dependency ? resolve(dependency) : createRequire(require.resolve('wrangler/package.json')).resolve('miniflare');
const { Miniflare } = await import(pathToFileURL(miniflarePath).href);
const host = '127.0.0.1';
const DB = createTestD1();
const secret = randomBytes(48).toString('base64url');
const env = { DB, NUMERION_LOCAL: '1', NUMERION_REALTIME_SECRET: secret };
const handle = createUnityOnlineApi();
let origin, relay;
const proxies = [];
const server = createServer(async (request, response) => {
  try {
    const url = new URL(request.url, origin);
    if (!url.pathname.startsWith('/api/unity/')) {
      response.writeHead(404).end();
      return;
    }
    const body = await new Response(request).arrayBuffer();
    const result = await handle(new Request(url, { method: request.method, headers: request.headers, body }), env);
    response.writeHead(result.status, Object.fromEntries(result.headers)).end(Buffer.from(await result.arrayBuffer()));
  } catch (error) {
    response.writeHead(500).end();
    console.error(error.message);
  }
});

async function bind(listener) {
  await new Promise((accept, reject) => { listener.once('error', reject); listener.listen(0, host, accept); });
  return listener.address().port;
}

async function exposedPort(target) {
  if (oneWayDelayMs === 0) return target;
  const sockets = new Set();
  const proxy = createTcpServer({ allowHalfOpen: true }, client => {
    const remote = createConnection({ host, port: target, allowHalfOpen: true });
    sockets.add(client).add(remote);
    const connect = (from, to) => {
      const pending = new Set();
      const later = callback => {
        const task = setTimeout(() => { pending.delete(task); if (!to.destroyed) callback(); }, oneWayDelayMs);
        pending.add(task);
      };
      from.setNoDelay(true);
      from.on('data', bytes => later(() => to.write(bytes)));
      from.on('end', () => later(() => to.end()));
      from.on('error', () => to.destroy());
      to.on('close', () => { for (const task of pending) clearTimeout(task); });
      from.on('close', hadError => { sockets.delete(from); if (hadError) to.destroy(); });
    };
    connect(client, remote);
    connect(remote, client);
  });
  proxies.push({ proxy, sockets });
  return bind(proxy);
}

try {
  origin = `http://${host}:${await exposedPort(await bind(server))}`;
  relay = new Miniflare({
    host, port: 0, modules: true,
    modulesRoot: fileURLToPath(new URL('../', import.meta.url)),
    scriptPath: fileURLToPath(new URL('../realtime/worker.mjs', import.meta.url)),
    compatibilityDate: '2026-05-15', durableObjects: { NUMERION_ROOMS: 'NumerionRoom' },
    bindings: { NUMERION_LOCAL: '1', NUMERION_REALTIME_SECRET: secret, NUMERION_ALLOWED_ORIGINS: origin },
  });
  const relayOrigin = await relay.ready;
  env.NUMERION_REALTIME_URL = `ws://${host}:${await exposedPort(Number(relayOrigin.port))}`;
  console.log(JSON.stringify({ environment: 'local HTTP and Miniflare relay', artificialOneWayDelayMs: oneWayDelayMs }));
  const probe = fileURLToPath(new URL('./unity-movement-latency.mjs', import.meta.url));
  const child = spawn(process.execPath, [probe, origin, 'both', seconds, mode], { stdio: 'inherit' });
  process.exitCode = await new Promise((accept, reject) => {
    child.once('exit', status => accept(status ?? 1));
    child.once('error', reject);
  });
} finally {
  try { await relay?.dispose(); }
  finally {
    for (const { proxy, sockets } of proxies) {
      for (const socket of sockets) socket.destroy();
      await new Promise(accept => proxy.close(accept));
    }
    await new Promise(accept => server.close(accept));
    DB.close();
  }
}
