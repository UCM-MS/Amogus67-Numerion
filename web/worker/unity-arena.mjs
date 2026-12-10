import {arenaLayoutVersion, arenaCenter, arenaMapCount, arenaWeapons, arenaSpawn, legalArenaPosition, clearArenaWalk, traceArenaPulse} from './unity-arena-layout.mjs';

const LOBBY_MS = 120000, COUNTDOWN_MS = 3500, FREE_ROUND_MS = 90000, RESULTS_MS = 120000;
const TEAM_ROUND_MS = 60000, TEAM_NEXT_COUNTDOWN_MS = 2500, INTERMISSION_MS = 3000, TEAM_MATCH_MS = 15*60000;
const RECOVERY_MS = 1800, SAFE_MS = 1250;
const MAX_PLAYERS = 4, WIN_SCORE = 10, TEAM_WIN_SCORE = 4, SHIELD = 3;
const key = code => `arena:${code}`;
const active = arena => arena?.status === 'lobby' || arena?.status === 'running';
const changed = result => Number(result?.meta?.changes || 0);
const gameId = value => typeof value === 'string' && /^[a-f0-9-]{36}$/i.test(value);
const positionFields = ['x','y','z','yaw','pitch'];
const validIndex = (value, count) => Number.isInteger(value) && value >= 0 && value < count;
const weaponCount = version => version === 2 ? arenaWeapons.length : 3;
const teamMatch = arena => arena.mode === 1;
const isLiving = player => !player.abandoned && !player.eliminated;

function fighter(id, name, weapon) {
  return {id,name,weapon,slot:0,team:-1,x:0,y:0,z:0,yaw:0,pitch:0,poseAt:0,ready:false,abandoned:false,eliminated:false,
    score:0,shield:SHIELD,charge:arenaWeapons[weapon].capacity,shot:0,reload:0,shots:0,hits:0,shotAt:0,hitAt:0,taggedAt:0,
    impactX:0,impactY:0,impactZ:0,reloadUntil:0,outUntil:0,safeUntil:0,respawn:0,sequence:0,airAt:0};
}

function assignSlots(arena) {
  arena.players.forEach((player,slot) => {
    player.slot = slot;
    player.team = teamMatch(arena) ? slot%2 : -1;
  });
}

function place(arena, player, now) {
  Object.assign(player, arenaSpawn(player.slot,teamMatch(arena)), {poseAt:now, shield:SHIELD,
    charge:arenaWeapons[player.weapon].capacity, eliminated:false, reloadUntil:0,outUntil:0,safeUntil:now+SAFE_MS,airAt:0});
}

function beginRound(arena, startAt) {
  arena.round++;
  arena.roundPhase = 'countdown';
  arena.roundStartsAt = arena.roundEndsAt = startAt;
  for (const player of arena.players) {
    if (player.abandoned) continue;
    if (arena.round > 1) player.respawn++;
    place(arena,player,startAt);
  }
}

function finish(arena, now, winnerTeam = -1) {
  arena.status = 'finished';
  arena.roundPhase = 'finished';
  arena.roundEndsAt = now;
  arena.winnerTeam = winnerTeam;
}

function awardRound(arena, winner, now) {
  arena.lastRoundWinner = winner;
  if (winner === 0) arena.teamScoreA++;
  if (winner === 1) arena.teamScoreB++;
  if (arena.teamScoreA >= TEAM_WIN_SCORE || arena.teamScoreB >= TEAM_WIN_SCORE) {
    finish(arena,now,winner);
    return;
  }
  arena.roundPhase = 'between';
  arena.roundEndsAt = now+INTERMISSION_MS;
}

