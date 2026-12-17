import assert from 'node:assert/strict';
import {createTestD1} from './d1-adapter.mjs';
import {createUnityOnlineApi} from '../worker/unity-online.mjs';
import {createBattle,submit,availability,actionId,effectiveness} from '../worker/unity-battle.mjs';
import questions from '../worker/unity-curriculum.mjs';

let assertions=0,time=1793620800000;const db=createTestD1(),api=createUnityOnlineApi({questions,now:()=>time});
const check=(value,message)=>{assert.ok(value,message);assertions++;};
const equal=(actual,expected,message)=>{assert.deepEqual(actual,expected,message);assertions++;};
const save=name=>JSON.stringify({Profile:{DisplayName:name,Grade:7,Progress:{XP:0,Coins:0}},Companions:{Owned:[{SpeciesId:'ember'}],EquippedId:'ember'},Purchases:[]});
const presence=(name='Hráč',pet='ember')=>({name,pet,party:[pet],petGear:0,skin:2,outfit:4,hair:1,accessory:0,grade:7,x:0,y:0,z:12,yaw:180});
async function request(path,data={},token='',expected=200,headers={},database=db){const response=await api(new Request('https://lumen.test/api/unity/'+path,{method:'POST',headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{}),...headers},body:JSON.stringify(data)}),{DB:database});equal(response.status,expected,path+' status');const result=await response.json();equal(result.ok,expected<400,path+' ok');return result;}
async function identity(name){return await request('profile/create',{saveJson:save(name)},'',201);}
async function pulse(person,code,sequence,p=presence(person.identityId.slice(0,4))){return await request('rooms/pulse',{code,sequence,presence:p},person.identityToken);}
async function battleState(id){return JSON.parse((await db.prepare('SELECT state_json FROM unity_battles WHERE id=?').bind(id).first()).state_json);}

