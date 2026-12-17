import { readFile, writeFile } from "node:fs/promises";
const inputs = new URL("../../unity/Assets/Lumen/Resources/Content/", import.meta.url);
const read = async name => JSON.parse((await readFile(new URL(name + ".json", inputs), "utf8")).replace(/^\uFEFF/, ""));
const [math, school, mathBook, schoolBook] = await Promise.all(["curriculum", "school-curriculum", "lessons", "school-lessons"].map(read));
const sections = [...math.Sections, ...school.Sections];
const questions = [...math.Questions, ...school.Questions];
const chapters = [...mathBook.Lessons, ...schoolBook.Lessons];
const packs = [];
for (const section of sections) {
    for (const grade of [7, 8, 9]) {
        const match = item => item.Grade === grade && item.Subject === section.Subject;
        const test = {Id:"g" + grade + "-s" + section.Subject, Grade:grade, Subject:section.Subject,
            QuestionIds:[], Answers:[], RewardClaimed:false};
        packs.push({section, lessons:chapters.filter(match), questions:questions.filter(match), test});
    }
}
await writeFile(new URL("../public/classroom/predlohy.json", import.meta.url), JSON.stringify(packs) + "\n");