function settleTeamRound(arena, now) {
  if (arena.roundPhase !== 'active') return;
  const living = arena.players.filter(isLiving);
  const a = living.filter(player => player.team === 0), b = living.filter(player => player.team === 1);
  if (a.length && b.length && now < arena.roundEndsAt) return;
  const total = fighters => fighters.reduce((shield,player) => shield+player.shield,0);
  const advantage = a.length-b.length || total(a)-total(b);
  awardRound(arena,advantage === 0 ? -1 : advantage > 0 ? 0 : 1,now);
}

function finishIfAbandoned(arena, now) {
  const present = arena.players.filter(player => !player.abandoned);
  if (!teamMatch(arena)) {
    if (present.length < 2) finish(arena,now);
    return;
  }
  const a = present.some(player => player.team === 0), b = present.some(player => player.team === 1);
  if (!a || !b) finish(arena,now,a === b ? -1 : a ? 0 : 1);
}

function advance(arena, present, now) {
  if (!active(arena)) return;
  if (arena.status === 'lobby') {
    arena.players = arena.players.filter(player => present.has(player.id));
    assignSlots(arena);
    if (!present.has(arena.hostId) || now >= arena.deadline) {
      arena.status = 'cancelled';
      arena.roundPhase = 'finished';
    }
    return;
  }
  if (now >= arena.deadline) { finish(arena,now); return; }
  for (const player of arena.players)
    if (!present.has(player.id)) player.abandoned = true;
  finishIfAbandoned(arena,now);
  if (arena.status !== 'running') return;
  if (arena.roundPhase === 'between' && now >= arena.roundEndsAt) beginRound(arena,now+TEAM_NEXT_COUNTDOWN_MS);
  if (arena.roundPhase === 'countdown' && now >= arena.roundStartsAt) {
    arena.roundPhase = 'active';
    arena.roundEndsAt = arena.roundStartsAt+(teamMatch(arena) ? TEAM_ROUND_MS : FREE_ROUND_MS);
  }
  if (arena.roundPhase !== 'active') return;
  if (teamMatch(arena)) {
    settleTeamRound(arena,now);
    if (arena.roundPhase !== 'active') return;
  }
  for (const player of arena.players) {
    if (!isLiving(player)) continue;
    if (player.outUntil && player.outUntil <= now) {
      player.respawn++;
      place(arena,player,now);
    }
    if (player.reloadUntil && player.reloadUntil <= now) {
      player.charge = arenaWeapons[player.weapon].capacity;
      player.reloadUntil = 0;
    }
  }
}

function view(arena, revision, now, updatedAt) {
  if (arena.layoutVersion !== arenaLayoutVersion || !active(arena) && now-updatedAt >= RESULTS_MS) return null;
  const {id,status,hostId,layoutVersion,startAt,deadline,players,map,mode,round,roundPhase,roundStartsAt,roundEndsAt,
    teamScoreA,teamScoreB,winnerTeam,lastRoundWinner} = arena;
  return {id,status,hostId,layoutVersion,startAt,deadline,revision,map,mode,round,roundPhase,roundStartsAt,roundEndsAt,
    teamScoreA,teamScoreB,winnerTeam,lastRoundWinner,arsenalVersion:arena.arsenalVersion ?? 1,
    players:players.map(({sequence,airAt,...player}) => player)};
}

export function realtimeArenaMember(row, playerId, now) {
  if (!row) return null;
  const arena = JSON.parse(row.state_json);
  if (arena.layoutVersion !== arenaLayoutVersion || arena.status !== 'running' || now >= arena.deadline) return null;
  const player = arena.players.find(candidate => candidate.id === playerId && !candidate.abandoned);
  if (!player) return null;
  const {x, y, z, yaw, poseAt, respawn} = player;
  return {mode: 'arena', activityId: arena.id, map: arena.map, epoch: respawn, anchor: {x, y, z, yaw, poseAt}};
}

