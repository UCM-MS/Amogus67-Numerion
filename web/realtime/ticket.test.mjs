import assert from 'node:assert/strict';
import test from 'node:test';
import { REALTIME_TICKET_LIFETIME_MS, signRealtimeTicket, verifyRealtimeTicket } from './ticket.mjs';

const secret = 'local-test-only-very-long-ticket-key';
const playerId = '44062380-62cc-4ccf-89cb-1a8512395486';
const issuedAt = 1_800_000_000_000;
const activityId = '31bd0a61-4648-4f07-bfb6-18d5f6c8f424';
const anchor = { x:115, y:.67, z:88, yaw:25, poseAt:issuedAt - 75 };
const scope = { code: 'AB234Z', playerId, name: '  Žofia <b> Test</b>  ', mode: 'arena',
  activityId, map:1, epoch:3, anchor };

test('realtime ticket signs a scoped player identity and creates a fresh nonce', async () => {
  const first = await signRealtimeTicket(secret, scope, issuedAt);
  const second = await signRealtimeTicket(new TextEncoder().encode(secret), scope, issuedAt);
  const result = await verifyRealtimeTicket(secret, first, issuedAt);
  assert.deepEqual(result, {
    code: 'AB234Z', playerId, name: 'Žofia b Testb', mode: 'arena',
    activityId, map:1, epoch:3, anchor, issuedAt,
    expiresAt: issuedAt + REALTIME_TICKET_LIFETIME_MS, nonce: result.nonce,
  });
  assert.match(result.nonce, /^[A-Za-z0-9_-]{22}$/);
  assert.notEqual((await verifyRealtimeTicket(secret, second, issuedAt)).nonce, result.nonce);
  const wild = await signRealtimeTicket(secret, { ...scope, name: 'ž'.repeat(25), mode: 'wild', activityId:'', map:0, epoch:0 }, issuedAt);
  assert.equal((await verifyRealtimeTicket(secret, wild, issuedAt)).name, 'ž'.repeat(20));
  assert.equal((await verifyRealtimeTicket(secret, wild, issuedAt)).mode, 'wild');
  const tricky = await signRealtimeTicket(secret, { ...scope, name: '💡 e🔥\u0301 💡' }, issuedAt);
  assert.equal((await verifyRealtimeTicket(secret, tricky, issuedAt)).name, 'é');
});

test('realtime ticket refuses modified, malformed, oversized and expired input', async () => {
  const token = await signRealtimeTicket(secret, scope, issuedAt);
  const [version, body, tag] = token.split('.');
  const changed = Buffer.from(JSON.stringify({
    ...JSON.parse(Buffer.from(body, 'base64url')), code: 'CD234Z',
  })).toString('base64url');
  const firstByte = tag[0] === 'A' ? 'B' : 'A';
  for (const malformed of [
    ['v1', body, tag].join('.'),
    [version, changed, tag].join('.'),
    [version, body, firstByte + tag.slice(1)].join('.'),
    [version, body, tag + '='].join('.'),
    [version, 'A'.repeat(768), tag].join('.'),
    token + '.extra',
  ]) assert.equal(await verifyRealtimeTicket(secret, malformed, issuedAt), null);
  assert.equal(await verifyRealtimeTicket(secret + 'wrong', token, issuedAt), null);
  assert.equal(await verifyRealtimeTicket('too-short', token, issuedAt), null);
  assert.equal(await verifyRealtimeTicket(secret, token, issuedAt - 5_001), null);
  assert.ok(await verifyRealtimeTicket(secret, token, issuedAt - 5_000));
  assert.ok(await verifyRealtimeTicket(secret, token, issuedAt + REALTIME_TICKET_LIFETIME_MS - 1));
  assert.equal(await verifyRealtimeTicket(secret, token, issuedAt + REALTIME_TICKET_LIFETIME_MS), null);
});

test('signing rejects invalid scope and insufficient signing keys', async () => {
  for (const invalid of [
    { ...scope, code: 'ab234z' }, { ...scope, code: 'AB034Z' },
    { ...scope, playerId: 'viewer' }, { ...scope, mode: 'legacy' },
    { ...scope, activityId:'' }, { ...scope, mode:'academy' }, { ...scope, epoch:-1 },
    { ...scope, anchor:{...anchor,x:NaN} }, { ...scope, anchor:{...anchor,poseAt:issuedAt + 5001} },
  ]) await assert.rejects(signRealtimeTicket(secret, invalid, issuedAt), TypeError);
  await assert.rejects(signRealtimeTicket('short', scope, issuedAt), TypeError);
});
