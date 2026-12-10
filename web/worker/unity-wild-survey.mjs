// Keep the stations and the interaction radius in sync with AcademyWorld.WildWorld.cs.
export const wildSurveyStations = Object.freeze([
  Object.freeze({x:-71,y:.05,z:-4,subject:0}),
  Object.freeze({x:-75.7,y:.05,z:29.3,subject:3}),
  Object.freeze({x:-97.6,y:.05,z:-1.7,subject:4}),
]);
export const wildSurveyKey = code => 'wild-survey:'+code;
const RADIUS = 3.15;
const QUESTION_MS = 90000;
const MAX_PENDING = 16;
const status = 'wild_survey';
const changed = result => Number(result?.meta?.changes ?? 0);
const random = limit => crypto.getRandomValues(new Uint32Array(1))[0] % limit;
const complete = state => state.stations.every(Boolean);
const contributors = state => new Set(state.stations.filter(Boolean));

export function publicWildSurvey(row) {
  if (!row) return null;
  const state = JSON.parse(row.state_json);
  const mask = state.stations.reduce((bits,player,index) => player ? bits | 1<<index : bits,0);
  return {mask,contributors:contributors(state).size,complete:complete(state),revision:row.revision};
}

export function createWildSurveyHandler({questions,fail,presenceMs}) {
  const row = (db,code) => db.prepare('SELECT state_json,revision FROM unity_battles WHERE id=? AND room_code=? AND status=?')
    .bind(wildSurveyKey(code),code,status).first();
  // Recheck the server-owned pose in the same write so a concurrent relocation cannot validate stale proximity.
  const nearby = `EXISTS (SELECT 1 FROM unity_room_members WHERE room_code=? AND player_id=? AND last_seen>=?
    AND json_type(presence_json,'$.wild')='object'
    AND ((json_extract(presence_json,'$.wild.x')-?)*(json_extract(presence_json,'$.wild.x')-?)
      +(json_extract(presence_json,'$.wild.y')-?)*(json_extract(presence_json,'$.wild.y')-?)
      +(json_extract(presence_json,'$.wild.z')-?)*(json_extract(presence_json,'$.wild.z')-?))<=?)`;

  function requireNear(presence,station) {
    const pose = presence.wild;
    if (!pose || ![pose.x,pose.y,pose.z].every(Number.isFinite)
      || Math.hypot(pose.x-station.x,pose.y-station.y,pose.z-station.z) > RADIUS)
      fail(409,'wild_survey_too_far','Priblíž sa k signálu v Divočine.');
  }

  function requirePartner(state,playerId) {
    const team = contributors(state);
    if (state.stations.filter(Boolean).length === wildSurveyStations.length-1 && team.size === 1 && team.has(playerId))
      fail(409,'wild_survey_partner','Posledný signál musí naladiť niekto zo spoluhráčov.');
  }

  function issueQuestion(grade,subject,index,now) {
    const pool = questions.filter(question => question.Grade === grade && question.Subject === subject);
    if (!pool.length) fail(503,'questions_unavailable','Pre tento signál sa pripravujú otázky.');
    const choice = pool[random(pool.length)];
    const order = [0,1,2,3];
    for (let i = order.length-1; i > 0; i--) {
      const j = random(i+1);
      [order[i],order[j]] = [order[j],order[i]];
    }
    return {index,token:crypto.randomUUID(),questionId:choice.Id,order,expiresAt:now+QUESTION_MS};
  }

  function publicQuestion(pending,question) {
    return {
      id:pending.token,prompt:question.Prompt,options:pending.order.map(option=>question.Options[option]),
      grade:question.Grade,subject:question.Subject,
    };
  }

  async function write(db,code,playerId,station,now,state,previous) {
    const guard = [code,playerId,now-presenceMs,station.x,station.x,station.y,station.y,station.z,station.z,RADIUS*RADIUS];
    const encoded = JSON.stringify(state);
    const result = previous
      ? await db.prepare(`UPDATE unity_battles SET state_json=?,revision=revision+1,updated_at=?
          WHERE id=? AND room_code=? AND status=? AND revision=? AND ${nearby}`)
          .bind(encoded,now,wildSurveyKey(code),code,status,previous.revision,...guard).run()
      : await db.prepare(`INSERT INTO unity_battles (id,room_code,left_id,right_id,status,state_json,created_at,updated_at)
          SELECT ?,?,?,?,?,?,?,? WHERE ${nearby} ON CONFLICT(id) DO NOTHING`)
          .bind(wildSurveyKey(code),code,playerId,playerId,status,encoded,now,now,...guard).run();
    return changed(result);
  }

  return async function command(path,db,code,playerId,membership,now,data) {
    const index = data.surveyStation;
    if (!Number.isInteger(index) || index < 0 || index >= wildSurveyStations.length)
      fail(400,'wild_survey_station','Vyber jeden zo signálov výpravy.');
    const station = wildSurveyStations[index];
    const presence = JSON.parse(membership.presence_json);
    requireNear(presence,station);
    const isAnswer = path === 'wild/survey/answer';
    if (isAnswer && (typeof data.questionId !== 'string' || !Number.isInteger(data.optionIndex)
      || data.optionIndex < 0 || data.optionIndex > 3))
      fail(400,'wild_survey_answer','Vyber jednu zo štyroch odpovedí.');

    for (let attempt = 0; attempt < 6; attempt++) {
      const previous = await row(db,code);
      const state = previous ? JSON.parse(previous.state_json) : {stations:[null,null,null],pending:{}};
      if (state.stations[index]) fail(409,'wild_survey_already_tuned','Tento signál už tím naladil.');
      requirePartner(state,playerId);
      for (const [id,pending] of Object.entries(state.pending))
        if (pending.expiresAt <= now) delete state.pending[id];

      let pending = state.pending[playerId], question, answer;
      if (isAnswer) {
        if (!pending || pending.index !== index || pending.token !== data.questionId)
          fail(409,'wild_survey_expired','Otázka už neplatí. Otvor signál znova.');
        question = questions.find(item => item.Id === pending.questionId);
        if (!question) fail(409,'wild_survey_expired','Otázka už neplatí. Otvor signál znova.');
        const correct = pending.order[data.optionIndex] === question.CorrectOption;
        delete state.pending[playerId];
        if (correct) {
          state.stations[index] = playerId;
          for (const [id,item] of Object.entries(state.pending))
            if (item.index === index) delete state.pending[id];
        }
        answer = {correct,explanation:question.Explanation};
      } else {
        if (pending?.index === index) {
          question = questions.find(item => item.Id === pending.questionId);
          if (question) return {wildQuestion:publicQuestion(pending,question)};
        }
        if (!pending && Object.keys(state.pending).length >= MAX_PENDING)
          fail(409,'wild_survey_wait','V miestnosti sa práve riešia otázky. Skús o chvíľu.');
        pending = issueQuestion(presence.grade,station.subject,index,now);
        state.pending[playerId] = pending;
        question = questions.find(item => item.Id === pending.questionId);
      }
      if (await write(db,code,playerId,station,now,state,previous))
        return isAnswer ? {wildAnswer:answer} : {wildQuestion:publicQuestion(pending,question)};
    }
    fail(409,'wild_survey_busy','Tím práve mení signál. Skús akciu znova pri majáku.');
  };
}
