// Classroom ZIPs contain the same three JSON documents used by the Unity authoring tools.
const utf8 = new TextEncoder();
const readUtf8 = new TextDecoder("utf-8", { fatal: true });
export const maxBytes = 1024 * 1024;
const testPath = t => "StudyTests/" + t.Id + ".json";
const validId = value => typeof value === "string" && /^[a-zA-Z0-9._-]{1,100}$/.test(value);
const nonempty = value => typeof value === "string" && value.trim().length > 0;
const between = (n, min, max) => Number.isInteger(n) && n >= min && n <= max;
function source(value) {
    if (typeof value !== "string") return false;
    if (!value.trim()) return true;
    try { return ["http:", "https:"].includes(new URL(value).protocol); } catch { return false; }
}
function need(condition, message) { if (!condition) throw new Error(message); }

export function validate(pack) {
    const { section, questions, lessons, test } = pack;
    need(section && test && Array.isArray(questions) && Array.isArray(lessons), "Chýbajú časti hodiny.");
    const { Grade: grade, Subject: subject } = test;
    need(between(grade, 7, 9) && between(subject, 0, 10), "Vyber ročník 7 až 9 a tému z akadémie.");
    need(validId(section.Id) && section.Subject === subject && nonempty(section.Name) && nonempty(section.Description)
        && Number.isInteger(section.UnlockLevel) && section.UnlockLevel > 0, "Chýbajú údaje o téme.");
    const expectedSection = subject < 6 ? "section-" + subject : "school-" + ["chemistry", "physics", "biology", "geography", "history"][subject - 6];
    need(section.Id === expectedSection, "ID tematickej sekcie nezodpovedá predmetu.");
    need(between(lessons.length, 1, 30), "Hodina potrebuje 1 až 30 kapitol.");
    need(between(questions.length, 6, 100), "Do banky priprav 6 až 100 otázok.");
    const ids = new Set([section.Id]);
    function identity(item, label) {
        need(item && validId(item.Id) && !ids.has(item.Id), label + " má chýbajúce alebo duplicitné ID.");
        need(item.Grade === grade && item.Subject === subject, label + " patrí do iného ročníka alebo témy.");
        need(source(item.SourceUrl), label + " má neplatný odkaz na zdroj. Zadaj adresu http(s) alebo nechaj zdroj prázdny.");
        ids.add(item.Id);
    }
    lessons.forEach((c, i) => {
        const label = "Kapitola " + (i + 1);
        identity(c, label);
        for (const [key, name] of [["Title","názov"],["Explanation","výklad"],["WorkedExample","vyriešený príklad"],["Takeaway","zhrnutie"]])
            need(nonempty(c[key]), label + " potrebuje " + name + ".");
    });
    questions.forEach((q, i) => {
        const label = "Otázka " + (i + 1);
        identity(q, label);
        need(q.SectionId === section.Id && between(q.AgeBand, 0, 3) && between(q.Difficulty, 1, 4), label + " má neplatnú tému alebo náročnosť.");
        need(nonempty(q.Prompt) && nonempty(q.Explanation), label + " potrebuje zadanie a vysvetlenie.");
        need(Array.isArray(q.Options) && q.Options.length === 4 && q.Options.every(nonempty) &&
            new Set(q.Options.map(s => s.trim())).size === 4, label + " potrebuje štyri rôzne vyplnené odpovede.");
        need(between(q.CorrectOption, 0, 3), label + " potrebuje jednu správnu odpoveď.");
    });
    need(test.Id === "g" + grade + "-s" + subject && test.RewardClaimed === false
        && Array.isArray(test.QuestionIds) && Array.isArray(test.Answers) && test.Answers.every(a => a === -1)
        && test.Answers.length === test.QuestionIds.length, "Súbor testu musí byť čisté zadanie bez odpovedí žiaka.");
    const selected = test.QuestionIds;
    const known = new Set(questions.map(q => q.Id));
    need(selected.length === 0 || (selected.length === 6 && new Set(selected).size === 6 && selected.every(id => known.has(id))),
        "Do pevnej zostavy vyber šesť rôznych otázok z tejto hodiny.");
    return pack;
}

