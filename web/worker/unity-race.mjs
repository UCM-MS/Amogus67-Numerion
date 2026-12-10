import { canyonRaceLayoutVersion, gateCrossing, previousCanyonRaceLayoutVersion, previousRaceLayoutVersion,
  raceGateSpawn, raceItemBoxCount, raceItemBoxCrossing, raceLayoutVersion, raceObstacleCrossing, raceTracks } from './unity-race-tracks.mjs';

const LOBBY_MS = 120000;
const COUNTDOWN_MS = 4500;
const RACE_MS = 180000;
const RESULTS_MS = 120000;
const MAX_RIDERS = 8;
const LAP_COUNT = 2;
const RESET_MS = 2000;
const ITEM_SHIELD = 3;
const ITEM_TRAP = 4;
const ITEM_PULSE = 5;
const ITEM_MAGNET = 6;
const ITEM_SPRING = 7;
const ITEM_DOUBLE_SHIELD = 8;
const ITEM_RULES_VERSION = 1;
const ITEM_BOX_COOLDOWN_MS = 3500;
const MAGNET_RANGE = 8;
const MAGNET_SIDE_RATIO = .66;
const SHIELD_MS = 6000;
const TRAP_ARM_MS = 400;
const TRAP_MS = 12000;
const SLOW_MS = 1650;
const TRAP_RADIUS = 1.15;
const TRAP_OFFSET = 1.35;
const MAX_TRAPS = 16;
const START_CONTACT_GRACE_MS = 1000;
const RECOVERY_CONTACT_GRACE_MS = 750;
const BUMP_MS = 380;
const BUMP_COOLDOWN_MS = 900;
const BUMP_RADIUS = .95;
const BUMP_MIN_SPEED = 2;
const key = code => `race:${code}`;
const changed = result => Number(result?.meta?.changes || 0) > 0;
const activeRace = race => race?.status === 'lobby' || race?.status === 'running';
const supportsLayout = (track, version) => track && (version === track.layoutVersion || version === track.previousLayoutVersion);
const compatible = race => Number.isInteger(race.track) && supportsLayout(raceTracks[race.track], race.layoutVersion);
const enhancedItems = race => race.itemRulesVersion === ITEM_RULES_VERSION;
const knownLayout = version => version === raceLayoutVersion || version === canyonRaceLayoutVersion
  || version === previousRaceLayoutVersion || version === previousCanyonRaceLayoutVersion;
const validIndex = (value, count) => Number.isInteger(value) && value >= 0 && value < count;
const isOpen = rider => !rider.abandoned && !rider.finishedAt;
const eligibleForContact = (race, rider, now) => isOpen(rider) && now >= race.startAt + START_CONTACT_GRACE_MS
  && now >= rider.contactGraceUntil;

function rollItem(race) {
  const count = enhancedItems(race) ? ITEM_DOUBLE_SHIELD
    : raceTracks[race.track].layoutVersion === canyonRaceLayoutVersion ? ITEM_MAGNET : ITEM_PULSE;
  const limit = 256 - 256 % count;
  const byte = new Uint8Array(1);
  do { crypto.getRandomValues(byte); } while (byte[0] >= limit);
  return 1 + byte[0] % count;
}

function newRider(id, name, kart, modern) {
  return { id, name, kart, grid: -1, x: 0, y: 0, z: 0, yaw: 0, lap: 1, nextGate: 1,
    finishedAt: 0, timeMs: 0, abandoned: false, penaltyMs: 0, recovery: 0, sequence: 0, at: 0,
    item: 0, itemUsed: 0, lastItem: 0, itemLapMask: 0, shieldUntil: 0, slowUntil: 0,
    trapHits: 0, trapBlocks: 0, pulseHits: 0, pulseBlocks: 0,
    kartBumps: 0, bumpUntil: 0, bumpX: 0, bumpZ: 0, nextBumpAt: 0, contactGraceUntil: 0, vx: 0, vz: 0,
    ...(modern ? { itemSerial: 0, itemBox: -1, shieldCharges: 0 } : {}) };
}

