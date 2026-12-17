import {archiveHash, decode, maxBytes} from '../public/classroom/pack.js';

export const classroomCreateLimit = 4 * Math.ceil(maxBytes / 3) + 1024;
const PLAY_MS = 4 * 60 * 60 * 1000;
const KEEP_MS = 24 * 60 * 60 * 1000;
const MAX_PUPILS = 40;
const alphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
const encoder = new TextEncoder();
const hex = bytes => Array.from(bytes, b => b.toString(16).padStart(2, '0')).join('');
const digest = async text => new Uint8Array(await crypto.subtle.digest('SHA-256', encoder.encode(text)));
const hashed = async text => hex(await digest(text));
const same = (a, b) => a.length === b.length && a.every((v, i) => v === b[i]);
const changed = response => Number(response.meta?.changes || 0) !== 0;
const classKey = code => 'classroom:' + code;
const bookKey = code => classKey(code) + ':book';
const pupilPrefix = code => classKey(code) + ':p:';
const pupilKey = (code, hash) => pupilPrefix(code) + hash;
const getRow = (db, key) => db.prepare('SELECT state_json, revision FROM mp_rooms WHERE code=?').bind(key).first();
const excerpt = (s, limit) => s.length <= limit ? s : s.slice(0, limit - 1) + '…';