const crcTable = Array.from({ length: 256 }, (_, i) => {
    let n = i;
    for (let k = 0; k < 8; k++) n = n & 1 ? (n >>> 1) ^ 0xedb88320 : n >>> 1;
    return n >>> 0;
});
function crc32(bytes) {
    let hash = 0xffffffff;
    for (const b of bytes) hash = crcTable[(hash ^ b) & 255] ^ (hash >>> 8);
    return (hash ^ 0xffffffff) >>> 0;
}
function block(size) {
    const bytes = new Uint8Array(size);
    const view = new DataView(bytes.buffer);
    return { bytes, u16: (at, v) => view.setUint16(at, v, true), u32: (at, v) => view.setUint32(at, v, true) };
}
export function encode(pack) {
    validate(pack);
    const files = [
        ["curriculum.json", {SchemaVersion:2, Sections:[pack.section], Questions:pack.questions}],
        ["lessons.json", {SchemaVersion:1, LessonCount:pack.lessons.length, Lessons:pack.lessons}],
        [testPath(pack.test), pack.test],
    ];
    const entries = [], directory = [];
    let offset = 0, directorySize = 0;
    for (const [name, json] of files) {
        const path = utf8.encode(name), data = utf8.encode(JSON.stringify(json)), crc = crc32(data);
        const local = block(30 + path.length), central = block(46 + path.length);
        local.u32(0, 0x04034b50); local.u16(4, 20); local.u16(6, 0x800); local.u16(12, 33);
        local.u32(14, crc); local.u32(18, data.length); local.u32(22, data.length); local.u16(26, path.length); local.bytes.set(path, 30);
        central.u32(0, 0x02014b50); central.u16(4, 20); central.u16(6, 20); central.u16(8, 0x800); central.u16(14, 33);
        central.u32(16, crc); central.u32(20, data.length); central.u32(24, data.length); central.u16(28, path.length);
        central.u32(42, offset); central.bytes.set(path, 46);
        entries.push(local.bytes, data); directory.push(central.bytes);
        offset += local.bytes.length + data.length; directorySize += central.bytes.length;
    }
    const end = block(22);
    end.u32(0, 0x06054b50); end.u16(8, files.length); end.u16(10, files.length); end.u32(12, directorySize); end.u32(16, offset);
    need(offset + directorySize + 22 <= maxBytes, "Hodina presahuje 1 MiB. Skráť materiály alebo ich rozdeľ na dve hodiny.");
    const zip = new Uint8Array(offset + directorySize + 22);
    let p = 0;
    for (const bytes of [...entries, ...directory, end.bytes]) { zip.set(bytes, p); p += bytes.length; }
    return zip;
}

export function decode(bytes) {
    const invalid = "Súbor nie je platný školský balík Numerionu. Použi ZIP exportovaný z prípravy hodiny.";
    try {
        need(bytes.length >= 22 && bytes.length <= maxBytes, invalid);
        const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        const u16 = at => view.getUint16(at, true), u32 = at => view.getUint32(at, true);
        const end = bytes.length - 22;
        need(u32(end) === 0x06054b50 && !u16(end + 4) && !u16(end + 6) && !u16(end + 20)
            && u16(end + 8) === 3 && u16(end + 10) === 3, invalid);
        const dir = u32(end + 16);
        need(dir + u32(end + 12) === end, invalid);
        let c = dir;
        const files = new Map();
        const ranges = [];
        for (let i = 0; i < 3; i++) {
            const original = c;
            need(c + 46 <= end && u32(c) === 0x02014b50 && u16(c + 10) === 0 && (u16(c + 8) & ~0x800) === 0 && u16(c + 34) === 0, invalid);
            const size = u32(c + 24), crc = u32(c + 16), nl = u16(c + 28);
            const name = readUtf8.decode(bytes.subarray(c + 46, c + 46 + nl));
            need(name === "curriculum.json" || name === "lessons.json" || /^StudyTests\/g[789]-s(?:[0-9]|10)\.json$/.test(name), invalid);
            c += 46 + nl + u16(c + 30) + u16(c + 32);
            const local = u32(original + 42);
            need(c <= end && !files.has(name) && size === u32(original + 20) && size <= maxBytes && local + 30 <= dir, invalid);
            need(u32(local) === 0x04034b50 && u16(local + 6) === u16(original + 8) && u16(local + 8) === 0
                && u32(local + 14) === crc && u32(local + 18) === size && u32(local + 22) === size, invalid);
            const start = local + 30 + u16(local + 26) + u16(local + 28);
            need(start + size <= dir && readUtf8.decode(bytes.subarray(local + 30, local + 30 + u16(local + 26))) === name, invalid);
            const data = bytes.subarray(start, start + size);
            need(crc32(data) === crc, "Súbor s učivom je poškodený. Požiadaj o novú kópiu.");
            files.set(name, JSON.parse(readUtf8.decode(data)));
            ranges.push({start:local, end:start + size});
        }
        ranges.sort((a,b) => a.start - b.start);
        need(c === end && ranges[0].start === 0 && ranges[2].end === dir && ranges[0].end === ranges[1].start && ranges[1].end === ranges[2].start, invalid);
        const curriculum = files.get("curriculum.json"), book = files.get("lessons.json");
        need(curriculum?.SchemaVersion === 2 && book?.SchemaVersion === 1 && curriculum.Sections?.length === 1, invalid);
        const test = [...files.entries()].find(([name]) => name.startsWith("StudyTests/"));
        need(test && test[1] && test[0] === testPath(test[1]), invalid);
        return validate({section:curriculum.Sections[0], questions:curriculum.Questions, lessons:book.Lessons, test:test[1]});
    } catch (e) {
        if (e instanceof RangeError || e instanceof SyntaxError || e instanceof TypeError) throw new Error(invalid);
        throw e;
    }
}

