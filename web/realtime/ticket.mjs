const encoder = new TextEncoder();
const decoder = new TextDecoder('utf-8', { fatal: true });
export const REALTIME_TICKET_LIFETIME_MS = 15_000;
export const REALTIME_MODES = Object.freeze(['academy','wild','race','arena']);
const FUTURE_CLOCK_SKEW_MS = 5_000;
const MAX_TICKET_LENGTH = 768;
const ROOM_CODE = /^[A-Z2-9]{6}$/;
const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/;
const BASE64URL = /^[A-Za-z0-9_-]+$/;

function keyBytes(secret) {
  const bytes = typeof secret === 'string' ? encoder.encode(secret) : secret;
  return bytes instanceof Uint8Array && bytes.length >= 32 ? bytes : null;
}

function base64url(bytes) {
  return btoa(String.fromCharCode(...bytes)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function fromBase64url(value) {
  if (!BASE64URL.test(value) || value.length % 4 === 1) return null;
  const bytes = Uint8Array.from(atob(value.replace(/-/g, '+').replace(/_/g, '/')), char => char.charCodeAt(0));
  return base64url(bytes) === value ? bytes : null;
}

function cleanName(value) {
  if (typeof value !== 'string') return 'Objaviteľ';
  const normalized = value.normalize('NFKC').replace(/[^\p{L}\p{M}\p{N} ._-]/gu, '')
    .normalize('NFKC').trim().replace(/\s+/g, ' ');
  return [...normalized].slice(0, 20).join('').trimEnd() || 'Objaviteľ';
}

function validScope({code, playerId, mode, activityId, map, epoch, anchor}, now) {
  if (typeof code !== 'string' || !ROOM_CODE.test(code) || typeof playerId !== 'string' || !UUID.test(playerId)
    || !REALTIME_MODES.includes(mode) || !Number.isInteger(map) || map < 0 || map > 63
    || !Number.isInteger(epoch) || epoch < 0 || epoch > 2147483647 || !anchor
    || ![anchor.x, anchor.y, anchor.z, anchor.yaw].every(Number.isFinite)
    || !validTime(anchor.poseAt) || anchor.poseAt <= 0 || anchor.poseAt > now + FUTURE_CLOCK_SKEW_MS) return false;
  if (mode === 'race' || mode === 'arena') return typeof activityId === 'string' && UUID.test(activityId);
  return activityId === '' && map === 0 && epoch === 0;
}

function validTime(now) {
  return Number.isSafeInteger(now) && now >= 0 && now <= Number.MAX_SAFE_INTEGER - REALTIME_TICKET_LIFETIME_MS;
}

async function hmacKey(bytes, usage) {
  return crypto.subtle.importKey('raw', bytes, { name: 'HMAC', hash: 'SHA-256' }, false, [usage]);
}

export async function signRealtimeTicket(secret, scope, now = Date.now()) {
  const key = keyBytes(secret);
  if (!key) throw new TypeError('Realtime ticket secret requires at least 32 bytes.');
  if (!scope || !validTime(now) || !validScope(scope, now)) throw new TypeError('Invalid realtime ticket scope or time.');
  const { code, playerId, name, mode, activityId, map, epoch, anchor } = scope;
  const { x, y, z, yaw, poseAt } = anchor;
  const claims = {
    code, playerId, name: cleanName(name), mode, activityId, map, epoch,
    anchor: { x, y, z, yaw, poseAt }, issuedAt: now,
    expiresAt: now + REALTIME_TICKET_LIFETIME_MS,
    nonce: base64url(crypto.getRandomValues(new Uint8Array(16))),
  };
  const body = 'v2.' + base64url(encoder.encode(JSON.stringify(claims)));
  const signature = await crypto.subtle.sign('HMAC', await hmacKey(key, 'sign'), encoder.encode(body));
  return body + '.' + base64url(new Uint8Array(signature));
}

export async function verifyRealtimeTicket(secret, ticket, now = Date.now()) {
  const key = keyBytes(secret);
  if (!key || typeof ticket !== 'string' || ticket.length > MAX_TICKET_LENGTH || !validTime(now)) return null;
  const parts = ticket.split('.');
  if (parts.length !== 3 || parts[0] !== 'v2' || parts[2].length !== 43) return null;
  const [, payload, tag] = parts;
  try {
    const body = fromBase64url(payload);
    const signature = fromBase64url(tag);
    if (!body || !signature || !await crypto.subtle.verify(
      'HMAC', await hmacKey(key, 'verify'), signature, encoder.encode('v2.' + payload)
    )) return null;

    const claims = JSON.parse(decoder.decode(body));
    if (!claims || typeof claims !== 'object' || !validScope(claims, claims.issuedAt)
      || typeof claims.name !== 'string' || claims.name !== cleanName(claims.name)
      || !validTime(claims.issuedAt) || claims.issuedAt > now + FUTURE_CLOCK_SKEW_MS
      || claims.expiresAt !== claims.issuedAt + REALTIME_TICKET_LIFETIME_MS || claims.expiresAt <= now
      || typeof claims.nonce !== 'string' || claims.nonce.length !== 22 || !fromBase64url(claims.nonce)) return null;

    return claims;
  } catch {
    return null;
  }
}
