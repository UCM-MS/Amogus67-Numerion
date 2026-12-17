import assert from 'node:assert/strict';
import test from 'node:test';
import { createTestD1 } from './d1-adapter.mjs';
import { createUnityOnlineApi } from '../worker/unity-online.mjs';
import { arenaLayoutVersion } from '../worker/unity-arena-layout.mjs';
import { raceLayoutVersion } from '../worker/unity-race-tracks.mjs';
import { verifyRealtimeTicket } from '../realtime/ticket.mjs';
import questions from '../worker/unity-curriculum.mjs';

const now = 1_800_000_000_000;
const origin = 'wss://numerion-test.example';
const secret = 'local-test-only-realtime-signing-key';
const presence = name => ({ name, x: 0, y: 0, z: 12, yaw: 0, party: ['ember'] });

async function fixture(t) {
  const DB = createTestD1();
  t.after(() => DB.close());
  const api = createUnityOnlineApi({ questions, now: () => now });
  const config = { NUMERION_REALTIME_URL: origin, NUMERION_REALTIME_SECRET: secret };
  async function call(path, data, profile, expected = 200, env = config, requestOrigin = 'https://unity.test') {
    const headers = { 'Content-Type': 'application/json' };
    if (profile) headers.Authorization = 'Bearer ' + profile.identityToken;
    const response = await api(new Request(requestOrigin + '/api/unity/' + path, {
      method: 'POST', headers, body: JSON.stringify(data),
    }), { DB, ...env });
    const body = await response.json();
    assert.equal(response.status, expected, path + ': ' + (body.error ?? 'ok'));
    return body;
  }
  function identity(name) {
    return call('profile/create', { saveJson: JSON.stringify({ Profile: { DisplayName: name } }) }, null, 201);
  }
  const host = await identity('Kapitán'), guest = await identity('Hosť'), outsider = await identity('Cudzí');
  const { room } = await call('rooms/create', { presence: presence('Kapitán') }, host);
  await call('rooms/join', { code: room.code, presence: presence('Hosť') }, guest);
  return { call, host, guest, outsider, code: room.code, config, DB };
}

test('realtime bootstrap requires a current authenticated room member and server configuration', async t => {
  const { call, host, outsider, code, config } = await fixture(t);
  const input = { code, realtimeMode: 'academy' };
  await call('rooms/realtime-ticket', input, null, 401);
  await call('rooms/realtime-ticket', input, outsider, 404);
  await call('rooms/realtime-ticket', input, host, 503, {});
  await call('rooms/realtime-ticket', input, host, 503, { ...config, NUMERION_REALTIME_URL: 'ws://numerion-test.example' });
  await call('rooms/realtime-ticket', input, host, 503, { ...config, NUMERION_REALTIME_URL: origin + '/other-path' });
  await call('rooms/realtime-ticket', input, host, 503, { ...config, NUMERION_REALTIME_SECRET: 'short' });
  await call('rooms/realtime-ticket', { code, realtimeMode: 'unknown' }, host, 400);
  const local = { ...config, NUMERION_LOCAL: '1', NUMERION_REALTIME_URL: 'ws://127.0.0.1:8788' };
  await call('rooms/realtime-ticket', input, host, 503, local);
  await call('rooms/realtime-ticket', input, host, 200, local, 'http://127.0.0.1:8787');
  const lan = {...local, NUMERION_REALTIME_URL:'ws://192.168.1.25:4174'};
  await call('rooms/realtime-ticket',input,host,200,lan,'http://192.168.1.25:4174');
  await call('rooms/realtime-ticket',input,host,503,lan,'http://192.168.1.26:4174');
  await call('rooms/realtime-ticket',input,host,503,lan,'http://192.168.1.25:4175');
  await call('rooms/realtime-ticket',input,host,503,lan,'https://192.168.1.25:4174');
  await call('rooms/realtime-ticket',input,host,503,{...lan,NUMERION_LOCAL:'0'},'http://192.168.1.25:4174');
  const result = await call('rooms/realtime-ticket', { ...input, playerId: outsider.identityId, name: 'Pretender' }, host);
  assert.deepEqual(Object.keys(result).sort(), ['activityId', 'epoch', 'expiresAt', 'mode', 'ok', 'ticket', 'url']);
  assert.equal(result.mode, 'academy');
  assert.equal(result.url, origin + '/v1/rooms/' + code);
  const ticket = await verifyRealtimeTicket(secret, result.ticket, now);
  assert.equal(ticket.code, code);
  assert.equal(ticket.playerId, host.identityId);
  assert.equal(ticket.name, 'Kapitán');
  assert.equal(ticket.activityId, '');
  assert.equal(ticket.epoch, 0);
  assert.equal(ticket.expiresAt, result.expiresAt);
  assert.deepEqual(ticket.anchor, { x: 0, y: 0, z: 12, yaw: 0, poseAt: now });
});

