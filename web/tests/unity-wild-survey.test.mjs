import assert from 'node:assert/strict';
import test from 'node:test';
import {createTestD1} from './d1-adapter.mjs';
import {createUnityOnlineApi} from '../worker/unity-online.mjs';
import curriculum from '../worker/unity-curriculum.mjs';
import {wildSurveyStations} from '../worker/unity-wild-survey.mjs';
import {wildArrivalPose,isValidWildPose,updateWildPose} from '../worker/unity-wild.mjs';

test('Expanded Wilderness accepts its three bridges and two biomes with open water between them', () => {
  const pose = (x,z) => ({x,y:.15,z,yaw:0});
  const walkable = [[-120,-9],[-132,-18],[-114,24],[-126,35],[-105.33,-5.26],[-119.56,6],[-92.50,28.63]];
  for (const [x,z] of walkable) assert.ok(isValidWildPose(pose(x,z)), `walkable Wilderness point at ${x},${z}`);
  for (const [x,z] of [[-115.69,5.53],[-92.75,32.32],[-90,17],[-145,9]])
    assert.ok(!isValidWildPose(pose(x,z)), `open water at ${x},${z}`);
  const next = pose(-92.5,28.63);
  const previous = pose(-91.5,28.69);
  assert.equal(updateWildPose(previous,next,1000,.2).x,next.x,'walking through the new basin bridge updates a real pose');
  assert.strictEqual(updateWildPose(previous,pose(-126,35),1000,.2),previous,'the increased map keeps the same speed limit');
});

test('Wild survey shares server-verified calibration across two explorers and excludes solo completion', async () => {
  const db = createTestD1();
  let now = 1793620800000;
  const apis = [0,1].map(() => createUnityOnlineApi({questions:curriculum,now:() => now}));
  const peers = [];
  let code;
  function presence(peer) {
    return {name:peer.name,grade:peer.grade,x:0,y:0,z:12,yaw:0};
  }
  async function send(path,data,peer,expected = 200) {
    const headers = {'Content-Type':'application/json'};
    if (peer.token) headers.Authorization = 'Bearer '+peer.token;
    const result = await apis[peer.worker](new Request('https://test.local/api/unity/'+path,{
      method:'POST',headers,body:JSON.stringify({code,...data})
    }),{DB:db});
    const response = await result.json();
    assert.equal(result.status,expected,path+' '+JSON.stringify(response));
    return response;
  }
  async function player(name,grade,worker) {
    const peer = {name,grade,worker,token:'',seq:0,pose:wildArrivalPose()};
    const profile = await send('profile/create',{saveJson:JSON.stringify({Profile:{DisplayName:name}})},peer,201);
    peer.id = profile.identityId;
    peer.token = profile.identityToken;
    peers.push(peer);
    return peer;
  }
  async function pulse(peer,pose = peer.pose) {
    const result = await send('rooms/pulse',{sequence:++peer.seq,presence:presence(peer),wildPose:pose},peer);
    if (result.room.players.find(member=>member.id===peer.id)?.wild) peer.pose = result.room.players.find(member=>member.id===peer.id).wild;
    return result;
  }
  async function walk(peer, ...route) {
    for (const destination of route) {
      const start = peer.pose;
      const steps = Math.max(1,Math.ceil(Math.hypot(destination.x-start.x,destination.z-start.z)/3));
      for (let step = 1; step <= steps; step++) {
        now += 500;
        const x = start.x + (destination.x - start.x) * step / steps;
        const z = start.z + (destination.z - start.z) * step / steps;
        await pulse(peer,{x,y:.15,z,yaw:0});
        assert.equal(peer.pose.x,x,'authoritative Wild pose follows route');
        assert.equal(peer.pose.z,z,'authoritative Wild pose follows route');
        for (const other of peers) if (other !== peer) await pulse(other);
      }
    }
  }
  const station = (path,peer,index,more={},status=200) =>
    send('wild/survey/'+path,{surveyStation:index,...more},peer,status);
  function findAnswer(question) {
    const source = curriculum.find(item=>item.Prompt===question.prompt&&item.Grade===question.grade);
    assert(source);
    assert.equal('correctOption' in question,false);
    assert.equal('explanation' in question,false);
    return question.options.indexOf(source.Options[source.CorrectOption]);
  }
  try {
    const host = await player('Host',7,0), friend = await player('Priateľ',9,1);
    code = (await send('rooms/create',{presence:presence(host)},host)).room.code;
    await send('rooms/join',{presence:presence(friend)},friend);
    assert.equal((await station('start',host,0,{},409)).error,'wild_survey_too_far');
    for (const peer of peers) await send('wild/enter',{},peer);
    assert.equal((await station('start',host,2,{},409)).error,'wild_survey_too_far');

    await walk(host,wildSurveyStations[0]);
    const first = (await station('start',host,0)).wildQuestion;
    assert.equal(first.grade,7);
    assert.equal(first.subject,0);
    const incorrect = await station('answer',host,0,{questionId:first.id,optionIndex:(findAnswer(first)+1)%4});
    assert.equal(incorrect.wildAnswer.correct,false);
    assert.equal(incorrect.room.wildSurvey.mask,0);
    assert.equal((await station('answer',host,0,{questionId:first.id,optionIndex:findAnswer(first)},409)).error,'wild_survey_expired');

    const retry = (await station('start',host,0)).wildQuestion;
    assert.notEqual(retry.id,first.id);
    assert.equal((await station('start',host,0)).wildQuestion.id,retry.id,'opening the same pending question is idempotent');
    const solved = await station('answer',host,0,{questionId:retry.id,optionIndex:findAnswer(retry)});
    assert.equal(solved.room.wildSurvey.mask,1);
    now += 120;
    assert.equal((await pulse(friend)).room.wildSurvey.mask,1);
    assert.equal((await station('answer',host,0,{questionId:retry.id,optionIndex:findAnswer(retry)},409)).error,'wild_survey_already_tuned');

    assert(!isValidWildPose({x:-68,y:.15,z:15,yaw:0}),'there is void off the north bridge');
    await walk(host,{x:-72,z:0},{x:-72,z:30},wildSurveyStations[1]);
    const north = (await station('start',host,1)).wildQuestion;
    assert.equal(north.subject,3);
    const second = await station('answer',host,1,{questionId:north.id,optionIndex:findAnswer(north)});
    assert.equal(second.room.wildSurvey.mask,3);

    await walk(host,{x:-72,z:30},{x:-72,z:0},{x:-97.6,z:0},wildSurveyStations[2]);
    assert.equal((await station('start',host,2,{},409)).error,'wild_survey_partner');
    await walk(friend,{x:-72,z:0},{x:-97.6,z:0},wildSurveyStations[2]);
    const west = (await station('start',friend,2)).wildQuestion;
    assert.equal(west.grade,9);
    const finished = await station('answer',friend,2,{questionId:west.id,optionIndex:findAnswer(west)});
    assert.equal(finished.room.wildSurvey.mask,7);
    assert.equal(finished.room.wildSurvey.complete,true);
    assert.equal(finished.room.wildSurvey.contributors,2);
    now += 120;
    assert.equal((await pulse(host)).room.wildSurvey.complete,true);
    assert.equal((await send('wild/leave',{},host)).room.wildSurvey,null);
  } finally { db.close(); }
});