function move(player, pose, now, map, realtime) {
  if (!positionFields.every(field => Number.isFinite(pose[field])) || !legalArenaPosition(pose)
    || pose.pitch < -28.1 || pose.pitch > 58.1) return false;
  const dt = Math.min(.65,Math.max(realtime ? .012 : .08,(now-player.poseAt)/1000));
  const horizontalAllowance = realtime ? 11.7*dt : 8.2*dt+.42;
  const verticalAllowance = realtime ? 18*dt : 12*dt+.28;
  if (Math.hypot(pose.x-player.x,pose.z-player.z) > horizontalAllowance
    || Math.abs(pose.y-player.y) > verticalAllowance || !clearArenaWalk(player,pose,map)) return false;
  const grounded = pose.y <= arenaCenter[1]+.21;
  if (!grounded && player.airAt && now-player.airAt > 1050) return false;
  player.airAt = grounded ? 0 : player.airAt || now;
  Object.assign(player,{x:pose.x,y:pose.y,z:pose.z,yaw:(pose.yaw%360+360)%360,pitch:pose.pitch,poseAt:now});
  return true;
}

function acceptPose(arena, player, pose, sequence, now, realtime = false) {
  if (sequence <= player.sequence || player.abandoned) return;
  player.sequence = sequence;
  const shoot = Number.isSafeInteger(pose.shot) && pose.shot === player.shot+1;
  const reload = Number.isSafeInteger(pose.reload) && pose.reload === player.reload+1;
  if (shoot) player.shot++;
  if (reload) player.reload++;
  if (arena.roundPhase !== 'active' || !isLiving(player) || player.outUntil || !move(player,pose,now,arena.map,realtime)) return;
  const weapon = arenaWeapons[player.weapon];
  if (reload && !player.reloadUntil && player.charge < weapon.capacity) player.reloadUntil = now+weapon.reload;
  if (!shoot || player.reloadUntil || !player.charge || player.shotAt && now-player.shotAt < weapon.cadence) return;

  player.shots++;
  player.shotAt = now;
  if (--player.charge === 0) player.reloadUntil = now+weapon.reload;
  const candidates = arena.players.filter(other => other !== player && isLiving(other) && !other.outUntil);
  const aim = Number.isFinite(pose.shotYaw) && Number.isFinite(pose.shotPitch)
    ? {...player,yaw:(pose.shotYaw%360+360)%360,pitch:Math.max(-28,Math.min(58,pose.shotPitch))} : player;
  const {target,impact} = traceArenaPulse(aim,candidates,arena.map,weapon.range);
  [player.impactX,player.impactY,player.impactZ] = impact;
  if (!target || target.safeUntil > now || teamMatch(arena) && target.team === player.team) return;
  player.hits++;
  player.hitAt = now;
  target.taggedAt = now;
  target.shield = Math.max(0,target.shield-weapon.damage);
  if (target.shield > 0) return;
  target.reloadUntil = 0;
  player.score++;
  if (teamMatch(arena)) {
    target.eliminated = true;
    settleTeamRound(arena,now);
  } else {
    target.outUntil = now+RECOVERY_MS;
    if (player.score >= WIN_SCORE) finish(arena,now);
  }
}

function createArena(playerId,name,data,now,fail) {
  const map = data.map ?? 0, mode = data.mode ?? 0, weapon = data.weapon ?? 0;
  const arsenalVersion = data.arsenalVersion === 2 ? 2 : 1;
  if (!validIndex(map,arenaMapCount) || !validIndex(mode,2) || !validIndex(weapon,weaponCount(arsenalVersion)))
    fail(400,'invalid_arena_loadout','Vyber platnú mapu, režim a emitor.');
  const arena = {id:crypto.randomUUID(),hostId:playerId,status:'lobby',layoutVersion:arenaLayoutVersion,map,mode,arsenalVersion,
    startAt:0,deadline:now+LOBBY_MS,round:0,roundPhase:'waiting',roundStartsAt:0,roundEndsAt:0,
    teamScoreA:0,teamScoreB:0,winnerTeam:-1,lastRoundWinner:-1,players:[fighter(playerId,name,weapon)]};
  assignSlots(arena);
  return arena;
}

