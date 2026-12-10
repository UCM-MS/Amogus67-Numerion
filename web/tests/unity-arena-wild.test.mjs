import assert from 'node:assert/strict';
import test from 'node:test';
import {createTestD1} from './d1-adapter.mjs';
import {createUnityOnlineApi} from '../worker/unity-online.mjs';
import {createRoomArenaHandler} from '../worker/unity-arena.mjs';
import {arenaLayoutVersion, arenaSpawn, traceArenaPulse, clearArenaWalk} from '../worker/unity-arena-layout.mjs';
import {raceLayoutVersion} from '../worker/unity-race-tracks.mjs';

function fixture() {
  const db = createTestD1();
  let now = 1793620800000;
  const workers = [0,1].map(() => createUnityOnlineApi({now:() => now}));
  function advance(ms) { now += ms; }
  function jump(time) { now = Math.max(now,time); }

  async function send(path, data, player, expected = 200, isolate = player?.isolate || 0) {
    const headers = {'Content-Type':'application/json'};
    if (player) headers.Authorization = 'Bearer ' + player.identityToken;
    const result = await workers[isolate](new Request('https://game.test/api/unity/'+path,
      {method:'POST',headers,body:JSON.stringify(data)}),{DB:db});
    const body = await result.json();
    assert.equal(result.status,expected,path+' '+JSON.stringify(body));
    return body;
  }

  async function profile(name,isolate) {
    const player = await send('profile/create',{saveJson:JSON.stringify({Profile:{DisplayName:name}})},null,201);
    return {...player,name,isolate,sequence:0};
  }

  const presence = (player, at = {}) => ({name:player.name,party:['ember'],x:0,y:0,z:12,yaw:0,...at});

  async function room() {
    const [host,friend,observer,outside] = await Promise.all([
      profile('Host',0),profile('Priateľ',1),profile('Divák',0),profile('Iná izba',1),
    ]);
    const code = (await send('rooms/create',{presence:presence(host)},host)).room.code;
    for (const player of [friend,observer]) await send('rooms/join',{code,presence:presence(player)},player);
    return {host,friend,observer,outside,code};
  }

  return {db,advance,jump,send,profile,room,presence};
}

const participant = (arena, player) => arena.players.find(candidate => candidate.id === player.identityId);
const roomPeer = (room, player) => room.players.find(candidate => candidate.id === player.identityId);
const location = p => ({x:p.x,y:p.y,z:p.z,yaw:p.yaw});
const pitchPose = p => ({...location(p),pitch:p.pitch});

test('modern arena lets five-emitter clients share loadouts and keeps three-emitter lobbies compatible', async () => {
  const game = fixture();
  const {db,send} = game;
  try {
    const {host,friend,code} = await game.room();
    const command = (action,player,fields,expected=200) =>
      send('arena/'+action,{code,layoutVersion:arenaLayoutVersion,...fields},player,expected);
    await command('create',host,{weapon:4},400);
    let arena = (await command('create',host,{arsenalVersion:2,weapon:4})).room.arena;
    assert.equal(arena.arsenalVersion,2);
    assert.equal(participant(arena,host).weapon,4);
    await command('join',friend,{arenaId:arena.id,weapon:1},409);
    arena = (await command('join',friend,{arenaId:arena.id,arsenalVersion:2,weapon:3})).room.arena;
    assert.equal(participant(arena,friend).charge,6);
    await command('leave',host,{arenaId:arena.id});
    arena = (await command('create',host,{weapon:2})).room.arena;
    assert.equal(arena.arsenalVersion,1);
    await command('join',friend,{arenaId:arena.id,arsenalVersion:2,weapon:3},400);
    arena = (await command('join',friend,{arenaId:arena.id,arsenalVersion:2,weapon:1})).room.arena;
    assert.equal(participant(arena,friend).weapon,1);
  } finally { db.close(); }
});