function createRace(hostId, hostName, track, kart, now, fail, itemRulesVersion, requestedLayout) {
  if (!validIndex(track, raceTracks.length) || !validIndex(kart, 4))
    fail(400, 'invalid_race_choice', 'Vyber platnú trať a motokáru.');
  const layoutVersion = requestedLayout ?? raceTracks[track].layoutVersion;
  if (!supportsLayout(raceTracks[track], layoutVersion))
    fail(409, 'race_layout_mismatch', 'Táto verzia trate nesedí. Vyber trať znova alebo obnov hru.');
  const modern = itemRulesVersion === ITEM_RULES_VERSION;
  return { id: crypto.randomUUID(), status: 'lobby', hostId, track, layoutVersion,
    startAt: 0, deadline: now + LOBBY_MS, traps: [], nextTrapId: 1,
    players: [newRider(hostId, hostName, kart, modern)],
    ...(modern ? { itemRulesVersion, boxReadyAt: Array(raceItemBoxCount).fill(0) } : {}) };
}

function joinRider(race, id, name, kart, fail) {
  const rider = race.players.find(player => player.id === id);
  if (rider) {
    if (rider.kart === kart) return false;
    rider.kart = kart;
  } else {
    if (race.players.length >= MAX_RIDERS)
      fail(409, 'race_full', 'V pretekoch môže jazdiť najviac osem hráčov.');
    race.players.push(newRider(id, name, kart, enhancedItems(race)));
  }
  return true;
}

function requireStart(race, playerId, fail) {
  if (race.hostId !== playerId) fail(403, 'race_host_only', 'Odpočet spúšťa organizátor.');
  if (race.players.length < 2) fail(409, 'race_waiting', 'Na štart treba aspoň dvoch jazdcov.');
}

function startRace(race, now) {
  race.status = 'running';
  race.startAt = now + COUNTDOWN_MS;
  race.deadline = race.startAt + RACE_MS;
  race.players.forEach((rider, grid) => Object.assign(rider, raceGateSpawn(raceTracks[race.track].gates[0], grid),
    { grid, at: race.startAt }));
}

function removeRider(race, playerId) {
  const index = race.players.findIndex(player => player.id === playerId);
  if (index < 0) return false;
  if (race.status === 'lobby') {
    if (race.hostId === playerId) race.status = 'cancelled';
    else race.players.splice(index, 1);
  } else if (race.status === 'running' && isOpen(race.players[index])) race.players[index].abandoned = true;
  else return false;
  return true;
}

function finishIfEmpty(race) {
  if (race.status !== 'running' || race.players.some(isOpen)) return false;
  race.status = 'finished';
  return true;
}

function applyPresence(race, activeIds, now) {
  if (!activeRace(race)) return false;
  if (race.status === 'lobby') {
    const players = race.players.filter(player => activeIds.has(player.id));
    const changed = players.length !== race.players.length;
    if (changed) race.players = players;
    if (activeIds.has(race.hostId) && now < race.deadline) return changed;
    race.status = 'cancelled';
    return true;
  }
  let changed = false;
  for (const rider of race.players) {
    if (!isOpen(rider) || (now < race.deadline && activeIds.has(rider.id))) continue;
    rider.abandoned = true;
    changed = true;
  }
  for (let index = race.traps.length - 1; index >= 0; index--) {
    if (now < race.traps[index].expiresAt) continue;
    race.traps.splice(index, 1);
    changed = true;
  }
  return finishIfEmpty(race) || changed;
}

function publicRace(race, revision, now, updated) {
  if (!compatible(race)) return null;
  if (!activeRace(race) && now - updated >= RESULTS_MS) return null;
  return { id: race.id, status: race.status, hostId: race.hostId, track: race.track, revision, layoutVersion: race.layoutVersion,
    ...(enhancedItems(race) ? { itemRulesVersion: race.itemRulesVersion, boxReadyAt: [...race.boxReadyAt] } : {}),
    startAt: race.startAt, deadline: race.deadline, traps: race.status === 'running' ? race.traps : [], players: race.players.map(rider => {
      const { sequence, at, itemLapMask, vx, vz, nextBumpAt, contactGraceUntil, courseSlowUntil, ...publicRider } = rider;
      if (enhancedItems(race) && publicRider.shieldUntil <= now) publicRider.shieldCharges = 0;
      return { ...publicRider, poseAt: at };
    }) };
}

