import { readFile, rename, writeFile } from 'node:fs/promises';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const args = process.argv.slice(2);
const paths = args.filter(arg => !arg.startsWith('-'));
if (paths.length > 1 || args.some(arg => arg.startsWith('-') && arg !== '--check'))
    throw new Error('Použitie: node scripts/sync-unity-curriculum.mjs [--check] [cesta k curriculum.json]');
const curriculumPath = paths[0] ?? fileURLToPath(new URL('../../unity/Assets/Lumen/Resources/Content/curriculum.json', import.meta.url));
const lessonsPath = resolve(dirname(curriculumPath), 'lessons.json');
const output = new URL('../worker/unity-curriculum.mjs', import.meta.url);
const readJson = async path => {
    try { return JSON.parse((await readFile(path, 'utf8')).replace(/^\uFEFF/, '')); }
    catch (error) { throw new Error(`${path}: ${error.message}`); }
};
const [curriculum, textbook] = await Promise.all([readJson(curriculumPath), readJson(lessonsPath)]);

function requireContent(condition, context, message) {
    if (!condition) throw new Error(`${context} – ${message}`);
}
const text = value => typeof value === 'string' && value.trim().length > 0;
const stableId = value => typeof value === 'string' && /^[A-Za-z0-9._-]{1,100}$/.test(value);
const within = (value, min, max) => Number.isInteger(value) && value >= min && value <= max;
const topicKey = item => `${item.Grade}:${item.Subject}`;
const sourceUrl = value => {
    if (typeof value !== 'string' || !/^https?:\/\//i.test(value)) return false;
    try { return Boolean(new URL(value).hostname); }
    catch { return false; }
};

requireContent(curriculum?.SchemaVersion === 2 && Array.isArray(curriculum.Sections) && Array.isArray(curriculum.Questions),
    'curriculum.json', 'Očakáva sa SchemaVersion 2, Sections a Questions.');
requireContent(textbook?.SchemaVersion === 1 && Array.isArray(textbook.Lessons),
    'lessons.json', 'Očakáva sa SchemaVersion 1 a Lessons.');
requireContent(!Object.hasOwn(curriculum, 'QuestionCount') || curriculum.QuestionCount === curriculum.Questions.length,
    'curriculum.json', 'QuestionCount nezodpovedá počtu otázok.');
requireContent(!Object.hasOwn(textbook, 'LessonCount') || textbook.LessonCount === textbook.Lessons.length,
    'lessons.json', 'LessonCount nezodpovedá počtu lekcií.');

const sectionIds = new Map();
const allIds = new Set();
for (const section of curriculum.Sections) {
    const label = section?.Id || 'Sekcia bez ID';
    requireContent(section && within(section.Subject, 0, 5) && stableId(section.Id) && text(section.Name)
        && text(section.Description) && Number.isInteger(section.UnlockLevel) && section.UnlockLevel >= 1,
        label, 'Sekcia potrebuje ID, názov, popis, Subject 0–5 a UnlockLevel aspoň 1.');
    requireContent(!sectionIds.has(section.Subject) && !allIds.has(section.Id),
        label, 'Každá téma a ID sekcie sa môžu použiť iba raz.');
    sectionIds.set(section.Subject, section.Id);
    allIds.add(section.Id);
}
requireContent(sectionIds.size === 6, 'curriculum.json', 'Treba presne šesť rôznych sekcií.');

const questionIds = new Set();
const questionCounts = new Map();
for (const question of curriculum.Questions) {
    const label = question?.Id || 'Otázka bez ID';
    requireContent(question && stableId(question.Id) && !allIds.has(question.Id), label, 'Otázka potrebuje jedinečné stabilné ID.');
    requireContent(within(question.Grade, 7, 9) && within(question.Subject, 0, 5) && question.SectionId === sectionIds.get(question.Subject),
        label, 'Ročník 7–9, téma 0–5 a zodpovedajúce SectionId sú povinné.');
    requireContent(within(question.AgeBand, 0, 3) && within(question.Difficulty, 1, 4) && within(question.CorrectOption, 0, 3)
        && text(question.Prompt) && text(question.Explanation) && sourceUrl(question.SourceUrl),
        label, 'Skontroluj zadanie, vysvetlenie, náročnosť, zdroj a index správnej odpovede.');
    requireContent(Array.isArray(question.Options) && question.Options.length === 4 && question.Options.every(text)
        && new Set(question.Options.map(option => option.trim())).size === 4, label, 'Treba štyri rôzne vyplnené možnosti.');
    questionIds.add(question.Id);
    allIds.add(question.Id);
    const key = topicKey(question);
    questionCounts.set(key, (questionCounts.get(key) ?? 0) + 1);
}

const lessonIds = new Set();
const lessonTopics = new Set();
for (const lesson of textbook.Lessons) {
    const label = lesson?.Id || 'Lekcia bez ID';
    requireContent(lesson && stableId(lesson.Id) && !allIds.has(lesson.Id)
        && within(lesson.Grade, 7, 9) && within(lesson.Subject, 0, 5), label, 'Lekcia potrebuje jedinečné ID, ročník 7–9 a tému 0–5.');
    requireContent([lesson.Title, lesson.Explanation, lesson.WorkedExample, lesson.Takeaway].every(text),
        label, 'Vyplň názov, vysvetlenie, vzorový príklad a zhrnutie.');
    requireContent(sourceUrl(lesson.SourceUrl), label, 'SourceUrl musí byť úplná HTTP alebo HTTPS adresa.');
    lessonIds.add(lesson.Id);
    allIds.add(lesson.Id);
    lessonTopics.add(topicKey(lesson));
}
for (const grade of [7, 8, 9]) {
    for (let subject = 0; subject < 6; subject++) {
        const key = `${grade}:${subject}`;
        const label = `${grade}. ročník, téma ${subject}`;
        requireContent((questionCounts.get(key) ?? 0) >= 6, label, 'Tematický test potrebuje aspoň šesť otázok.');
        requireContent(lessonTopics.has(key), label, 'Chýba učebnica.');
    }
}

const generated = '// Generated from the shared Unity curriculum; never edit answers independently.\nexport default '
    + JSON.stringify(curriculum.Questions, null, 2) + ';\n';
let current = '';
try { current = (await readFile(output, 'utf8')).replace(/\r\n/g, '\n'); }
catch (error) { if (error.code !== 'ENOENT') throw error; }
if (current !== generated) {
    if (args.includes('--check'))
        throw new Error('Serverová banka sa líši od curriculum.json. Spusti kontrolu bez --check, aby sa vygenerovala.');
    const temporary = new URL(`../worker/.unity-curriculum-${process.pid}.tmp`, import.meta.url);
    await writeFile(temporary, generated, { flag: 'wx' });
    await rename(temporary, output);
}
console.log(`Učivo overené · ${questionIds.size} otázok, ${lessonIds.size} lekcií, 18 kombinácií ročníka a témy. Serverová banka je zhodná.`);