test('arena retries a stale prefetched revision with the latest room members', async () => {
  const {db,send,room,jump} = fixture();
  try {
    const {host,friend,code} = await room();
    const command = (name,player,data = {}) => send('arena/'+name,{code,layoutVersion:arenaLayoutVersion,...data},player);
    const arenaId = (await command('create',host)).room.arena.id;
    await command('join',friend,{arenaId});
    for (const player of [host,friend]) await command('ready',player,{arenaId,ready:true});
    const started = (await command('start',host,{arenaId})).room.arena;
    const now = started.startAt + 250;
    jump(now);

    const current = await db.prepare('SELECT state_json,revision,updated_at FROM unity_battles WHERE id=?')
      .bind('arena:'+code).first();
    const stale = {row:{...current,revision:current.revision-1},members:[{player_id:host.identityId}]};
    const handler = createRoomArenaHandler({presenceMs:15000,fail(_status,error){assert.fail(error);}});
    const next = arenaSpawn(0);
    next.x += .4;
    assert.equal(await handler.pulse(db,code,host.identityId,now,{arenaId,layoutVersion:arenaLayoutVersion,...next},1,stale),true);

    const arena = await handler.view(db,code,now);
    assert.equal(arena.status,'running');
    assert.equal(participant(arena,friend).abandoned,false);
    assert.equal(participant(arena,host).x,next.x);
  } finally {
    db.close();
  }
});

test('3D layout mirrors cover and rejects tag and walking through it', () => {
  const shooter = {x:115,y:.67,z:81,yaw:0,pitch:0};
  const target = {x:115,y:.67,z:95};
  assert.equal(traceArenaPulse(shooter,[target]).target,null);
  assert.ok(traceArenaPulse(shooter,[target]).impact[2] < 88);
  assert.equal(clearArenaWalk(shooter,target),false);
  const openShooter = {...shooter,x:111};
  const openTarget = {...target,x:111};
  assert.equal(traceArenaPulse(openShooter,[openTarget]).target,openTarget);
  assert.equal(clearArenaWalk(openShooter,openTarget),true);
  const tideShooter = {x:111,y:.67,z:85,yaw:90,pitch:0};
  const tideTarget = {x:119,y:.67,z:85};
  assert.equal(traceArenaPulse(tideShooter,[tideTarget],0).target,tideTarget);
  assert.equal(traceArenaPulse(tideShooter,[tideTarget],1).target,null);
  const mineShooter = {x:119,y:.67,z:89.35,yaw:270,pitch:0};
  const mineTarget = {x:111,y:.67,z:89.35};
  assert.equal(traceArenaPulse(mineShooter,[mineTarget],0).target,mineTarget);
  assert.equal(traceArenaPulse(mineShooter,[mineTarget],2).target,null);
  const distant = {x:111,y:.67,z:104};
  const farShooter = {x:111,y:.67,z:71,yaw:0,pitch:0};
  assert.equal(traceArenaPulse(farShooter,[distant],0,26).target,null);
  assert.equal(traceArenaPulse(farShooter,[distant],0,40).target,distant);
});