test('wild ticket requires a valid entered position and follows the canonical zone', async t => {
  const { call, host, code, DB } = await fixture(t);
  const input = { code, realtimeMode: 'wild' };
  await call('rooms/realtime-ticket', input, host, 409);
  await call('wild/enter', { code }, host);
  const reply = await call('rooms/realtime-ticket', input, host);
  const claims = await verifyRealtimeTicket(secret, reply.ticket, now);
  assert.equal(claims.mode, 'wild');
  assert.equal(claims.anchor.x, -72);
  await call('rooms/realtime-ticket', { code, realtimeMode: 'academy' }, host, 409);
  await DB.prepare(`UPDATE unity_room_members SET presence_json=json_set(presence_json,'$.wild.x',12)
    WHERE room_code=? AND player_id=?`).bind(code, host.identityId).run();
  await call('rooms/realtime-ticket', input, host, 409);
});

test('arena tickets follow the running match, its participants and respawn epoch', async t => {
  const { call, host, guest, code } = await fixture(t);
  const input = { code, realtimeMode: 'arena' };
  const command = (name, profile, fields = {}) => call('arena/' + name,
    { code, layoutVersion: arenaLayoutVersion, ...fields }, profile);
  const arenaId = (await command('create', host, { map: 1 })).room.arena.id;
  await call('rooms/realtime-ticket', input, host, 409);
  await command('join', guest, { arenaId });
  for (const profile of [host, guest]) await command('ready', profile, { arenaId, ready: true });
  const arena = (await command('start', host, { arenaId })).room.arena;
  const reply = await call('rooms/realtime-ticket', input, guest);
  const claims = await verifyRealtimeTicket(secret, reply.ticket, now);
  const {x, y, z, yaw, poseAt, respawn} = arena.players.find(player => player.id === guest.identityId);
  assert.equal(reply.activityId, arenaId);
  assert.equal(reply.epoch, respawn);
  assert.equal(claims.map, arena.map);
  assert.deepEqual(claims.anchor, {x, y, z, yaw, poseAt});
  await call('rooms/realtime-ticket', { code, realtimeMode: 'academy' }, guest, 409);
  await command('leave', guest, { arenaId });
  await call('rooms/realtime-ticket', input, guest, 409);
});

test('race tickets carry the current track and kart anchor', async t => {
  const { call, host, guest, code } = await fixture(t);
  const input = { code, realtimeMode: 'race' };
  const command = (name, profile, fields = {}) => call('race/' + name,
    { code, layoutVersion: raceLayoutVersion, ...fields }, profile);
  const raceId = (await command('create', host, { track: 1, kart: 0 })).room.race.id;
  await command('join', guest, { raceId, kart: 1 });
  await call('rooms/realtime-ticket', input, host, 409);
  const race = (await command('start', host, { raceId })).room.race;
  const reply = await call('rooms/realtime-ticket', input, host);
  const claims = await verifyRealtimeTicket(secret, reply.ticket, now);
  const {x, y, z, yaw, poseAt, recovery} = race.players.find(player => player.id === host.identityId);
  assert.equal(reply.activityId, raceId);
  assert.equal(reply.epoch, recovery);
  assert.equal(claims.map, race.track);
  assert.deepEqual(claims.anchor, {x, y, z, yaw, poseAt});
  await call('rooms/realtime-ticket', { code, realtimeMode: 'arena' }, host, 409);
});