function applyLobbyCommand(arena,path,playerId,name,data,now,fail) {
  if (arena.id !== data.arenaId || arena.status !== 'lobby')
    fail(409,'arena_not_open','Táto aréna už nie je otvorená.');
  if (path === 'arena/ready' && typeof data.ready !== 'boolean') fail(400,'invalid_ready','Potvrď pripravenosť.');
  if (path === 'arena/join' && arena.arsenalVersion === 2 && data.arsenalVersion !== 2)
    fail(409,'arena_arsenal_mismatch','Tento zápas používa nové vysielače. Obnov Numerion a skús sa pridať znova.');
  const weapon = path === 'arena/join' ? data.weapon ?? 0 : data.weapon;
  if ((path === 'arena/join' || path === 'arena/loadout') && !validIndex(weapon,weaponCount(arena.arsenalVersion)))
    fail(400,'invalid_arena_loadout','Vyber platný emitor.');
  const mine = arena.players.find(player => player.id === playerId);
  if (path === 'arena/join') {
    if (mine) return;
    if (arena.players.length >= MAX_PLAYERS) fail(409,'arena_full','Aréna má štyri miesta.');
    arena.players.push(fighter(playerId,name,weapon));
    assignSlots(arena);
    return [playerId];
  }
  if (!mine) fail(403,'arena_not_joined','Najprv sa pridaj do arény.');
  if (path === 'arena/ready') { mine.ready = data.ready; return; }
  if (path === 'arena/loadout') {
    if (mine.weapon === weapon) return;
    mine.weapon = weapon;
    mine.charge = arenaWeapons[weapon].capacity;
    mine.ready = false;
    return;
  }
  if (arena.hostId !== playerId) fail(403,'arena_host_only','Štart spúšťa organizátor.');
  const minimum = teamMatch(arena) ? MAX_PLAYERS : 2;
  if (arena.players.length < minimum || arena.players.some(player => !player.ready))
    fail(409,'arena_waiting',teamMatch(arena)
      ? 'Na zápas 2 proti 2 musia byť pripravení štyria hráči.'
      : 'Na štart treba aspoň dvoch hráčov a všetci musia byť pripravení.');
  arena.status = 'running';
  arena.startAt = now+COUNTDOWN_MS;
  arena.deadline = arena.startAt+(teamMatch(arena) ? TEAM_MATCH_MS : FREE_ROUND_MS);
  assignSlots(arena);
  beginRound(arena,arena.startAt);
  return arena.players.map(player => player.id);
}

function leaveArena(arena,playerId,now,arenaId) {
  if (arenaId && arena.id !== arenaId || !active(arena)) return;
  const player = arena.players.find(candidate => candidate.id === playerId);
  if (!player) return;
  if (arena.status === 'lobby') {
    if (playerId === arena.hostId) {
      arena.status = 'cancelled';
      arena.roundPhase = 'finished';
    } else {
      arena.players = arena.players.filter(candidate => candidate !== player);
      assignSlots(arena);
    }
  } else {
    player.abandoned = true;
    finishIfAbandoned(arena,now);
    if (arena.status === 'running' && teamMatch(arena)) settleTeamRound(arena,now);
  }
}