export function realtimeRaceMember(row, playerId, now) {
  if (!row) return null;
  const race = JSON.parse(row.state_json);
  if (!compatible(race) || race.status !== 'running' || now >= race.deadline) return null;
  const rider = race.players.find(player => player.id === playerId && isOpen(player));
  if (!rider) return null;
  const {x, y, z, yaw, at, recovery} = rider;
  return {mode: 'race', activityId: race.id, map: race.track, epoch: recovery, anchor: {x, y, z, yaw, poseAt: at}};
}

function consumeShield(rider, at) {
  if (rider.shieldUntil <= at) return false;
  if (rider.shieldCharges !== undefined) {
    rider.shieldCharges = Math.max(0, rider.shieldCharges - 1);
    if (rider.shieldCharges > 0) return true;
  }
  rider.shieldUntil = 0;
  return true;
}

function applyTrapHits(race, rider, pose, now) {
  if (!race.traps.length) return false;
  const dx = pose.x - rider.x, dz = pose.z - rider.z;
  const distanceSquared = dx * dx + dz * dz;
  const elapsed = Math.max(1, now - rider.at);
  const contacts = [];
  for (const trap of race.traps) {
    if (trap.ownerId === rider.id || now < trap.armedAt || now >= trap.expiresAt) continue;
    const x = trap.x - rider.x, z = trap.z - rider.z;
    // Ignore the part of the path before this trap was armed.
    const armedFraction = Math.max(0, (trap.armedAt - rider.at) / elapsed);
    const projected = distanceSquared ? (x * dx + z * dz) / distanceSquared : 1;
    const fraction = Math.min(1, Math.max(armedFraction, projected));
    const y = rider.y + (pose.y - rider.y) * fraction;
    if (Math.hypot(x - dx * fraction, z - dz * fraction) <= TRAP_RADIUS && Math.abs(trap.y - y) < .9)
      contacts.push({ trap, fraction });
  }
  if (!contacts.length) return false;
  contacts.sort((left, right) => left.fraction - right.fraction);
  for (const { trap, fraction } of contacts) {
    race.traps.splice(race.traps.indexOf(trap), 1);
    if (consumeShield(rider, rider.at + fraction * elapsed)) {
      rider.trapBlocks++;
    } else {
      rider.slowUntil = now + SLOW_MS;
      rider.trapHits++;
    }
  }
  return true;
}

function applyKartContact(race, rider, pose, now) {
  if (!eligibleForContact(race, rider, now) || now < rider.nextBumpAt
      || Math.hypot(pose.x - rider.x, pose.z - rider.z) < .08) return;
  const fromAt = Math.max(rider.at, now - 260);
  const duration = Math.max(.05, (now - fromAt) / 1000);
  let contact = null, nearestFraction = Infinity, bumpX = 0, bumpZ = 0;
  for (const opponent of race.players) {
    if (opponent === rider || !eligibleForContact(race, opponent, now) || now < opponent.nextBumpAt) continue;
    // Put fresh samples on the same timeline. Parked or lagging karts use their last accepted position.
    const fresh = now - opponent.at <= 240;
    const before = fresh ? Math.max(-.12, Math.min(.08, (fromAt - opponent.at) / 1000)) : 0;
    const after = fresh ? Math.max(-.12, Math.min(.08, (now - opponent.at) / 1000)) : 0;
    const x = rider.x - opponent.x - opponent.vx * before;
    const z = rider.z - opponent.z - opponent.vz * before;
    const dx = pose.x - opponent.x - opponent.vx * after - x;
    const dz = pose.z - opponent.z - opponent.vz * after - z;
    const sweepSquared = dx * dx + dz * dz;
    const approach = -(x * dx + z * dz);
    if (approach <= 0 || sweepSquared < (BUMP_MIN_SPEED * duration) ** 2) continue;
    const fraction = Math.min(1, approach / sweepSquared);
    const y = rider.y + (pose.y - rider.y) * fraction;
    const contactX = x + dx * fraction, contactZ = z + dz * fraction;
    const separation = Math.hypot(contactX, contactZ);
    if (fraction >= nearestFraction || Math.abs(y - opponent.y) >= .75 || separation > BUMP_RADIUS) continue;
    contact = opponent;
    nearestFraction = fraction;
    // A direct hit can have coincident centers. In that case push back along the incoming motion.
    const apart = separation > .001;
    const length = apart ? separation : Math.sqrt(sweepSquared);
    bumpX = (apart ? contactX : -dx) / length;
    bumpZ = (apart ? contactZ : -dz) / length;
  }
  if (!contact) return;
  for (const kart of [rider, contact]) {
    kart.kartBumps++;
    kart.bumpUntil = now + BUMP_MS;
    kart.bumpX = kart === rider ? bumpX : -bumpX;
    kart.bumpZ = kart === rider ? bumpZ : -bumpZ;
    kart.nextBumpAt = now + BUMP_COOLDOWN_MS;
  }
}

