import {arenaMapCount, clearArenaWalk, legalArenaPosition} from '../worker/unity-arena-layout.mjs';
import {raceTracks} from '../worker/unity-race-tracks.mjs';
import {isValidWildPose} from '../worker/unity-wild.mjs';
import {verifyRealtimeTicket} from './ticket.mjs';

export const SNAPSHOT_HZ = 60;
const SEND_INTERVAL = 1000 / SNAPSHOT_HZ;
const INPUT_INTERVAL = 12;
const AUTH_TIMEOUT = 5000;
const MAX_FRAME = 2048;
const MAX_PLAYERS = 16;
const MAX_SOCKETS = 24;
const MAX_NONCES = 256;
const record = value => value !== null && typeof value === 'object' && !Array.isArray(value);
const channel = ({mode,activityId,map}) => mode + ':' + activityId + ':' + map;
const sameScope = (left,right) => left.mode === right.mode && left.activityId === right.activityId
  && left.map === right.map && left.epoch === right.epoch;
const normalizeYaw = yaw => (yaw % 360 + 360) % 360;

function legalPose({mode,map},pose) {
  if (![pose.x,pose.y,pose.z,pose.yaw].every(Number.isFinite)) return false;
  if (mode === 'academy') return Math.abs(pose.x) <= 84 && Math.abs(pose.z) <= 84 && pose.y >= -12 && pose.y <= 40;
  if (mode === 'wild') return isValidWildPose(pose);
  if (mode === 'arena') return map < arenaMapCount && legalArenaPosition(pose);
  const track = raceTracks[map];
  return !!track && Math.hypot(pose.x - track.island[0],pose.z - track.island[2]) <= track.radius + .75
    && Math.abs(pose.y - track.island[1]) <= 1.25;
}

function permittedMove(player,pose,now) {
  if (!legalPose(player,pose)) return false;
  const elapsed = Math.min(.85,Math.max(.014,(now - player.pose.poseAt) / 1000));
  const maxHorizontal = player.mode === 'race' ? 28 : 12;
  const maxVertical = player.mode === 'arena' ? 18 : 28;
  if (Math.hypot(pose.x - player.pose.x,pose.z - player.pose.z) > maxHorizontal * elapsed + .05
    || Math.abs(pose.y - player.pose.y) > maxVertical * elapsed + .06) return false;
  return player.mode !== 'arena' || clearArenaWalk(player.pose,pose,player.map);
}