try{
  const alice=await identity('Alica'),bob=await identity('Boris'),stranger=await identity('Niekto');
  check(alice.identityToken.length===101,'pairing secret has UUID + 256 random bits');
  await request('profile/load',{},'',401);await request('profile/load',{},alice.identityToken.replace(/.$/,'Z'),401);
  await request('profile/load',{},alice.identityToken,403,{Origin:'https://evil.test'});
  const paired=await request('profile/load',{},alice.identityToken);equal(paired.identityId,alice.identityId,'another device can load same identity with private pairing code');
  await request('profile/save',{profileRevision:1,saveJson:save('Nová Alica')},alice.identityToken);
  await request('profile/save',{profileRevision:1,saveJson:save('Stará Alica')},alice.identityToken,409);
  equal(JSON.parse((await request('profile/load',{},alice.identityToken)).saveJson).Profile.DisplayName,'Nová Alica','stale device cannot overwrite newer progress');
  await request('profile/save',{profileRevision:2,saveJson:'{"Profile":{},"constructor":{}}'},alice.identityToken,400);

  const made=await request('rooms/create',{presence:presence('Alica')},alice.identityToken),code=made.room.code;
  check(/^[A-Z2-9]{6}$/.test(code),'join code valid');
  const joined=await request('rooms/join',{code,presence:presence('Boris','astra')},bob.identityToken);
  equal(joined.room.players.length,2,'PC/browser clients share room');
  check(!JSON.stringify(joined.room).includes('identityToken')&&!JSON.stringify(joined.room).includes(alice.identityToken),'roster never exposes pairing secret');
  await request('rooms/pulse',{code,sequence:1,presence:presence()},'',401);
  const wrongToken=alice.identityToken.slice(0,-1)+(alice.identityToken.endsWith('0')?'1':'0');
  await request('rooms/pulse',{code,sequence:1,presence:presence()},wrongToken,401);
  await request('rooms/pulse',{code:'invalid',sequence:1,presence:presence()},alice.identityToken,400);
  await request('rooms/pulse',{code,sequence:1,presence:presence()},stranger.identityToken,404);
  const pulseQueries=[],pulseBatches=[],standaloneCalls=[];
  function trackStatement(statement) {
    return new Proxy(statement, {
      get(target,key) {
        if(key==='bind')return (...args)=>trackStatement(target.bind(...args));
        if(['first','all','run','raw'].includes(key))return (...args)=>{
          standaloneCalls.push({key,sql:target.sql});
          return target[key](...args);
        };
        return target[key];
      }
    });
  }
  const measuredDb={
    ...db,
    prepare(sql){pulseQueries.push(sql);return trackStatement(db.prepare(sql));},
    batch(statements){pulseBatches.push(statements.map(statement=>statement.sql));return db.batch(statements);}
  };
  time+=200;
  let moved=await request('rooms/pulse',{code,sequence:1,presence:{...presence('Alica'),x:1}},alice.identityToken,200,{},measuredDb);
  const confirmed=moved.room.players.find(p=>p.id===alice.identityId);
  equal(confirmed.x,1,'plausible movement replicated');
  equal(pulseQueries.filter(sql=>sql.includes('unity_profiles')).length,1,'one lookup combines authentication and membership');
  check(pulseQueries.every(sql=>!sql.includes('save_json')&&!sql.includes('UPDATE unity_rooms')),'ordinary pulse skips cloud save and a fresh room heartbeat');
  equal(pulseBatches.length,2,'ordinary movement uses two D1 calls');
  equal(standaloneCalls,[],'ordinary movement does not issue standalone database calls');
  check(pulseBatches[1].some(sql=>sql.includes('UPDATE unity_room_members'))&&pulseBatches[1].some(sql=>sql.includes('ORDER BY player_id')),
    'movement and the returned roster share the final transaction');

  time+=40;
  const throttled=await pulse(alice,code,2,{...presence('Alica'),x:1.5});
  const still=throttled.room.players.find(p=>p.id===alice.identityId);
  equal([still.x,still.seenAt],[confirmed.x,confirmed.seenAt],'rate-limited movement leaves the confirmed pose and timestamp intact');
  time+=200;moved=await pulse(alice,code,2,{...presence('Alica'),x:1.5});
  equal(moved.room.players.find(p=>p.id===alice.identityId).x,1.5,'rate-limited movement does not consume its sequence number');

  time+=200;moved=await pulse(alice,code,3,{...presence('Alica'),x:70});
  equal(moved.room.players.find(p=>p.id===alice.identityId).x,1.5,'teleport spoof corrected');
  time+=200;await request('rooms/pulse',{code,sequence:4,presence:{...presence(),x:null}},alice.identityToken,400);
  await request('rooms/beacon',{code,beaconIndex:0},alice.identityToken,409);
  let respawn=await request('rooms/respawn',{code,destination:'course'},alice.identityToken);
  equal(respawn.room.players.find(p=>p.id===alice.identityId).courseCheckpoint,0,'server permits defined course start');
  await request('rooms/respawn',{code,destination:'checkpoint',checkpoint:8},alice.identityToken,400);
  respawn=await request('rooms/respawn',{code,destination:'spawn'},alice.identityToken);
  equal(respawn.room.players.find(p=>p.id===alice.identityId).z,12,'server spawn reset');
  for(const [index,anchor]of [[0,[-70,.15,58]],[1,[70,.15,58]],[2,[-70,.15,-58]],[3,[0,.15,12]]]){
    respawn=await request('rooms/respawn',{code,destination:'expedition',checkpoint:index,x:999,y:999,z:999},alice.identityToken);
    const approved=respawn.room.players.find(p=>p.id===alice.identityId);
    equal([approved.x,approved.y,approved.z],anchor,'portal '+index+' uses canonical anchor and ignores injected coordinates');
    equal(approved.courseCheckpoint,-1,'portal leaves parkour checkpoint state');
    time+=200;
    const returned=await pulse(alice,code,10+index,{...presence('Alica'),x:anchor[0]+.5,y:anchor[1],z:anchor[2]});
    equal(returned.room.players.find(p=>p.id===alice.identityId).x,anchor[0]+.5,'ordinary walking works after portal '+index);
  }
  await request('rooms/respawn',{code,destination:'expedition',checkpoint:4},alice.identityToken,400);
  await request('rooms/respawn',{code,destination:'expedition',checkpoint:-1},alice.identityToken,400);
  await request('rooms/respawn',{code,destination:'expedition',checkpoint:'0'},alice.identityToken,400);
  await request('rooms/respawn',{code,destination:'expedition',checkpoint:0},stranger.identityToken,404);
  time+=200;await request('rooms/pulse',{code,sequence:14,presence:{...presence(),x:85}},alice.identityToken,400);

  let room=(await request('battle/challenge',{code,targetId:bob.identityId},alice.identityToken)).room;
  let duel=room.battle;
  equal(duel.status,'challenge','challenge waits for opponent');
  await request('battle/accept',{code,battleId:duel.id},alice.identityToken,403);
  duel=(await request('battle/accept',{code,battleId:duel.id},bob.identityToken)).room.battle;
  equal(duel.status,'active','challenged player accepts');
  check(duel.question.options.length===4&&!Object.hasOwn(duel.question,'correctOption'),'answer concealed');
  await request('battle/challenge',{code,targetId:bob.identityId},alice.identityToken,409);
  const initial=await battleState(duel.id);let round=duel.round;
  await request('battle/action',{code,battleId:duel.id,round,kind:0,targetSlot:0,optionIndex:0,questionId:'fake',actionId:`${duel.id}:${round}:0`},alice.identityToken,400);
  let action=(await request('battle/action',{code,battleId:duel.id,round,kind:0,targetSlot:0,optionIndex:initial.answer,questionId:duel.question.id,actionId:`${duel.id}:${round}:0`},alice.identityToken)).room.battle;
  check(action.submitted[0]&&!action.submitted[1],'one committed action');
  check(action.state.PendingActions.every(x=>x===null),'opponent cannot counter-pick hidden committed move');
  equal(action.artifactRewards.length,1,'correct mathematical answer creates one artifact receipt');
  await request('battle/action',{code,battleId:duel.id,round,kind:0,targetSlot:0,optionIndex:initial.answer,questionId:duel.question.id,actionId:`${duel.id}:${round}:0`},alice.identityToken,409);
  action=(await request('battle/action',{code,battleId:duel.id,round,kind:0,targetSlot:0,optionIndex:(initial.answer+1)%4,questionId:duel.question.id,actionId:`${duel.id}:${round}:1`},bob.identityToken)).room.battle;
  equal(action.round,round+1,'round resolves only after both commit');
  check(action.explanation.length>0&&action.correctOption===initial.answer,'completed round reveals worked solution');
  while(action.status==='active'){
    time+=200;const internal=await battleState(action.id),state=action.state;round=action.round;
    const pet=state.Teams[0].Pets[state.Teams[0].Active],kind=pet.Energy<2?1:0;
    await request('battle/action',{code,battleId:action.id,round,kind,targetSlot:0,optionIndex:internal.answer,questionId:action.question.id,actionId:`${action.id}:${round}:0`},alice.identityToken);
    action=(await request('battle/action',{code,battleId:action.id,round,kind:0,targetSlot:0,optionIndex:(internal.answer+1)%4,questionId:action.question.id,actionId:`${action.id}:${round}:1`},bob.identityToken)).room.battle;
  }
  const win=(await pulse(alice,code,20)).room.battle;
  equal(win.state.Winner,0,'math attacks win');equal(win.rewardXP,60,'winner gets canonical XP');equal(win.rewardCoins,100,'winner gets canonical coins');
  check(win.rewardId.startsWith('online-duel:'),'stable reward key enables persistent replay guard');
  const again=(await pulse(alice,code,21)).room.battle;equal(again.rewardId,win.rewardId,'repeated snapshot same reward id');
  equal((await db.prepare('SELECT COUNT(*) AS count FROM unity_battle_rewards WHERE battle_id=?').bind(win.id).first()).count,1,'server ledger never duplicates victory reward');

  time+=200;duel=(await request('battle/challenge',{code,targetId:bob.identityId},alice.identityToken)).room.battle;
  duel=(await request('battle/accept',{code,battleId:duel.id},bob.identityToken)).room.battle;
  await request('battle/action',{code,battleId:duel.id,round:1,kind:5,targetSlot:0,optionIndex:-1,questionId:'',actionId:`${duel.id}:1:0`},alice.identityToken);
  const quick=(await request('battle/action',{code,battleId:duel.id,round:1,kind:5,targetSlot:0,optionIndex:-1,questionId:'',actionId:`${duel.id}:1:1`},bob.identityToken)).room.battle;
  equal(quick.state.Teams[0].Pets[0].HP,92,'quick attack works without mathematics');equal(quick.artifactRewards.length,0,'quick attack grants no mathematical artifacts');
  await request('battle/forfeit',{code,battleId:duel.id},bob.identityToken);
  const noMath=(await pulse(alice,code,22)).room.battle;equal(noMath.rewardXP,0,'zero correct answers cannot farm forfeit rewards');

  // Parallel occupancy is decided by a single INSERT SELECT, not a racy read then insert.
  const extra=[];for(let i=0;i<15;i++)extra.push(await identity('Spolužiak'+i));
  const replies=await Promise.all(extra.map(person=>api(new Request('https://lumen.test/api/unity/rooms/join',{method:'POST',headers:{'Content-Type':'application/json',Authorization:'Bearer '+person.identityToken},body:JSON.stringify({code,presence:presence()})}),{DB:db})));
  equal(replies.filter(r=>r.status===200).length,14,'only remaining room slots join concurrently');equal(replies.filter(r=>r.status===409).length,1,'seventeenth player rejected');
  // Existing appearance field carries the new cosmetic IDs unchanged to the other platform.
  for(const accessory of [4,5,6,7]){
    time+=200;
    const seen=await pulse(alice,code,30+accessory,{...presence('Alica'),accessory,x:0,y:0,z:12});
    equal(seen.room.players.find(p=>p.id===alice.identityId).accessory,accessory,'registered wardrobe look '+accessory+' survives room projection');
    const other=await pulse(bob,code,30+accessory);
    equal(other.room.players.find(p=>p.id===alice.identityId).accessory,accessory,'second device observes wardrobe look '+accessory);
  }
  time+=200;
  equal((await pulse(alice,code,40,{...presence('Alica'),accessory:99})).room.players.find(p=>p.id===alice.identityId).accessory,7,'unknown accessory is bounded to the registered catalog');
  time+=200;
  equal((await pulse(alice,code,41,{...presence('Alica'),accessory:-1})).room.players.find(p=>p.id===alice.identityId).accessory,0,'negative accessory uses the free default');
  time+=200;
  const combined=303753;
  equal((await pulse(alice,code,42,{...presence('Alica'),accessory:combined})).room.players.find(p=>p.id===alice.identityId).accessory,combined,'six wardrobe slots survive room projection');
  equal((await pulse(bob,code,42)).room.players.find(p=>p.id===alice.identityId).accessory,combined,'second device observes the complete mix');
  time+=200;
  const reserved=(1<<18)+(7<<6)+(1<<3);
  equal((await pulse(alice,code,43,{...presence('Alica'),accessory:reserved})).room.players.find(p=>p.id===alice.identityId).accessory,4,'discard invalid slot and retain canonical legacy eyewear');
  const newWardrobeCodes=[[0,5],[0,6],[1,3],[1,4],[2,3],[2,4],[3,4],[3,5],[4,3],[4,4],[5,3],[5,4]];
  for(const [index,[slot,slotCode]] of newWardrobeCodes.entries()){
    time+=200;
    const accessory=(1<<18)|(slotCode<<(slot*3)), seq=44+index;
    await pulse(alice,code,seq,{...presence('Alica'),accessory});
    equal((await pulse(bob,code,seq)).room.players.find(p=>p.id===alice.identityId).accessory,accessory,'new wardrobe code survives a second device '+index);
  }
  time+=200;
  const newSet=(1<<18)|6|(4<<3)|(4<<6)|(5<<9)|(4<<12)|(4<<15);
  await pulse(alice,code,56,{...presence('Alica'),accessory:newSet});
  equal((await pulse(bob,code,56)).room.players.find(p=>p.id===alice.identityId).accessory,newSet,'new six-piece outfit projects to the other player');
  const storyWardrobeCodes=[[0,7],[1,5],[2,5],[3,6],[4,5],[5,5]];
  let storySet=1<<18;
  for(const [index,[slot,slotCode]] of storyWardrobeCodes.entries()){
    time+=200;
    const bits=slotCode<<(slot*3), seq=57+index;
    storySet|=bits;
    await pulse(alice,code,seq,{...presence('Alica'),accessory:(1<<18)|bits});
    equal((await pulse(bob,code,seq)).room.players.find(p=>p.id===alice.identityId).accessory,(1<<18)|bits,'chronicle cosmetic projects to a second device '+index);
  }
  time+=200;
  await pulse(alice,code,63,{...presence('Alica'),accessory:storySet});
  equal((await pulse(bob,code,63)).room.players.find(p=>p.id===alice.identityId).accessory,storySet,'complete chronicle outfit projects to a second device');
  time+=200;
  const musicianSet=(1<<18)|(6<<3)|(6<<6)|(7<<9);
  await pulse(alice,code,64,{...presence('Alica'),accessory:musicianSet});
  equal((await pulse(bob,code,64)).room.players.find(p=>p.id===alice.identityId).accessory,musicianSet,'the market musician kit projects intact to another player');
  time+=16000;await request('rooms/pulse',{code,sequence:65,presence:presence()},alice.identityToken,410);
  const rejoin=await request('rooms/join',{code,presence:presence('Alica')},alice.identityToken);equal(rejoin.room.players.length,1,'expired members are absent and identity can rejoin');

  const frontierSpecies=[
    {id:'machor',name:'Machor',topic:2,opponent:'ember'},
    {id:'kvapka',name:'Kvapka',topic:0,opponent:'astra'},
    {id:'iskrovec',name:'Iskrovec',topic:1,opponent:'ember'},
    {id:'krysolit',name:'Krysolit',topic:3,opponent:'bolt'},
  ];
  const explorer=await identity('Prieskumník');
  const frontierSave=JSON.parse(save('Prieskumník'));
  frontierSave.Companions.Owned.push(...frontierSpecies.map(({id})=>({SpeciesId:id,XP:12})));
  frontierSave.Companions.EquippedId=frontierSpecies[0].id;
  frontierSave.Purchases=frontierSpecies.map(({id})=>'wild-catch:'+id);
  await request('profile/save',{profileRevision:1,saveJson:JSON.stringify(frontierSave)},explorer.identityToken);
  await request('profile/save',{profileRevision:1,saveJson:save('Starý profil')},explorer.identityToken,409);
  const transferred=await request('profile/load',{},explorer.identityToken);
  equal(JSON.parse(transferred.saveJson),frontierSave,'cloud transfer keeps existing pets, frontier pets and capture receipts together');

  const frontierRoom=(await request('rooms/create',{presence:presence('Prieskumník','machor')},explorer.identityToken)).room.code;
  await request('rooms/join',{code:frontierRoom,presence:presence('Pozorovateľ','astra')},stranger.identityToken);
  for(const [index,{id,name,topic,opponent}] of frontierSpecies.entries()){
    time+=200;
    await pulse(explorer,frontierRoom,index+1,{...presence('Prieskumník',id),petGear:1});
    const snapshot=await pulse(stranger,frontierRoom,index+1);
    const remote=snapshot.room.players.find(player=>player.id===explorer.identityId);
    equal([remote.pet,remote.petGear],[id,1],name+' is visible to another player');

    const matchup=createBattle('frontier-'+id,[id],[opponent],1);
    equal(matchup.Teams[0].Pets[0].Nickname,name,'server battle uses the new species name');
    submit(matchup,0,1,{Kind:0,TargetSlot:0,Correct:true,Topic:topic,ActionId:actionId(matchup,0)});
    submit(matchup,1,1,{Kind:1,TargetSlot:0,Correct:true,ActionId:actionId(matchup,1)});
    equal(matchup.Teams[1].Pets[0].HP,77,name+' receives the correct affinity and topic bonuses');
  }
  const frontierChallenge=(await request('battle/challenge',{code:frontierRoom,targetId:stranger.identityId},explorer.identityToken)).room.battle;
  const frontierBattle=(await request('battle/accept',{code:frontierRoom,battleId:frontierChallenge.id},stranger.identityToken)).room.battle;
  equal(frontierBattle.state.Teams[0].Pets[0].SpeciesId,'krysolit','a new Wilderness pet can enter a shared duel');

  // Integer combat vectors independent of API serialization.
  equal(effectiveness('ember','astra'),120,'type advantage');equal(effectiveness('astra','ember'),80,'type disadvantage');equal(effectiveness('zlomko','datax'),100,'same affinity neutral');
  let state=createBattle('vector',['bolt'],['ember'],1);
  submit(state,0,1,{Kind:0,TargetSlot:0,Correct:true,Topic:2,ActionId:actionId(state,0)});
  submit(state,1,1,{Kind:1,TargetSlot:0,Correct:true,ActionId:actionId(state,1)});
  equal(state.Teams[1].Pets[0].HP,77,'type floor31 then topic37 then shield14 =>23');
  equal(state.CorrectAnswers,[1,1],'correct answers recorded only on activated math moves');
  state=createBattle('heal',['ember'],['astra'],1);state.Teams[0].Pets[0].HP=40;
  submit(state,0,1,{Kind:3,TargetSlot:0,Correct:true,ActionId:actionId(state,0)});submit(state,1,1,{Kind:5,TargetSlot:0,Correct:false,ActionId:actionId(state,1)});
  equal(state.Teams[0].Pets[0].HP,62,'heal resolves before quickstrike');equal(state.Teams[0].Pets[0].HealCooldown,2,'heal has two full blocked rounds');
  check(availability(state,0,3).length>0,'cooldown prevents immediate repeat');
  console.log(`UNITY_ONLINE_PASS ${assertions} assertions · shared profiles, revision conflicts, secure room movement, 16-player cap, math/quick duels, artifact receipts, once-only rewards, disconnects.`);
}finally{db.close();}