function firePulse(race, rider, pose, heading, now) {
  if (!eligibleForContact(race, rider, now)) return;
  const fx = Math.sin(heading), fz = Math.cos(heading);
  let target = null, closest = Infinity;
  for (const opponent of race.players) {
    if (opponent === rider || !eligibleForContact(race, opponent, now) || Math.abs(opponent.y - pose.y) >= .9) continue;
    const x = opponent.x - pose.x, z = opponent.z - pose.z;
    const distance = x * fx + z * fz;
    if (distance < .5 || distance > 9 || distance >= closest || Math.abs(x * fz - z * fx) > 1.15) continue;
    target = opponent;
    closest = distance;
  }
  if (!target) return;
  if (consumeShield(target, now)) {
    target.pulseBlocks++;
  } else {
    target.slowUntil = now + SLOW_MS;
    target.pulseHits++;
  }
}

function stealHeldItem(race, rider, pose, heading, now) {
  if (!eligibleForContact(race, rider, now)) return;
  const forwardX = Math.sin(heading), forwardZ = Math.cos(heading);
  let target = null, nearest = Infinity;
  for (const opponent of race.players) {
    if (opponent === rider || !eligibleForContact(race, opponent, now) || opponent.shieldUntil > now
      || opponent.item < 1 || opponent.item === ITEM_MAGNET || Math.abs(opponent.y - pose.y) >= .9) continue;
    const dx = opponent.x - pose.x, dz = opponent.z - pose.z;
    const distance = dx * dx + dz * dz;
    const forward = dx * forwardX + dz * forwardZ;
    if (forward < .5 || distance > MAGNET_RANGE ** 2 || distance >= nearest
      || Math.abs(dx * forwardZ - dz * forwardX) > forward * MAGNET_SIDE_RATIO) continue;
    nearest = distance;
    target = opponent;
  }
  if (target) {
    rider.item = target.item;
    target.item = 0;
    if (enhancedItems(race)) rider.itemSerial++;
  }
}

function useRaceItem(race, track, rider, pose, now) {
  const item = rider.item;
  rider.lastItem = item;
  rider.itemUsed++;
  rider.item = 0;
  if (item === ITEM_SHIELD || item === ITEM_DOUBLE_SHIELD) {
    rider.shieldUntil = now + SHIELD_MS;
    if (enhancedItems(race)) rider.shieldCharges = item === ITEM_DOUBLE_SHIELD ? 2 : 1;
    return;
  }
  if (item === ITEM_SPRING) {
    rider.slowUntil = 0;
    return;
  }
  const heading = (pose.yaw % 360) * Math.PI / 180;
  if (item === ITEM_PULSE) {
    firePulse(race, rider, pose, heading, now);
    return;
  }
  if (item === ITEM_MAGNET && (enhancedItems(race) || track.layoutVersion === canyonRaceLayoutVersion)) {
    stealHeldItem(race, rider, pose, heading, now);
    return;
  }
  if (item !== ITEM_TRAP) return;
  const [centerX, y, centerZ] = track.island;
  const x = pose.x - centerX - Math.sin(heading) * TRAP_OFFSET;
  const z = pose.z - centerZ - Math.cos(heading) * TRAP_OFFSET;
  const scale = Math.min(1, (track.radius - .55) / Math.hypot(x, z));
  if (race.traps.length >= MAX_TRAPS) race.traps.shift();
  race.traps.push({ id: race.nextTrapId++, ownerId: rider.id, x: centerX + x * scale, y: y + .12,
    z: centerZ + z * scale, armedAt: now + TRAP_ARM_MS, expiresAt: now + TRAP_MS });
}

