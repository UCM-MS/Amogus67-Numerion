import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import test from 'node:test';
import {archiveHash, encode, toBase64} from '../public/classroom/pack.js';
import {AcademyEngine} from '../public/academy-engine.js';
import {createMultiplayerApi} from '../worker/multiplayer.mjs';
import {createUnityOnlineApi} from '../worker/unity-online.mjs';
import {createTestD1} from './d1-adapter.mjs';

const templates = JSON.parse(readFileSync(new URL('../public/classroom/predlohy.json', import.meta.url), 'utf8'));
const origin = 'https://school.example';
function setup(t, fixed = true) {
    const db = createTestD1();
    t.after(() => db.close());
    let time = 1720000000000;
    const api = createUnityOnlineApi({now:() => time});
    const pack = structuredClone(templates[0]);
    if (fixed) {
        pack.test.QuestionIds = pack.questions.slice(0, 6).map(q => q.Id);
        pack.test.Answers = Array(6).fill(-1);
    } else {
        pack.test.QuestionIds = [];
        pack.test.Answers = [];
    }
    async function request(action, body = {}, token, headers = {}) {
        const response = await api(new Request(origin + '/api/unity/classroom/' + action, {
            method:'POST', headers:{'Content-Type':'application/json', ...(token ? {Authorization:'Bearer ' + token} : {}), ...headers},
            body:JSON.stringify(body)
        }), {DB:db});
        assert.equal(response.headers.get('Cache-Control'), 'no-store, private');
        return {status:response.status, ...(await response.json())};
    }
    const bytes = encode(pack), archive = toBase64(bytes);
    return {pack, bytes, archive, request, db, now:() => time, advance:delta => { time += delta; }};
}

test('teacher launches one workbook, two pupils receive it and the report explains each error', async t => {
    const {pack, bytes, archive, request, db} = setup(t);
    const params = {archive,createKey:'1'.repeat(48)};
    const [created, retried] = await Promise.all([request('create',params),request('create',params)]);
    assert.equal(created.status, 200);
    assert.deepEqual(created, retried);
    const {code, teacherToken} = created;
    assert.match(teacherToken, /^[a-f0-9]{64}$/);
    assert.match(code, /^[A-Z2-9]{6}$/);
    assert.equal(created.fingerprint, await archiveHash(bytes));
    const altered = structuredClone(pack);
    altered.lessons[0].Title += '!';
    assert.equal((await request('create',{...params,archive:toBase64(encode(altered))})).errorCode, 'draft_changed');
    const enroll = {code,alias:'  Žofia  ',joinKey:'2'.repeat(48)};
    const [zoe, again, max] = await Promise.all([request('join',enroll),request('join',enroll),request('join',{code,alias:'Max'})]);
    assert.deepEqual(zoe, again);
    assert.equal(zoe.alias, 'Žofia');
    assert.equal(zoe.archive, archive);
    assert.equal(max.archive, archive);
    assert.deepEqual(zoe.questionIds, pack.test.QuestionIds);
    assert.equal((await request('join',{code,alias:'žofia'})).errorCode,'alias_taken');
    assert.equal((await request('join',{...enroll,alias:'Nový'})).errorCode,'alias_changed');
    assert.equal((await request('dashboard',{code})).status,401);
    assert.equal((await request('dashboard',{code},zoe.pupilToken)).status,403);
    assert.equal((await request('resume',{code},teacherToken)).status,403);
    const key = zoe.questionIds.map(id => pack.questions.find(q => q.Id === id).CorrectOption);
    const answer = async (pupil, answers, extra = {}) => request('progress',{code,questionIds:pupil.questionIds,answers,...extra},pupil.pupilToken);
    const oneWrong = [...key]; oneWrong[0] = (key[0]+1)%4;
    assert.equal((await answer(zoe,oneWrong.slice(0,2))).correct,null);
    assert.equal((await answer(zoe,key.slice(0,1))).errorCode,'answer_conflict');
    assert.equal((await answer(zoe,oneWrong.slice(0,1))).answered,2);
    assert.equal((await answer(zoe,oneWrong,{questionIds:[...zoe.questionIds].reverse()})).errorCode,'test_mismatch');
    const [short,long] = await Promise.all([answer(zoe,oneWrong.slice(0,4)),answer(zoe,oneWrong,{correct:6})]);
    assert.equal(short.ok && long.ok,true);
    assert.equal(long.correct,5);
    assert.equal((await answer(zoe,oneWrong)).correct,5);
    await answer(max,key.slice(0,3));
    const resumed = await request('resume',{code},zoe.pupilToken);
    assert.deepEqual(resumed.answers,oneWrong);
    assert.equal(resumed.finished,true);
    for (const secret of ['pupils','teacherToken','pupilToken','mistakes','bank']) assert.equal(secret in resumed,false);
    const report = await request('dashboard',{code},teacherToken);
    assert.equal(report.pupils.length,2);
    const a = report.pupils.find(p => p.alias === 'Žofia');
    assert.equal(a.correct,5);
    assert.equal(a.finished,true);
    assert.equal(a.mistakes.length,1);
    assert.equal(a.mistakes[0].selected,pack.questions[0].Options[oneWrong[0]]);
    assert.equal(a.mistakes[0].expected,pack.questions[0].Options[key[0]]);
    assert.equal(report.pupils.find(p => p.alias === 'Max').correct,null);
    assert.deepEqual(report.difficulties,[{questionId:zoe.questionIds[0],prompt:pack.questions[0].Prompt,attempts:2,misses:1}]);
    const stored = JSON.stringify(db.database.prepare('SELECT code,state_json FROM mp_rooms').all());
    for (const token of [teacherToken,zoe.pupilToken,max.pupilToken,params.createKey,enroll.joinKey]) assert.equal(stored.includes(token),false);
    assert.equal((await request('close',{code},max.pupilToken)).status,403);
    assert.equal((await request('close',{code},teacherToken)).closed,true);
    assert.equal((await request('close',{code},teacherToken)).closed,true);
    assert.equal((await answer(max,key)).errorCode,'room_closed');
    assert.equal((await request('join',{code,alias:'Iný'})).errorCode,'room_closed');
    assert.equal((await request('dashboard',{code},teacherToken)).pupils.length,2);
});