export function createInMemoryArena({fail}) {
  let arena = null, revision = 0, updatedAt = 0;
  return {
    advance(present,now) {
      if (!active(arena)) return;
      const prior = [arena.status,arena.roundPhase,arena.round,arena.players.length,arena.players.map(p=>[p.abandoned,p.outUntil,p.reloadUntil].join(':')).join(',')].join('/');
      advance(arena,present,now);
      const next = [arena.status,arena.roundPhase,arena.round,arena.players.length,arena.players.map(p=>[p.abandoned,p.outUntil,p.reloadUntil].join(':')).join(',')].join('/');
      if (prior !== next) { revision++; updatedAt = now; }
    },
    command(action,playerId,name,data,now) {
      if (action === 'create') {
        if (active(arena)) fail(409,'arena_exists','V miestnosti už prebieha aréna.');
        arena = createArena(playerId,name,data,now,fail);
      } else {
        if (!arena) fail(404,'arena_missing','Aréna už nie je dostupná.');
        if (!gameId(data.arenaId)) fail(400,'invalid_arena','Chýba označenie arény.');
        if (action === 'leave') leaveArena(arena,playerId,now,data.arenaId);
        else applyLobbyCommand(arena,'arena/'+action,playerId,name,data,now,fail);
      }
      revision++;
      updatedAt = now;
    },
    pose(playerId,pose,sequence,now) {
      if (!arena || arena.status !== 'running' || arena.id !== pose?.arenaId || pose.layoutVersion !== arenaLayoutVersion) return;
      const player = arena.players.find(candidate => candidate.id === playerId);
      if (!player || player.abandoned || sequence <= player.sequence) return;
      acceptPose(arena,player,pose,sequence,now,true);
      revision++;
      updatedAt = now;
    },
    snapshot(now) { return arena ? view(arena,revision,now,updatedAt) : null; },
  };
}

// Candidate IDs are authored server-side. Guard atomically at the same write as joining/starting.
const clearParticipants = `NOT EXISTS (
  SELECT 1 FROM unity_room_members AS member, json_each(?) AS selected
  WHERE member.room_code=? AND member.player_id=selected.value AND json_type(member.presence_json,'$.wild')='object'
) AND NOT EXISTS (
  SELECT 1 FROM unity_battles AS duel, json_each(?) AS selected
  WHERE duel.room_code=? AND duel.status IN ('challenge','active') AND selected.value IN (duel.left_id,duel.right_id)
)`;
const guards = (ids, code) => [JSON.stringify(ids),code,JSON.stringify(ids),code];