function collectRaceItem(race, track, rider, raw, crossing, now) {
  if (rider.item || (rider.nextGate !== 1 && rider.nextGate !== 2)) return;
  if (enhancedItems(race)) {
    const box = raceItemBoxCrossing(track, rider.nextGate, rider, raw, crossing);
    if (box < 0 || race.boxReadyAt[box] > now) return;
    race.boxReadyAt[box] = now + ITEM_BOX_COOLDOWN_MS;
    rider.itemBox = box;
    rider.itemSerial++;
  } else {
    const gate = track.gates[rider.nextGate], mask = 1 << rider.nextGate;
    const x = rider.x + (raw.x - rider.x) * crossing - gate.x;
    const z = rider.z + (raw.z - rider.z) * crossing - gate.z;
    if (Math.abs(x * gate.dz - z * gate.dx) > 2 || rider.itemLapMask & mask) return;
    rider.itemLapMask |= mask;
  }
  rider.item = rollItem(race);
}

function acceptPose(race, rider, raw, sequence, now) {
  if (!raw || raw.layoutVersion !== race.layoutVersion || raw.raceId !== race.id
    || !isOpen(rider) || sequence <= rider.sequence || now < race.startAt) return false;
  if (![raw.x, raw.y, raw.z, raw.yaw].every(Number.isFinite)) return false;
  const track = raceTracks[race.track];
  if (Math.hypot(raw.x - track.island[0], raw.z - track.island[2]) > track.radius + .75
      || Math.abs(raw.y - track.island[1]) > 1.25) return false;
  const elapsed = Math.min(2, Math.max(.05, (now - rider.at) / 1000));
  const dx = raw.x - rider.x, dz = raw.z - rider.z;
  const distance = Math.hypot(dx, dz);
  const moving = distance > .005 || Math.abs(raw.y - rider.y) > .01
    || Math.abs((((raw.yaw - rider.yaw) + 180) % 360 + 360) % 360 - 180) > .2;
  const usesItem = rider.item > 0 && raw.itemUse === rider.itemUsed + 1
    && (!enhancedItems(race) || raw.itemSerial === rider.itemSerial);
  const recovery = Number.isInteger(raw.recovery) && raw.recovery > rider.recovery && raw.recovery <= 250;
  if (recovery) {
    const previousGate = (rider.nextGate + track.gates.length - 1) % track.gates.length;
    const spawn = raceGateSpawn(track.gates[previousGate]);
    if (Math.hypot(raw.x - spawn.x, raw.z - spawn.z) > 3.25 + Math.min(.55, elapsed) * 19) return false;
    rider.recovery = raw.recovery;
    rider.penaltyMs += RESET_MS;
    rider.contactGraceUntil = now + RECOVERY_CONTACT_GRACE_MS;
  } else {
    if (distance > elapsed * 23 + 1.4) return false;
    const hitTrap = applyTrapHits(race, rider, raw, now);
    const hitCourse = race.layoutVersion === track.layoutVersion
      && now >= (rider.courseSlowUntil ?? 0)
      && raceObstacleCrossing(track, rider, raw, now - race.startAt);
    if (hitCourse) {
      rider.courseHits = (rider.courseHits ?? 0) + 1;
      rider.courseSlowUntil = now + track.obstacle.slowMs;
      rider.slowUntil = Math.max(rider.slowUntil, rider.courseSlowUntil);
    }
    if (!moving && !usesItem && !hitTrap && !hitCourse) return false;
    const crossing = gateCrossing(track, rider.nextGate, rider, raw);
    if (crossing !== null) {
      collectRaceItem(race, track, rider, raw, crossing, now);
      if (rider.nextGate === 0) {
        if (rider.lap === LAP_COUNT) {
          const latestSampleStart = Math.max(rider.at, now - 250);
          rider.finishedAt = Math.round(latestSampleStart + crossing * (now - latestSampleStart));
          rider.timeMs = Math.max(1, rider.finishedAt - race.startAt) + rider.penaltyMs;
        } else { rider.lap++; rider.itemLapMask = 0; }
      }
      rider.nextGate = (rider.nextGate + 1) % track.gates.length;
    }
    if (!rider.finishedAt) applyKartContact(race, rider, raw, now);
  }
  if (usesItem && !recovery && !rider.finishedAt) useRaceItem(race, track, rider, raw, now);
  const speedScale = recovery ? 0 : Math.min(1 / elapsed, distance > 0 ? 23 / distance : 0);
  Object.assign(rider, { x: raw.x, y: raw.y, z: raw.z, yaw: ((raw.yaw % 360) + 360) % 360,
    vx: dx * speedScale, vz: dz * speedScale, sequence, at: now });
  return true;
}