/** Transient peer presentation. Canonical rooms, activities and effects are owned by the HTTP API. */
export function createRealtimeRoom({code,secret,clock=Date.now}) {
  const sockets = new Set();
  const players = new Map();
  const nonces = new Map();
  const dirty = new Set();
  let sweepTimer, sendTimer, lastSend = -Infinity;

  function send(connection,message) {
    const {socket} = connection;
    if (socket.readyState !== 1) return;
    if ((socket.bufferedAmount ?? 0) > 128 * 1024) {
      close(connection,1013,'slow client');
      return;
    }
    try { socket.send(typeof message === 'string' ? message : JSON.stringify(message)); }
    catch { close(connection,1011,'send failed'); }
  }

  function queueSnapshot(scope) {
    dirty.add(channel(scope));
    if (sendTimer !== undefined) return;
    const wait = Math.max(0,SEND_INTERVAL - (clock() - lastSend));
    sendTimer = setTimeout(flush,wait);
  }

  function flush() {
    sendTimer = undefined;
    const now = clock();
    const channels = new Set(dirty);
    dirty.clear();
    lastSend = now;
    const frames = new Map();
    for (const player of players.values()) {
      const key = channel(player);
      if (player.expiresAt <= now || !channels.has(key)) continue;
      if (!frames.has(key)) frames.set(key,{
        type:'snapshot',mode:player.mode,activityId:player.activityId,serverTime:now,players:[],
      });
      frames.get(key).players.push({id:player.id,epoch:player.epoch,...player.pose});
    }
    for (const [key,frame] of frames) frames.set(key,JSON.stringify(frame));
    for (const player of players.values()) {
      const message = frames.get(channel(player));
      if (message && player.expiresAt > now) send(player.connection,message);
    }
  }

  function disconnect(connection) {
    if (!sockets.delete(connection)) return;
    const player = connection.player;
    if (player?.connection === connection) {
      players.delete(player.id);
      if (sockets.size) queueSnapshot(player);
    }
    if (sockets.size) return;
    clearInterval(sweepTimer);
    clearTimeout(sendTimer);
    sweepTimer = sendTimer = undefined;
    dirty.clear();
  }

  function close(connection,status,reason) {
    disconnect(connection);
    try { connection.socket.close(status,reason); } catch {}
  }

  function pruneNonces(now) {
    for (const [nonce,expires] of nonces) if (now >= expires) nonces.delete(nonce);
  }

  function sweep() {
    const now = clock();
    for (const connection of sockets) {
      if (!connection.player && now - connection.openedAt >= AUTH_TIMEOUT)
        close(connection,1008,'authentication required');
      else if (connection.player?.expiresAt <= now) close(connection,1008,'lease expired');
    }
    pruneNonces(now);
  }

  async function authenticate(connection,message,renew=false) {
    if (connection.authenticating) return;
    connection.authenticating = true;
    let identity;
    try { identity = await verifyRealtimeTicket(secret,message.ticket,clock()); }
    finally { connection.authenticating = false; }
    if (!sockets.has(connection)) return;
    const now = clock();
    pruneNonces(now);
    if (!identity || identity.code !== code || identity.expiresAt <= now || nonces.has(identity.nonce)
      || !legalPose(identity,identity.anchor)) return close(connection,1008,'invalid ticket');
    if (nonces.size >= MAX_NONCES) return close(connection,1013,'try again later');

    const {playerId:id,issuedAt,expiresAt,mode,activityId,map,epoch,anchor} = identity;
    const prior = players.get(id);
    if (renew) {
      if (!prior || prior.connection !== connection || prior.expiresAt <= now || issuedAt <= prior.issuedAt
        || !sameScope(prior,identity)) return close(connection,1008,'invalid renewal');
    } else {
      if (prior && issuedAt <= prior.issuedAt) return close(connection,1008,'stale ticket');
      if (!prior && players.size >= MAX_PLAYERS) return close(connection,1013,'room full');
      if (prior) close(prior.connection,4001,'reconnected');
    }
    const pose = {x:anchor.x,y:anchor.y,z:anchor.z,yaw:normalizeYaw(anchor.yaw),poseAt:Math.min(anchor.poseAt,now)};
    const player = renew ? prior : {id,mode,activityId,map,epoch,sequence:0,pose,connection};
    player.issuedAt = issuedAt;
    player.expiresAt = expiresAt;
    if (pose.poseAt > player.pose.poseAt) player.pose = pose;
    nonces.set(identity.nonce,expiresAt);
    connection.player = player;
    players.set(id,player);
    send(connection,{type:renew ? 'renewed' : 'welcome',mode,activityId,epoch,serverTime:now,sequence:player.sequence,expiresAt});
    queueSnapshot(player);
  }

  function receivePose(connection,message,now) {
    const {player} = connection;
    const {sequence,x,y,z,yaw} = message;
    if (!Number.isSafeInteger(sequence) || sequence <= player.sequence || sequence > 2147483647
      || now - connection.lastInput < INPUT_INTERVAL) return;
    connection.lastInput = now;
    player.sequence = sequence;
    if (now <= player.pose.poseAt) return;
    const pose = {x,y,z,yaw,poseAt:now};
    if (!permittedMove(player,pose,now)) return;
    pose.yaw = normalizeYaw(yaw);
    const previous = player.pose;
    if (x === previous.x && y === previous.y && z === previous.z && pose.yaw === previous.yaw) return;
    player.pose = pose;
    queueSnapshot(player);
  }

  function attach(socket) {
    if (sockets.size >= MAX_SOCKETS) { socket.close(1013,'room full'); return; }
    const connection = {socket,openedAt:clock(),lastInput:-Infinity};
    sockets.add(connection);
    socket.addEventListener('close',() => disconnect(connection));
    socket.addEventListener('error',() => close(connection,1011,'connection error'));
    socket.addEventListener('message',event => {
      if (!sockets.has(connection)) return;
      if (typeof event.data !== 'string' || event.data.length > MAX_FRAME)
        return close(connection,1009,'message too large');
      let message;
      try { message = JSON.parse(event.data); } catch { return close(connection,1007,'invalid message'); }
      if (!record(message)) return close(connection,1007,'invalid message');
      if (!connection.player) {
        if (message.type !== 'hello') return close(connection,1008,'authentication required');
        void authenticate(connection,message).catch(() => close(connection,1011,'authentication failed'));
        return;
      }
      const now = clock();
      if (connection.player.expiresAt <= now) return close(connection,1008,'lease expired');
      if (message.type === 'renew') void authenticate(connection,message,true).catch(() => close(connection,1011,'authentication failed'));
      else if (message.type === 'pose') receivePose(connection,message,now);
      else if (message.type === 'ping') send(connection,{type:'pong',serverTime:now});
    });
    sweepTimer ??= setInterval(sweep,1000);
  }

  return {attach};
}