test('server allocates six unique questions, isolates rooms and keeps grades until expiry',async t => {
    const {archive, request, db, advance, now, pack} = setup(t,false);
    const a = await request('create',{archive}), b = await request('create',{archive});
    assert.notEqual(a.code,b.code);
    const pupil = await request('join',{code:a.code,alias:'Tom'});
    assert.equal(new Set(pupil.questionIds).size,6);
    assert.equal(pupil.questionIds.every(id => pack.questions.some(q => q.Id === id)),true);
    assert.deepEqual((await request('resume',{code:a.code},pupil.pupilToken)).questionIds,pupil.questionIds);
    assert.equal((await request('resume',{code:b.code},pupil.pupilToken)).status,403);
    assert.equal((await request('dashboard',{code:b.code},a.teacherToken)).status,403);
    // The old game's idle-room cleanup and its age limits do not apply to school lessons.
    advance(3*3600*1000);
    const classic = createMultiplayerApi({questions:new AcademyEngine(null).getDefinitions().questions,now});
    await classic(new Request(origin+'/api/multiplayer/session',{method:'GET'}),{DB:db});
    assert.equal((await request('resume',{code:a.code},pupil.pupilToken)).ok,true);
    advance(3600*1000);
    assert.equal((await request('dashboard',{code:a.code},a.teacherToken)).closed,true);
    assert.equal((await request('progress',{code:a.code,questionIds:pupil.questionIds,answers:[1]},pupil.pupilToken)).status,410);
    advance(20*3600*1000);
    assert.ok([404,410].includes((await request('dashboard',{code:a.code},a.teacherToken)).status));
    assert.equal(db.database.prepare("SELECT count(*) n FROM mp_rooms WHERE code GLOB 'classroom:*'").get().n,0);
});

test('invalid material, disallowed requests and excess pupils cannot change a room', async t => {
    const {archive, request} = setup(t);
    assert.equal((await request('create',{archive:'AAAA'})).errorCode,'invalid_archive');
    assert.equal((await request('create',{archive},null,{Origin:'https://other.example'})).status,403);
    assert.equal((await request('join',{alias:'Petra',code:'_'})).status,400);
    const teacher = await request('create',{archive}), {code}=teacher;
    const denied = await request('join',{code,alias:'<img src=x>'});
    assert.equal(denied.errorCode,'invalid_alias');
    const batch=await Promise.all(Array.from({length:42},(_,i)=>request('join',{code,alias:'Žiak '+i})));
    assert.equal(batch.filter(x=>x.ok).length,40);
    assert.equal(batch.filter(x=>x.errorCode==='class_full').length,2);
    assert.equal((await request('dashboard',{code},teacher.teacherToken)).pupils.length,40);
    const pupil=batch.find(x=>x.ok);
    for(const answers of [[],[8],[0,1,2,3,0,0,0]]) {
        assert.equal((await request('progress',{code,questionIds:pupil.questionIds,answers},pupil.pupilToken)).errorCode,'invalid_answers');
    }
});