export function createRoomArenaHandler({fail,presenceMs}) {
  const row = (db,code) => db.prepare('SELECT state_json,revision,updated_at FROM unity_battles WHERE id=? AND room_code=?')
    .bind(key(code),code).first();
  const members = async (db,code,now) => (await db.prepare(
    'SELECT player_id,presence_json FROM unity_room_members WHERE room_code=? AND last_seen>=?')
    .bind(code,now-presenceMs).all()).results;
  const available = async (db,code,ids) => !!(await db.prepare(`SELECT 1 WHERE ${clearParticipants}`).bind(...guards(ids,code)).first());

  async function update(db,code,now,mutate,knownMembers = null,knownRow) {
    for (let retry = 0; retry < 8; retry++) {
      const current = retry === 0 && knownRow !== undefined ? knownRow : await row(db,code);
      if (!current) return null;
      const currentMembers = retry === 0 && knownMembers !== null ? knownMembers : await members(db,code,now);
      const present = new Set(currentMembers.map(member => member.player_id));
      const arena = JSON.parse(current.state_json);
      let guardIds = [];
      if (arena.layoutVersion === arenaLayoutVersion) {
        advance(arena,present,now);
        if (mutate) guardIds = await mutate(arena) ?? [];
      } else if (active(arena)) arena.status = 'cancelled';
      const encoded = JSON.stringify(arena);
      if (encoded === current.state_json) return view(arena,current.revision,now,current.updated_at);
      const sql = 'UPDATE unity_battles SET state_json=?,status=?,revision=revision+1,updated_at=? WHERE id=? AND revision=?';
      const written = await db.prepare(guardIds.length ? sql+' AND '+clearParticipants : sql).bind(
        encoded,`arena_${arena.status}`,now,key(code),current.revision,...(guardIds.length ? guards(guardIds,code) : [])).run();
      if (changed(written)) return view(arena,current.revision+1,now,now);
      if (guardIds.length && !await available(db,code,guardIds))
        fail(409,'arena_player_busy','Najprv ukonči súboj alebo sa vráť z Divočiny.');
    }
    fail(409,'arena_busy','Aréna sa práve aktualizuje. Skús to znova.');
  }

  async function leave(db,code,playerId,now,arenaId = null) {
    const current = await row(db,code);
    if (!current) return;
    await update(db,code,now,arena => leaveArena(arena,playerId,now,arenaId));
  }

  return {
    view: (db,code,now,knownMembers,knownRow) => update(db,code,now,null,knownMembers,knownRow),
    leave,
    async reserved(db,code,now,ids) {
      const current = await row(db,code);
      if (!current) return false;
      const arena = JSON.parse(current.state_json);
      return arena.layoutVersion === arenaLayoutVersion && active(arena) && now < arena.deadline
        && arena.players.some(player => !player.abandoned && ids.includes(player.id));
    },
    async pulse(db,code,playerId,now,pose,sequence,{members:knownMembers = null,row:knownRow} = {}) {
      // A running membership reserves academy presence even if this pulse omits arena movement.
      const current = knownRow === undefined ? await row(db,code) : knownRow;
      if (!current) return false;
      const previous = JSON.parse(current.state_json);
      if (previous.layoutVersion !== arenaLayoutVersion || previous.status !== 'running'
        || !previous.players.some(player => player.id === playerId && !player.abandoned)) return false;
      if (pose?.layoutVersion === arenaLayoutVersion && gameId(pose.arenaId) && pose.arenaId === previous.id) {
        await update(db,code,now,arena => {
          if (arena.id !== pose.arenaId || arena.status !== 'running') return;
          const player = arena.players.find(candidate => candidate.id === playerId);
          if (player) acceptPose(arena,player,pose,sequence,now);
        },knownMembers,current);
      }
      return true;
    },
    async command(path,db,code,playerId,presence,now,data) {
      if (path !== 'arena/leave' && data.layoutVersion !== arenaLayoutVersion)
        fail(409,'arena_layout_mismatch','Na spoločnú Pulznú arénu potrebuješ aktuálnu verziu Numerionu.');
      if (path === 'arena/create') {
        const arena = createArena(playerId,presence.name,data,now,fail);
        if (!await available(db,code,[playerId])) fail(409,'arena_player_busy','Najprv ukonči súboj alebo sa vráť z Divočiny.');
        await update(db,code,now,null);
        const written = await db.prepare(`INSERT INTO unity_battles
          (id,room_code,left_id,right_id,status,state_json,created_at,updated_at)
          SELECT ?,?,?,?,'arena_lobby',?,?,? WHERE ${clearParticipants}
          AND NOT EXISTS (SELECT 1 FROM unity_battles WHERE room_code=? AND status IN ('race_lobby','race_running')
            AND json_extract(state_json,'$.deadline')>?)
          ON CONFLICT(id) DO UPDATE SET left_id=excluded.left_id,right_id=excluded.right_id,status=excluded.status,
            state_json=excluded.state_json,created_at=excluded.created_at,updated_at=excluded.updated_at,revision=unity_battles.revision+1
          WHERE unity_battles.status IN ('arena_finished','arena_cancelled')`)
          .bind(key(code),code,playerId,playerId,JSON.stringify(arena),now,now,...guards([playerId],code),code,now).run();
        if (!changed(written)) fail(409,'arena_exists','V miestnosti už prebieha aktivita alebo je aréna pripravená.');
        return;
      }

      if (!gameId(data.arenaId)) fail(400,'invalid_arena','Chýba označenie arény.');
      if (path === 'arena/leave') { await leave(db,code,playerId,now,data.arenaId); return; }
      const arena = await update(db,code,now,
        current => applyLobbyCommand(current,path,playerId,presence.name,data,now,fail));
      if (!arena) fail(404,'arena_missing','Aréna už nie je dostupná.');
    },
  };
}