test('arena owns readiness, replay-safe shot/reload, score, cover and respawn across workers', async () => {
  const game = fixture();
  const {db,send,advance,jump,presence} = game;
  try {
    const {host,friend,observer,outside,code} = await game.room();
    const command = (kind,player,data = {},expected = 200) =>
      send('arena/'+kind,{code,layoutVersion:arenaLayoutVersion,...data},player,expected);

    await command('create',outside,{},404);
    await command('create',host,{layoutVersion:999},409);
    let arena = (await command('create',host)).room.arena;
    const arenaId = arena.id;
    const named = (kind,player,data = {},expected = 200) => command(kind,player,{arenaId,...data},expected);
    assert.equal(arena.status,'lobby');
    assert.equal(participant(arena,host).ready,false);
    await send('race/create',{code,layoutVersion:raceLayoutVersion,track:0,kart:0},observer,409);
    await send('wild/enter',{code},host,409);
    await named('join',friend);
    await named('start',friend,{},403);
    await named('start',host,{},409);
    await named('ready',host,{ready:true});
    await named('start',host,{},409);
    await named('ready',friend,{ready:true});
    arena = (await named('start',host)).room.arena;
    assert.equal(arena.status,'running');
    assert.equal(participant(arena,friend).slot,1);
    assert.deepEqual(pitchPose(participant(arena,host)),arenaSpawn(0));

    let hostPose = arenaSpawn(0), friendPose = arenaSpawn(1);
    const pulse = (player,position,options = {}) => send('rooms/pulse',{code,sequence:++player.sequence,
      presence:presence(player,{x:700,z:300}),arenaPose:{arenaId,layoutVersion:arenaLayoutVersion,...position,...options}},player);
    async function step(hostNext,friendNext,ms = 500) {
      advance(ms);
      const first = await pulse(host,hostNext);
      const second = await pulse(friend,friendNext);
      assert.equal(roomPeer(first.room,host).x,0,'arena packet cannot alter academy position');
      return second.room.arena;
    }
    jump(arena.startAt+1300);
    arena = await step(hostPose,friendPose);
    assert.equal(participant(arena,host).shots,0);
    await send('rooms/respawn',{code,destination:'spawn'},host,409);
    await send('battle/challenge',{code,targetId:host.identityId},observer,409);
    await send('wild/enter',{code},friend,409);

    // The center cover blocks one shot before both fighters move to its side.
    for (let i = 0; i < 8; i++) {
      hostPose = {...hostPose,z:Math.min(81,hostPose.z+1.8)};
      friendPose = {...friendPose,x:Math.min(115,friendPose.x+2.2)};
      arena = await step(hostPose,friendPose);
    }
    for (let i = 0; i < 3; i++) {
      friendPose = {...friendPose,z:Math.max(95,friendPose.z-2)};
      arena = await step(hostPose,friendPose);
    }
    assert.ok(Math.abs(participant(arena,host).z-81)<.01);
    assert.ok(Math.abs(participant(arena,friend).z-95)<.01);

    advance(500);
    arena = (await pulse(host,hostPose,{shot:1})).room.arena;
    assert.equal(participant(arena,host).shots,1);
    assert.equal(participant(arena,host).hits,0);
    assert.equal(participant(arena,friend).shield,3);
    assert.ok(participant(arena,host).impactZ < 88);

    advance(500);
    arena = (await pulse(host,hostPose,{shot:1,reload:1})).room.arena;
    assert.equal(participant(arena,host).shots,1);
    assert.equal(participant(arena,host).reload,1);
    assert.ok(participant(arena,host).reloadUntil > participant(arena,host).shotAt);
    advance(200);
    arena = (await pulse(host,hostPose,{shot:2})).room.arena;
    assert.equal(participant(arena,host).shot,2);
    assert.equal(participant(arena,host).shots,1,'reload acknowledges but does not fire');
    hostPose = {...hostPose,x:111,yaw:180};
    friendPose = {...friendPose,x:111};
    arena = await step(hostPose,friendPose,1300);
    assert.equal(participant(arena,host).charge,5);
    assert.equal(participant(arena,friend).x,111);

    for (let shot = 3; shot <= 5; shot++) {
      advance(500);
      arena = (await pulse(host,hostPose,{shot,shotYaw:0,shotPitch:0})).room.arena;
    }
    const winner = participant(arena,host), knockedOut = participant(arena,friend);
    assert.equal(winner.score,1);
    assert.equal(winner.hits,3);
    assert.equal(winner.shots,4);
    assert.equal(winner.yaw,180,'movement aim and captured shot aim are independent');
    assert.equal(winner.hitAt,knockedOut.taggedAt);
    assert.ok(knockedOut.outUntil > knockedOut.taggedAt);
    assert.equal(knockedOut.shield,0);

    advance(300);
    arena = (await pulse(friend,{...friendPose,z:94},{shot:1})).room.arena;
    assert.equal(participant(arena,friend).shots,0,'knocked-out player cannot fire');
    assert.equal(participant(arena,friend).z,95);
    jump(knockedOut.outUntil+1);
    arena = (await pulse(host,hostPose,{shot:5})).room.arena;
    assert.equal(participant(arena,friend).respawn,1);
    assert.deepEqual(pitchPose(participant(arena,friend)),arenaSpawn(1));
    assert.equal(participant(arena,friend).shield,3);
    assert.ok(participant(arena,friend).safeUntil > knockedOut.outUntil);

    const result = await send('rooms/leave',{code},friend);
    assert.ok(result.ok);
    advance(300);
    arena = (await send('rooms/pulse',{code,sequence:++host.sequence,presence:presence(host)},host)).room.arena;
    assert.equal(arena.status,'finished');
    assert.equal(participant(arena,friend).abandoned,true);
  } finally { db.close(); }
});