/** Single-process race for a room coordinator. Caller supplies authenticated player IDs and server time. */
export function createInMemoryRaceMatch({ hostId, hostName, track, kart, itemRulesVersion, layoutVersion, now = Date.now(), fail = raceError }) {
  const race = createRace(hostId, hostName, track, kart, now, fail, itemRulesVersion, layoutVersion);
  const connected = new Set([hostId]);
  let revision = 1, updatedAt = now;

  function change(time) {
    revision++;
    updatedAt = time;
  }

  function advance(time) {
    if (applyPresence(race, connected, time)) change(time);
  }

  function snapshot(time) {
    const result = publicRace(race, revision, time, updatedAt);
    if (result) result.traps = result.traps.map(trap => ({ ...trap }));
    return result;
  }

  function requireLobby(time) {
    advance(time);
    if (race.status !== 'lobby') fail(409, 'race_not_open', 'Tento štart už nie je otvorený.');
  }

  return {
    view(time = Date.now()) {
      advance(time);
      return snapshot(time);
    },
    join(playerId, name, selectedKart, time = Date.now()) {
      requireLobby(time);
      if (!validIndex(selectedKart, 4)) fail(400, 'invalid_race_choice', 'Vyber platnú motokáru.');
      if (joinRider(race, playerId, name, selectedKart, fail)) change(time);
      connected.add(playerId);
      return snapshot(time);
    },
    start(playerId, time = Date.now()) {
      requireLobby(time);
      requireStart(race, playerId, fail);
      startRace(race, time);
      change(time);
      return snapshot(time);
    },
    leave(playerId, time = Date.now()) {
      advance(time);
      connected.delete(playerId);
      if (removeRider(race, playerId)) {
        finishIfEmpty(race);
        change(time);
      }
      return snapshot(time);
    },
    pulse(playerId, pose, sequence, time = Date.now()) {
      advance(time);
      if (race.status !== 'running' || !connected.has(playerId) || pose?.layoutVersion !== race.layoutVersion
        || !Number.isInteger(sequence) || sequence < 1 || sequence > 2147483647) return false;
      const rider = race.players.find(player => player.id === playerId);
      if (!rider || !acceptPose(race, rider, pose, sequence, time)) return false;
      finishIfEmpty(race);
      change(time);
      return true;
    },
  };
}

function raceError(status, code, message) {
  throw Object.assign(new Error(message), { status, code });
}