export function toBase64(bytes) {
    let raw = "";
    for (let i = 0; i < bytes.length; i += 8192) raw += String.fromCharCode(...bytes.subarray(i, i + 8192));
    return btoa(raw);
}

// SubtleCrypto is only exposed in secure contexts. A teacher can host the same
// static files over ordinary HTTP on a classroom LAN and must get the same ID.
export async function archiveHash(bytes) {
    if (globalThis.crypto?.subtle) {
        const hash = new Uint8Array(await crypto.subtle.digest("SHA-256", bytes));
        return Array.from(hash.slice(0, 8), b => b.toString(16).padStart(2, "0")).join("");
    }
    const k = [0x428a2f98,0x71374491,0xb5c0fbcf,0xe9b5dba5,0x3956c25b,0x59f111f1,0x923f82a4,0xab1c5ed5,
        0xd807aa98,0x12835b01,0x243185be,0x550c7dc3,0x72be5d74,0x80deb1fe,0x9bdc06a7,0xc19bf174,
        0xe49b69c1,0xefbe4786,0x0fc19dc6,0x240ca1cc,0x2de92c6f,0x4a7484aa,0x5cb0a9dc,0x76f988da,
        0x983e5152,0xa831c66d,0xb00327c8,0xbf597fc7,0xc6e00bf3,0xd5a79147,0x06ca6351,0x14292967,
        0x27b70a85,0x2e1b2138,0x4d2c6dfc,0x53380d13,0x650a7354,0x766a0abb,0x81c2c92e,0x92722c85,
        0xa2bfe8a1,0xa81a664b,0xc24b8b70,0xc76c51a3,0xd192e819,0xd6990624,0xf40e3585,0x106aa070,
        0x19a4c116,0x1e376c08,0x2748774c,0x34b0bcb5,0x391c0cb3,0x4ed8aa4a,0x5b9cca4f,0x682e6ff3,
        0x748f82ee,0x78a5636f,0x84c87814,0x8cc70208,0x90befffa,0xa4506ceb,0xbef9a3f7,0xc67178f2];
    const h = new Uint32Array([0x6a09e667,0xbb67ae85,0x3c6ef372,0xa54ff53a,0x510e527f,0x9b05688c,0x1f83d9ab,0x5be0cd19]);
    const data = new Uint8Array(Math.ceil((bytes.length + 9) / 64) * 64);
    data.set(bytes); data[bytes.length] = 0x80;
    const view = new DataView(data.buffer);
    view.setUint32(data.length - 4, bytes.length * 8); // Classroom archives are at most 1 MiB.
    const rotate = (x,n) => (x >>> n) | (x << (32-n));
    const w = new Uint32Array(64);
    for (let off=0; off<data.length; off+=64) {
        for (let i=0; i<16; i++) w[i]=view.getUint32(off+4*i);
        for (let i=16; i<64; i++) {
            const x=w[i-15], y=w[i-2];
            w[i]=w[i-16] + (rotate(x,7)^rotate(x,18)^(x>>>3)) + w[i-7] + (rotate(y,17)^rotate(y,19)^(y>>>10));
        }
        let [a,b,c,d,e,f,g,last] = h;
        for (let i=0; i<64; i++) {
            const ch=(e&f)^(~e&g), maj=(a&b)^(a&c)^(b&c);
            const t1=(last+(rotate(e,6)^rotate(e,11)^rotate(e,25))+ch+k[i]+w[i])>>>0;
            const t2=((rotate(a,2)^rotate(a,13)^rotate(a,22))+maj)>>>0;
            last=g;g=f;f=e;e=(d+t1)>>>0;d=c;c=b;b=a;a=(t1+t2)>>>0;
        }
        const values=[a,b,c,d,e,f,g,last];
        for(let i=0;i<8;i++)h[i]+=values[i];
    }
    return h[0].toString(16).padStart(8,"0")+h[1].toString(16).padStart(8,"0");
}