test('Divočina is separately authorized, freezes academy coordinates, and resets only to its server arrival', async () => {
  const game = fixture();
  const {db,send,advance,presence} = game;
  try {
    const {host,friend,outside,code} = await game.room();
    const anchor = {x:-72,y:.15,z:-8.6,yaw:0};
    await send('wild/enter',{code},outside,404);
    let room = (await send('wild/enter',{code},host)).room;
    assert.deepEqual(roomPeer(room,host).wild,anchor);
    assert.deepEqual(location(roomPeer(room,host)),location(presence(host)));
    assert.equal(roomPeer(room,friend).wild,undefined);
    await send('arena/create',{code,layoutVersion:arenaLayoutVersion},host,409);
    await send('race/create',{code,layoutVersion:raceLayoutVersion,track:0,kart:0},host,409);
    await send('rooms/respawn',{code,destination:'spawn'},host,409);

    const wildPulse = async (player,wildPose,academy = {}) => (await send('rooms/pulse',{code,sequence:++player.sequence,
      presence:presence(player,academy),wildPose},player)).room;
    advance(600);
    room = await wildPulse(friend,{...anchor,z:-6.8});
    assert.equal(roomPeer(room,friend).wild,undefined,'sending a pose never enters the zone');
    room = await wildPulse(host,{...anchor,z:-7.1,yaw:-5},{x:700,z:700});
    const accepted = {...anchor,z:-7.1,yaw:355};
    assert.deepEqual(roomPeer(room,host).wild,accepted);
    assert.deepEqual(location(roomPeer(room,host)),location(presence(host)));

    advance(300);
    room = await wildPulse(host,{...anchor,x:-200});
    assert.deepEqual(roomPeer(room,host).wild,accepted);
    room = (await send('wild/enter',{code},host)).room;
    assert.deepEqual(roomPeer(room,host).wild,accepted,'repeated enter does not reposition player');
    advance(600);
    room = await wildPulse(host,{...anchor,reset:true,x:900});
    assert.deepEqual(roomPeer(room,host).wild,anchor,'fall reset uses server-owned entrance');
    for (const z of [-4.6,-.6,0]) {
      advance(650);
      room = await wildPulse(host,{...anchor,z});
      assert.equal(roomPeer(room,host).wild.z,z);
    }
    for (const x of [-76,-80,-84,-86.3]) {
      advance(650);
      room = await wildPulse(host,{...anchor,x,z:0});
      assert.equal(roomPeer(room,host).wild.x,x);
    }
    advance(750);
    room = await wildPulse(host,{...anchor,x:-86.3,z:5.2});
    assert.equal(roomPeer(room,host).wild.z,0,'off-bridge void rejects a plausible step');
    for (const x of [-90,-94,-95.3]) {
      advance(650);
      room = await wildPulse(host,{...anchor,x,z:0});
      assert.equal(roomPeer(room,host).wild.x,x,'the bridge and annex support shared movement');
    }
    room = (await send('wild/leave',{code},host)).room;
    assert.equal(roomPeer(room,host).wild,undefined);
    assert.deepEqual(location(roomPeer(room,host)),location(presence(host)));
    advance(200);
    room = await wildPulse(host,accepted,{z:13});
    assert.equal(roomPeer(room,host).z,13);
    assert.equal(roomPeer(room,host).wild,undefined);
  } finally { db.close(); }
});

test('simultaneous arena and race creation cannot reserve the same room twice', async () => {
  const game = fixture();
  const {db,send,presence} = game;
  try {
    const {host,friend,observer,code} = await game.room();
    const candidates = await Promise.allSettled([
      send('arena/create',{code,layoutVersion:arenaLayoutVersion},host),
      send('race/create',{code,layoutVersion:raceLayoutVersion,track:0,kart:0},friend),
    ]);
    assert.equal(candidates.filter(result => result.status === 'fulfilled').length,1);
    const rejected = candidates.find(result => result.status === 'rejected');
    assert.equal(rejected.reason.actual,409);
    const room = (await send('rooms/pulse',{code,sequence:1,presence:presence(observer)},observer)).room;
    assert.equal(Number(room.arena?.status === 'lobby')+Number(room.race?.status === 'lobby'),1);
  } finally { db.close(); }
});