// Classroom records occupy a namespaced part of the existing versioned room store.
// The immutable workbook is its own row so a submitted answer never rewrites the ZIP.
export function createClassroomHandler({fail}) {
    let lastCleanup = -Infinity;
    const recentQuestions = new Map();

    function need(condition, status, code, message) {
        if (!condition) fail(status, code, message);
    }

    async function getToken(request) {
        const token = request.headers.get('Authorization')?.match(/^Bearer ([a-f0-9]{64})$/)?.[1];
        need(token, 401, 'token_required', 'Otvor túto hodinu v prehliadači, v ktorom si sa pripojil.');
        return hashed(token);
    }

    function retryKey(value) {
        if (value === undefined) return hex(crypto.getRandomValues(new Uint8Array(24)));
        need(typeof value === 'string' && /^[a-f0-9]{32,64}$/.test(value),
            400, 'invalid_key', 'Nepodarilo sa overiť toto pripojenie. Skús to znova.');
        return value;
    }

    function unpack(archive) {
        need(typeof archive === 'string' && archive.length > 0 && archive.length <= classroomCreateLimit - 1024,
            400, 'invalid_archive', 'Nahraj platné učivo do 1 MiB.');
        try {
            const raw = atob(archive), bytes = new Uint8Array(raw.length);
            for (let i = 0; i < bytes.length; i++) bytes[i] = raw.charCodeAt(i);
            return {pack:decode(bytes), bytes};
        } catch {
            fail(400, 'invalid_archive', 'Učivo je neúplné alebo poškodené. Skontroluj kapitoly a test v editore.');
        }
    }

    function details(room, now) {
        return {code:room.code, title:room.title, grade:room.grade, subject:room.subject, fingerprint:room.fingerprint,
            closesAt:room.closesAt, expiresAt:room.expiresAt, closed:!!room.closedAt || now >= room.closesAt};
    }

    async function roomFor(db, rawCode, now) {
        const code = typeof rawCode === 'string' ? rawCode.trim().toUpperCase() : '';
        need(/^[A-HJ-NP-Z2-9]{6}$/.test(code), 400, 'invalid_code', 'Zadaj šesťznakový kód hodiny.');
        const row = await getRow(db, classKey(code));
        need(row, 404, 'room_unknown', 'Takúto hodinu sme nenašli. Skontroluj kód.');
        const room = JSON.parse(row.state_json);
        need(now < room.expiresAt, 410, 'room_expired', 'Platnosť hodiny aj výsledkov vypršala.');
        return room;
    }

    function requireOpen(room, now) {
        need(!details(room, now).closed, 410, 'room_closed', 'Hodina je ukončená.');
    }

    async function removeExpired(db, now) {
        if (now - lastCleanup < 60000) return;
        lastCleanup = now;
        await db.prepare("DELETE FROM mp_rooms WHERE code IN (SELECT code FROM mp_rooms WHERE code GLOB 'classroom:*' AND created_at<=? ORDER BY created_at LIMIT 120)")
            .bind(now - KEEP_MS).run();
    }

    async function create(db, data, now) {
        const key = retryKey(data.createKey), teacherToken = await hashed('teacher:' + key);
        const teacherHash = await hashed(teacherToken);
        const {pack, bytes} = unpack(data.archive), fingerprint = await archiveHash(bytes);
        const {Grade:grade, Subject:subject, QuestionIds:fixedIds} = pack.test;
        const bank = pack.questions.map(q => [q.Id, q.CorrectOption]);
        for (let n = 0; n < 8; n++) {
            const codeBytes = await digest('join-code:' + key + ':' + n);
            const code = Array.from(codeBytes.slice(0, 6), b => alphabet[b % 32]).join('');
            const record = {code, teacherHash, fingerprint, grade, subject, bank, fixedIds,
                title:excerpt(pack.section.Name, 200), createdAt:now, closesAt:now + PLAY_MS, expiresAt:now + KEEP_MS, closedAt:null};
            const rows = await db.batch([
                db.prepare("INSERT OR IGNORE INTO mp_rooms(code,state_json,revision,created_at,updated_at) SELECT ?,?,0,?,? WHERE " +
                    "(SELECT count(*) FROM mp_rooms WHERE code GLOB 'classroom:??????' AND created_at>?)<256 " +
                    "AND NOT EXISTS (SELECT 1 FROM mp_rooms WHERE code GLOB ?)")
                    .bind(classKey(code), JSON.stringify(record), now, now, now - KEEP_MS, classKey(code) + ':*'),
                db.prepare("INSERT OR IGNORE INTO mp_rooms(code,state_json,revision,created_at,updated_at) SELECT ?,?,0,?,? WHERE EXISTS (SELECT 1 FROM mp_rooms WHERE code=? AND json_extract(state_json,'$.teacherHash')=? AND json_extract(state_json,'$.fingerprint')=?)")
                    .bind(bookKey(code), JSON.stringify(data.archive), now, now, classKey(code), teacherHash, fingerprint)
            ]);
            if (changed(rows[0])) return {...details(record, now), teacherToken};
            const existing = await getRow(db, classKey(code));
            if (!existing) {
                const leftovers = await db.prepare('SELECT 1 FROM mp_rooms WHERE code GLOB ? LIMIT 1').bind(classKey(code) + ':*').first();
                if (leftovers) continue;
                fail(429, 'capacity', 'Práve prebieha veľa hodín. Skús to neskôr.');
            }
            const prior = JSON.parse(existing.state_json);
            if (prior.teacherHash !== teacherHash) continue;
            need(prior.fingerprint === fingerprint, 409, 'draft_changed', 'S týmto spustením je už spojená iná verzia učiva.');
            need(now < prior.expiresAt, 410, 'room_expired', 'Platnosť hodiny vypršala. Spusti novú hodinu.');
            return {...details(prior, now), teacherToken};
        }
        fail(503, 'code_unavailable', 'Kód sa nepodarilo vytvoriť. Skús to ešte raz.');
    }

    const openRoomSql = "EXISTS (SELECT 1 FROM mp_rooms WHERE code=? AND json_extract(state_json,'$.closedAt') IS NULL AND json_extract(state_json,'$.closesAt')>?)";

    function chooseTest(room) {
        if (room.fixedIds.length) return room.fixedIds.slice();
        const ids = room.bank.map(([id]) => id), random = crypto.getRandomValues(new Uint32Array(6));
        for (let i = 0; i < 6; i++) {
            const j = i + random[i] % (ids.length - i);
            [ids[i], ids[j]] = [ids[j], ids[i]];
        }
        return ids.slice(0, 6);
    }

    async function pupilView(db, room, pupil, now) {
        const material = await getRow(db, bookKey(room.code));
        need(material, 410, 'room_expired', 'Učivo tejto hodiny už nie je dostupné.');
        return {...details(room, now), archive:JSON.parse(material.state_json), alias:pupil.alias,
            questionIds:pupil.questionIds, answers:pupil.answers, finished:pupil.answers.length === 6};
    }

    async function join(db, room, data, now) {
        requireOpen(room, now);
        const alias = typeof data.alias === 'string' ? data.alias.normalize('NFKC').trim().replace(/\s+/gu, ' ') : '';
        need(alias && [...alias].length <= 24 && /^[\p{L}\p{N}\p{M} ._'-]+$/u.test(alias),
            400, 'invalid_alias', 'Zadaj prezývku s najviac 24 znakmi.');
        const aliasKey = alias.toLowerCase();
        const pupilToken = await hashed('pupil:' + room.code + ':' + retryKey(data.joinKey));
        const id = pupilKey(room.code, await hashed(pupilToken));
        const pupil = {alias, aliasKey, joinedAt:now, finishedAt:null, questionIds:chooseTest(room), answers:[]};
        const prefix = pupilPrefix(room.code) + '*';
        await db.prepare("INSERT OR IGNORE INTO mp_rooms(code,state_json,revision,created_at,updated_at) SELECT ?,?,0,?,? WHERE " + openRoomSql +
            " AND (SELECT count(*) FROM mp_rooms WHERE code GLOB ?)<?" +
            " AND NOT EXISTS (SELECT 1 FROM mp_rooms WHERE code GLOB ? AND json_extract(state_json,'$.aliasKey')=?)")
            .bind(id, JSON.stringify(pupil), room.createdAt, now, classKey(room.code), now, prefix, MAX_PUPILS, prefix, aliasKey).run();
        const row = await getRow(db, id);
        if (!row) {
            requireOpen(await roomFor(db, room.code, now), now);
            const duplicate = await db.prepare("SELECT 1 FROM mp_rooms WHERE code GLOB ? AND json_extract(state_json,'$.aliasKey')=? LIMIT 1")
                .bind(prefix, aliasKey).first();
            need(!duplicate, 409, 'alias_taken', 'Táto prezývka sa už používa. Vyber si inú.');
            fail(409, 'class_full', 'Hodina už má 40 žiakov.');
        }
        const enrolled = JSON.parse(row.state_json);
        need(enrolled.aliasKey === aliasKey, 409, 'alias_changed', 'Toto pripojenie už používa inú prezývku.');
        return {...await pupilView(db, room, enrolled, now), pupilToken};
    }

    async function enrolledRow(db, id) {
        const row = await getRow(db, id);
        need(row, 403, 'pupil_token_invalid', 'Toto pripojenie nepatrí žiakovi tejto hodiny.');
        return row;
    }

    function score(room, pupil) {
        const keys = new Map(room.bank);
        return pupil.answers.reduce((sum, value, i) => sum + Number(keys.get(pupil.questionIds[i]) === value), 0);
    }

    async function progress(db, room, id, data, now) {
        const {answers, questionIds} = data;
        need(Array.isArray(questionIds) && questionIds.length === 6 && Array.isArray(answers) && answers.length >= 1 &&
            answers.length <= 6 && answers.every(i => Number.isInteger(i) && i >= 0 && i <= 3), 400, 'invalid_answers', 'Neplatná odpoveď testu.');
        for (let attempt = 0; attempt < 6; attempt++) {
            const row = await enrolledRow(db, id), pupil = JSON.parse(row.state_json);
            need(same(questionIds, pupil.questionIds), 409, 'test_mismatch', 'Zostava otázok nesúhlasí so zadaným testom.');
            need(answers.slice(0, pupil.answers.length).every((v, i) => v === pupil.answers[i]),
                409, 'answer_conflict', 'Už prijatá odpoveď sa nedá zmeniť.');
            if (answers.length > pupil.answers.length) {
                requireOpen(room, now);
                pupil.answers = answers;
                if (answers.length === 6) pupil.finishedAt = now;
                const result = await db.prepare("UPDATE mp_rooms SET state_json=?,revision=revision+1,updated_at=? WHERE code=? AND revision=? AND " + openRoomSql)
                    .bind(JSON.stringify(pupil), now, id, row.revision, classKey(room.code), now).run();
                if (!changed(result)) {
                    requireOpen(await roomFor(db, room.code, now), now);
                    continue;
                }
            }
            return {answered:pupil.answers.length, total:6, finished:pupil.answers.length === 6,
                correct:pupil.answers.length === 6 ? score(room, pupil) : null};
        }
        fail(503, 'class_busy', 'Hodina sa aktualizuje. Odpovede odošli znova.');
    }

    async function dashboard(db, room, now) {
        const rows = await db.prepare('SELECT state_json FROM mp_rooms WHERE code GLOB ? ORDER BY json_extract(state_json,\'$.joinedAt\'),code')
            .bind(pupilPrefix(room.code) + '*').all();
        const records = rows.results.map(r => JSON.parse(r.state_json));
        const keys = new Map(room.bank), counts = new Map();
        let prompts;
        if (records.some(p => p.answers.length)) {
            prompts = recentQuestions.get(room.fingerprint);
            if (!prompts) {
                const book = await getRow(db, bookKey(room.code));
                need(book, 410, 'room_expired', 'Učivo tejto hodiny už nie je dostupné.');
                const {pack} = unpack(JSON.parse(book.state_json));
                prompts = new Map(pack.questions.map(q => [q.Id, {prompt:excerpt(q.Prompt,450),
                    options:q.Options.map(opt => excerpt(opt,200)), explanation:excerpt(q.Explanation,500)}]));
                if (recentQuestions.size >= 4) recentQuestions.delete(recentQuestions.keys().next().value);
                recentQuestions.set(room.fingerprint, prompts);
            }
        }
        const pupils = records.map(p => {
            const mistakes = [];
            p.answers.forEach((value, i) => {
                const id = p.questionIds[i], q = prompts.get(id);
                if (!q) return;
                const prompt = q.prompt;
                const item = counts.get(id) ?? {questionId:id, prompt, attempts:0, misses:0};
                item.attempts++;
                if (value !== keys.get(id)) {
                    item.misses++;
                    mistakes.push({questionId:id, prompt, selected:q.options[value], expected:q.options[keys.get(id)], explanation:q.explanation});
                }
                counts.set(id, item);
            });
            return {alias:p.alias, joinedAt:p.joinedAt, answered:p.answers.length, total:6, finished:p.answers.length === 6,
                correct:p.answers.length === 6 ? score(room, p) : null, finishedAt:p.finishedAt, mistakes};
        });
        return {...details(room, now), pupils, difficulties:[...counts.values()].filter(q => q.misses).sort((a,b) => b.misses - a.misses || a.questionId.localeCompare(b.questionId))};
    }

    return async function classroom(action, request, data, db, now) {
        await removeExpired(db, now);
        if (action === 'create') return create(db, data, now);
        need(['join','resume','progress','dashboard','close'].includes(action), 404, 'route_unknown', 'Neznáma požiadavka hodiny.');
        const room = await roomFor(db, data.code, now);
        if (action === 'join') return join(db, room, data, now);
        const hash = await getToken(request);
        if (action === 'progress') return progress(db, room, pupilKey(room.code, hash), data, now);
        if (action === 'resume') {
            const student = await enrolledRow(db, pupilKey(room.code, hash));
            return pupilView(db, room, JSON.parse(student.state_json), now);
        }
        need(hash === room.teacherHash, 403, 'teacher_token_invalid', 'Prehľad je dostupný učiteľovi, ktorý hodinu spustil.');
        if (action === 'close' && !room.closedAt) {
            await db.prepare("UPDATE mp_rooms SET state_json=json_set(state_json,'$.closedAt',?),revision=revision+1,updated_at=? WHERE code=? AND json_extract(state_json,'$.closedAt') IS NULL")
                .bind(now, now, classKey(room.code)).run();
            room.closedAt = now;
        }
        return dashboard(db, room, now);
    };
}