export function createRoomRaceHandler({ fail, presenceMs }) {
  const raceRowStatement = (db, code) => db.prepare('SELECT state_json,revision,updated_at FROM unity_battles WHERE id=? AND room_code=?')
    .bind(key(code), code);
  const row = (db, code) => raceRowStatement(db, code).first();
  const membersStatement = (db, code, now) => db.prepare('SELECT player_id,presence_json FROM unity_room_members WHERE room_code=? AND last_seen>=?')
    .bind(code, now - presenceMs);

  async function update(db, code, now, mutate, suppliedMembers = null, joinerId = null, suppliedRow, commitPose) {
    for (let retry = 0; retry < 12; retry++) {
      let current, members;
      if (retry > 0 && commitPose) {
        const [raceRow, liveMembers] = await db.batch([raceRowStatement(db, code), membersStatement(db, code, now)]);
        current = raceRow.results[0];
        members = liveMembers.results;
      } else {
        current = retry === 0 && suppliedRow !== undefined ? suppliedRow : await row(db, code);
        if (current) members = retry === 0 && suppliedMembers !== null ? suppliedMembers : (await membersStatement(db, code, now).all()).results;
      }
      if (!current) return null;
      const live = new Set(members.map(member => member.player_id));
      const race = JSON.parse(current.state_json);
      let acceptedPose = false;
      if (compatible(race)) {
        applyPresence(race, live, now);
        if (mutate) acceptedPose = await mutate(race, members);
        finishIfEmpty(race);
      } else if (activeRace(race)) {
        race.status = 'cancelled';
        for (const rider of race.players) if (isOpen(rider)) rider.abandoned = true;
      }
      const encoded = JSON.stringify(race);
      if (encoded === current.state_json) return publicRace(race, current.revision, now, current.updated_at);
      const sql = 'UPDATE unity_battles SET state_json=?,status=?,revision=revision+1,updated_at=? WHERE id=? AND revision=?';
      const statement = db.prepare(joinerId ? sql+` AND NOT EXISTS (
        SELECT 1 FROM unity_room_members WHERE room_code=? AND player_id=? AND json_type(presence_json,'$.wild')='object'
      )` : sql).bind(encoded, `race_${race.status}`, now, key(code), current.revision,
        ...(joinerId ? [code,joinerId] : []));
      const written = acceptedPose && commitPose ? await commitPose(statement) : await statement.run();
      if (changed(written)) return publicRace(race, current.revision + 1, now, now);
      if (joinerId && await inWild(db,code,joinerId))
        fail(409,'race_wild_busy','Pred pretekmi sa vráť z Divočiny.');
    }
    fail(409, 'race_busy', 'Preteky sa práve aktualizujú. Skús to znova.');
  }

  async function requireNoBattle(db, code, playerId) {
    const battle = await db.prepare("SELECT id FROM unity_battles WHERE room_code=? AND status IN ('challenge','active') AND (left_id=? OR right_id=?) LIMIT 1")
      .bind(code, playerId, playerId).first();
    if (battle) fail(409, 'race_duel_busy', 'Najprv dokonči alebo zruš prebiehajúci súboj.');
  }

  async function inWild(db,code,playerId) {
    return db.prepare(`SELECT 1 FROM unity_room_members WHERE room_code=? AND player_id=?
      AND json_type(presence_json,'$.wild')='object'`).bind(code,playerId).first();
  }

  async function leave(db, code, playerId, now, raceId = null) {
    const current = await row(db, code);
    if (!current) return;
    await update(db, code, now, race => {
      if (raceId && race.id !== raceId) return;
      removeRider(race, playerId);
    });
  }

  return {
    view: (db, code, now, members, suppliedRow) => update(db, code, now, null, members, null, suppliedRow),
    leave,
    async reserved(db, code, now, ids) {
      const current = await row(db, code);
      if (!current) return false;
      const race = JSON.parse(current.state_json);
      return compatible(race) && activeRace(race) && now < race.deadline && race.players.some(p => ids.includes(p.id) && isOpen(p));
    },
    async pulse(db, code, playerId, now, pose, sequence, {members = null, row: suppliedRow, commitPose} = {}) {
      if (!pose || !knownLayout(pose.layoutVersion) || typeof pose.raceId !== 'string' || pose.raceId.length !== 36) return false;
      const race = await update(db, code, now, race => {
        if (race.status !== 'running') return false;
        const rider = race.players.find(p => p.id === playerId);
        return !!rider && acceptPose(race, rider, pose, sequence, now);
      }, members, null, suppliedRow, commitPose);
      return race?.id === pose.raceId && race.layoutVersion === pose.layoutVersion && race.players.some(p => p.id === playerId);
    },
    async command(path, db, code, playerId, currentPresence, now, data) {
      if (path !== 'race/leave' && !knownLayout(data.layoutVersion))
        fail(409, 'race_layout_mismatch', 'Obnov Numerion na verziu 0.36 alebo novšiu, aby si sa mohol pridať k pretekom.');
      const requireLayout = race => {
        if (race.layoutVersion !== data.layoutVersion)
          fail(409, 'race_layout_mismatch', 'Všetci jazdci potrebujú rovnakú verziu trate. Obnov hru a skús to znova.');
      };
      const requireItemRules = race => {
        if (enhancedItems(race) && data.itemRulesVersion !== ITEM_RULES_VERSION)
          fail(409, 'race_items_mismatch', 'Tieto preteky používajú nové predmety. Obnov Numerion a skús to znova.');
      };
      if (path === 'race/create') {
        if (data.itemRulesVersion != null && data.itemRulesVersion !== 0 && data.itemRulesVersion !== ITEM_RULES_VERSION)
          fail(409, 'race_items_mismatch', 'Nepodporovaná verzia pretekových predmetov. Obnov Numerion a skús to znova.');
        const race = createRace(playerId, currentPresence.name, data.track, data.kart, now, fail, data.itemRulesVersion, data.layoutVersion);
        await requireNoBattle(db, code, playerId);
        if (await inWild(db,code,playerId)) fail(409,'race_wild_busy','Pred pretekmi sa vráť z Divočiny.');
        await update(db, code, now, null);
        const written = await db.prepare(`INSERT INTO unity_battles
          (id,room_code,left_id,right_id,status,state_json,created_at,updated_at)
          SELECT ?,?,?,?,'race_lobby',?,?,? WHERE NOT EXISTS (
            SELECT 1 FROM unity_battles WHERE room_code=? AND status IN ('arena_lobby','arena_running')
              AND json_extract(state_json,'$.deadline')>?
          ) AND NOT EXISTS (
            SELECT 1 FROM unity_room_members WHERE room_code=? AND player_id=? AND json_type(presence_json,'$.wild')='object'
          )
          ON CONFLICT(id) DO UPDATE SET left_id=excluded.left_id,right_id=excluded.right_id,status=excluded.status,
          state_json=excluded.state_json,created_at=excluded.created_at,updated_at=excluded.updated_at,revision=unity_battles.revision+1
          WHERE unity_battles.status IN ('race_finished','race_cancelled')`)
          .bind(key(code), code, playerId, playerId, JSON.stringify(race), now, now,code,now,code,playerId).run();
        if (!changed(written)) fail(409, 'race_exists', 'V miestnosti už sú pripravené alebo rozbehnuté preteky.');
        return;
      }
      if (typeof data.raceId !== 'string' || data.raceId.length !== 36)
        fail(400, 'invalid_race', 'Chýba označenie pretekov.');
      if (path === 'race/leave') { await leave(db, code, playerId, now, data.raceId); return; }
      if (path === 'race/join') {
        if (!validIndex(data.kart, 4)) fail(400, 'invalid_race_choice', 'Vyber platnú motokáru.');
        await requireNoBattle(db, code, playerId);
        if (await inWild(db,code,playerId)) fail(409,'race_wild_busy','Pred pretekmi sa vráť z Divočiny.');
      }
      const race = await update(db, code, now, async current => {
        if (current.id !== data.raceId || current.status !== 'lobby')
          fail(409, 'race_not_open', 'Tento štart už nie je otvorený.');
        requireLayout(current);
        requireItemRules(current);
        if (path === 'race/join') {
          joinRider(current, playerId, currentPresence.name, data.kart, fail);
          return;
        }
        requireStart(current, playerId, fail);
        for (const rider of current.players) await requireNoBattle(db, code, rider.id);
        startRace(current, now);
      },null,path === 'race/join' ? playerId : null);
      if (!race) fail(404, 'race_missing', 'Preteky už nie sú dostupné.');
    },
  };
}