test('2v2 needs four ready players and ends after four rounds with no friendly fire or mid-round respawn', async () => {
  const game = fixture();
  const {db,send,advance,jump,presence} = game;
  try {
    const {host,friend,observer,outside,code} = await game.room();
    const fighters = [host,friend,observer,outside];
    await send('rooms/join',{code,presence:presence(outside)},outside);
    const command = (kind,player,data = {},expected = 200) =>
      send('arena/'+kind,{code,layoutVersion:arenaLayoutVersion,...data},player,expected);

    await command('create',host,{map:3},400);
    await command('create',host,{mode:2},400);
    await command('create',host,{weapon:3},400);
    let arena = (await command('create',host,{map:0,mode:1,weapon:0})).room.arena;
    const arenaId = arena.id;
    const named = (kind,player,data = {},expected = 200) => command(kind,player,{arenaId,...data},expected);
    await named('ready',host,{ready:true});
    arena = (await named('loadout',host,{weapon:2})).room.arena;
    assert.equal(participant(arena,host).ready,false,'changing an emitter requires readiness again');
    assert.equal(participant(arena,host).charge,3);
    await named('join',friend,{weapon:1});
    for (const fighter of [host,friend]) await named('ready',fighter,{ready:true});
    await named('start',host,{},409);
    for (const fighter of [observer,outside]) {
      await named('join',fighter,{weapon:0});
      await named('ready',fighter,{ready:true});
    }
    arena = (await named('start',host)).room.arena;
    assert.equal(arena.mode,1);
    assert.equal(arena.round,1);
    assert.equal(arena.roundPhase,'countdown');
    assert.equal(arena.roundEndsAt,arena.roundStartsAt);
    assert.deepEqual(arena.players.map(player=>player.team),[0,1,0,1]);
    for (let i = 0; i < 4; i++) assert.deepEqual(pitchPose(participant(arena,fighters[i])),arenaSpawn(i,true));
    await named('loadout',friend,{weapon:0},409);
    assert.equal(participant(arena,friend).charge,8);

    let pose = fighters.map((_,slot)=>arenaSpawn(slot,true));
    let shot = 0;
    const pulse = async (slot, options={}) => {
      const player = fighters[slot];
      return (await send('rooms/pulse',{code,sequence:++player.sequence,presence:presence(player),
        arenaPose:{arenaId,layoutVersion:arenaLayoutVersion,...pose[slot],...options}},player)).room.arena;
    };
    async function step(ms, options = {}) {
      advance(ms);
      for (let i = 0; i < fighters.length; i++) arena = await pulse(i,options[i]);
      return arena;
    }

    for (let round = 1; round <= 4; round++) {
      jump(arena.roundStartsAt+1300);
      pose = fighters.map((_,slot)=>arenaSpawn(slot,true));
      for (let i = 0; i < 3; i++) {
        pose[0] = {...pose[0],x:111.2,yaw:0};
        pose[1] = {...pose[1],x:111.2,z:Math.max(97,pose[1].z-2)};
        pose[2] = {...pose[2],x:Math.max(round === 1 ? 111.2 : 115,pose[2].x-4)};
        pose[3] = {...pose[3],x:Math.max(111.2,pose[3].x-4)};
        await step(700);
      }
      assert.equal(arena.roundPhase,'active');
      if (round === 1) {
        pose[2] = {...pose[2],z:78};
        await step(800);
        await step(650,{0:{shot:++shot}});
        assert.equal(participant(arena,observer).shield,3,'friendly fire has no damage');
        assert.equal(participant(arena,host).hits,0);
        // A second press during Prizma's 600 ms cooldown is acknowledged without firing.
        await step(200,{0:{shot:++shot}});
        assert.equal(participant(arena,host).shots,1);
        assert.equal(participant(arena,host).charge,2);
        pose[2] = {...pose[2],x:115};
        await step(800);
      }

      await step(650,{0:{shot:++shot}});
      assert.equal(participant(arena,friend).shield,1,`Prizma removes two shields per hit in round ${round}`);
      await step(650,{0:{shot:++shot}});
      let eliminated = participant(arena,friend);
      assert.equal(eliminated.shield,0);
      assert.equal(eliminated.eliminated,true);
      assert.equal(eliminated.outUntil,0);
      assert.equal(arena.roundPhase,'active');
      await step(2200,{1:{shot:round}});
      eliminated = participant(arena,friend);
      assert.equal(eliminated.eliminated,true,'elimination persists past FFA respawn time');
      assert.equal(eliminated.respawn,round-1);
      assert.equal(eliminated.shots,0);

      await step(650,{0:{shot:++shot}});
      if (participant(arena,host).reloadUntil) await step(1700);
      await step(650,{0:{shot:++shot}});
      assert.equal(arena.teamScoreA,round);
      assert.equal(arena.teamScoreB,0);
      assert.equal(arena.lastRoundWinner,0);
      if (round < 4) {
        assert.equal(arena.roundPhase,'between');
        assert.equal(participant(arena,outside).eliminated,true);
        jump(arena.roundEndsAt+1);
        // Use a plain pulse during the intermission transition; server owns the respawn.
        arena = await pulse(0);
        assert.equal(arena.roundPhase,'countdown');
        assert.equal(arena.round,round+1);
        for (let i = 0; i < 4; i++) {
          const player = participant(arena,fighters[i]);
          assert.equal(player.eliminated,false);
          assert.equal(player.respawn,round);
          assert.deepEqual(pitchPose(player),arenaSpawn(i,true));
        }
      }
    }
    assert.equal(arena.status,'finished');
    assert.equal(arena.roundPhase,'finished');
    assert.equal(arena.winnerTeam,0);
  } finally { db.close(); }
});
