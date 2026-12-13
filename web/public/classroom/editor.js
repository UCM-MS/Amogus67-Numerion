import { archiveHash, decode, encode, maxBytes, toBase64 } from "./pack.js";
import { bindLiveClassroom } from "./live.js";

const $ = id => document.getElementById(id);
const clone = value => JSON.parse(JSON.stringify(value));
const draftPrefix = "numerion.classroom.draft.";
const last = "numerion.classroom.last-topic", active = "numerion.classroom.lesson";
const state = { starters:[], pack:null, tab:"book", chapter:0, question:0, auto:true, incoming:null, originalHash:"" };
let timer, routeLive;
function notice(message, error = false) {
    clearTimeout(timer); $("notice").textContent = message; $("notice").classList.toggle("error", error);
    timer = setTimeout(() => { $("notice").textContent = ""; }, error ? 11000 : 4800);
}
function el(tag, text, cls) {
    const node = document.createElement(tag);
    if (text !== undefined) node.textContent = text;
    if (cls) node.className = cls;
    return node;
}
function button(text, action, cls) {
    const b = el("button", text, cls); b.type = "button"; b.onclick = action; return b;
}
function option(value, text) { const o = el("option", text); o.value = value; return o; }
function field(name, obj, key, rows = 0) {
    const label = el("label", name), input = el(rows ? "textarea" : "input");
    input.value = obj[key] ?? "";
    if (rows) input.rows = rows;
    if (key === "SourceUrl") { input.type = "url"; input.placeholder = "https://"; label.className = "source"; }
    input.oninput = () => {
        obj[key] = input.value;
        if (key === "Prompt") delete obj.MathProof;
        save();
        if (key === "Title" || key === "Prompt") contents();
    };
    label.append(input); return label;
}
function choice(name, onChange, checked, description, radio = false) {
    const label = el("label", undefined, "check"), input = el("input");
    input.type = radio ? "radio" : "checkbox"; input.name = name; input.checked = checked;
    input.onchange = () => onChange(input.checked);
    label.append(input, document.createTextNode(description)); return label;
}
function uid(prefix) {
    const bytes = crypto.getRandomValues(new Uint8Array(10));
    return prefix + "-" + Array.from(bytes, v => v.toString(16).padStart(2, "0")).join("");
}
function save(changed = true) {
    if (changed) { state.originalHash = ""; $("review").hidden = true; }
    try {
        const t = state.pack.test;
        localStorage.setItem(draftPrefix + t.Id, JSON.stringify({pack:state.pack, auto:state.auto, originalHash:state.originalHash}));
        localStorage.setItem(last, t.Id);
        $("saved").textContent = "Uložené v tomto prehliadači";
    } catch { $("saved").textContent = "Úložisko je plné alebo vypnuté. Hodinu si stiahni."; }
}
function loadPack(pack, auto = pack.test.QuestionIds.length === 0, originalHash = "") {
    state.pack = pack; state.auto = auto; state.originalHash = originalHash;
    state.chapter = 0; state.question = 0;
    $("grade").value = pack.test.Grade; $("topic").value = pack.test.Subject;
    $("review").hidden = true;
    render();
}
function selectTopic(id) {
    const base = state.starters.find(p => p.test.Id === id) ?? state.starters[0];
    let draft;
    try { draft = JSON.parse(localStorage.getItem(draftPrefix + base.test.Id)); } catch { /* restricted storage */ }
    const usable = draft?.pack?.test?.Id === base.test.Id && Array.isArray(draft?.pack?.lessons) && Array.isArray(draft?.pack?.questions);
    if (usable) loadPack(draft.pack, draft.auto, draft.originalHash || "");
    else loadPack(clone(base));
    save(false);
}
function indexLabel(i) { return String(i + 1).padStart(2, "0"); }
function contents() {
    const aside = $("contents"), p = state.pack, book = state.tab === "book";
    aside.replaceChildren();
    if (state.tab === "test") {
        aside.append(el("h2", "Zostava testu"), el("p", p.section.Name + " · " + p.test.Grade + ". ročník", "count"));
        const info=el("p", "Test má šesť otázok. V triednej miestnosti uvidíš odpovede priebežne aj s vysvetlením chýb.", "hint");
        info.style.marginTop="12px"; aside.append(info); return;
    }
    const list = book ? p.lessons : p.questions, current = book ? state.chapter : state.question;
    aside.append(el("h2", book ? "Kapitoly učebnice" : "Banka otázok"));
    const ol = el("ol");
    list.forEach((item, i) => {
        const title = book ? item.Title : item.Prompt;
        const btn = button("", () => {
            if (book) state.chapter = i; else state.question = i;
            render();
            const first = $("form").querySelector("input,textarea"); first?.focus({preventScroll:true});
            if (window.matchMedia("(max-width:700px)").matches) $("form").scrollIntoView({block:"start"});
        }, "list-entry");
        btn.setAttribute("aria-current", i === current ? "true" : "false");
        btn.append(el("span", indexLabel(i), "idx"), el("span", title?.trim() || (book ? "Nová kapitola" : "Nová otázka")));
        const li = el("li"); li.append(btn); ol.append(li);
    });
    const scroll = aside.dataset.scroll;
    ol.onscroll = () => { aside.dataset.scroll = String(ol.scrollTop); };
    const add = button(book ? "+ Pridať kapitolu" : "+ Pridať otázku", () => {
        const t = p.test;
        if (book) {
            p.lessons.push({Id:uid("kap"), Grade:t.Grade, Subject:t.Subject, Title:"", Explanation:"", WorkedExample:"", Takeaway:"", SourceUrl:""});
            state.chapter = list.length - 1;
        } else {
            p.questions.push({Id:uid("ot"), Grade:t.Grade, Subject:t.Subject, AgeBand:2, Difficulty:1, SectionId:p.section.Id,
                Prompt:"", Options:["","","",""], CorrectOption:0, Explanation:"", SourceUrl:""});
            state.question = list.length - 1;
        }
        save(); render(); $("form").querySelector("input,textarea")?.focus();
    }, "add");
    add.disabled = list.length >= (book ? 30 : 100);
    aside.append(ol, add); ol.scrollTop = Number(scroll) || 0;
}
function removeItem(book) {
    const p=state.pack, list = book ? p.lessons : p.questions, i = book ? state.chapter : state.question;
    if (!window.confirm(book ? "Odstrániť túto kapitolu z rozpracovanej hodiny?" : "Odstrániť túto otázku z banky aj zo zostavy testu?")) return;
    const [removed] = list.splice(i, 1);
    if (book) state.chapter = Math.max(0,i - 1);
    else {
        state.question = Math.max(0,i - 1);
        p.test.QuestionIds = p.test.QuestionIds.filter(id => id !== removed.Id);
        setAnswers();
    }
    save(); render();
}
function positionButtons(list, index, changeIndex) {
    const controls = el("div", undefined, "row");
    [-1,1].forEach(step => {
        const b = button(step === -1 ? "Vyššie" : "Nižšie", () => {
            const dest = index + step;
            [list[index], list[dest]] = [list[dest], list[index]];
            changeIndex(dest); save(); render();
        }, "mini");
        b.disabled = index + step < 0 || index + step >= list.length;
        controls.append(b);
    });
    return controls;
}
function editorForm() {
    const p = state.pack, book = state.tab === "book", list = book ? p.lessons : p.questions;
    const i = book ? state.chapter : state.question, item = list[i], sheet = el("div", undefined, "sheet");
    $("form").replaceChildren(sheet);
    if (!item) { sheet.append(el("h2", book ? "Prvá kapitola" : "Prvá otázka"), el("p", book ? "Pridaj kapitolu do učebnice." : "Pridaj otázku do banky.")); return; }
    const header = el("header");
    header.append(el("h2", (book ? "Kapitola " : "Otázka ") + indexLabel(i)), button("Odstrániť", () => removeItem(book), "mini remove"));
    sheet.append(header);
    if (book) {
        const meta=el("details"), desc=el("div",undefined,"field-panel");
        meta.append(el("summary","Názov a opis celej hodiny"));
        desc.append(field("Názov hodiny",p.section,"Name"),field("Opis hodiny",p.section,"Description",2)); meta.append(desc);
        sheet.append(field("Názov kapitoly", item, "Title"), field("Výklad", item, "Explanation", 6),
            field("Vyriešený príklad", item, "WorkedExample", 4), field("Čo si zapamätať", item, "Takeaway", 3),
            field("Zdroj (nepovinný)", item, "SourceUrl"), positionButtons(list, i, v => {state.chapter = v;}),meta);
        return;
    }
    sheet.append(field("Zadanie otázky", item, "Prompt", 2), el("p", "Označ správnu možnosť a doplň štyri rôzne odpovede.", "hint"));
    const choices = el("div", undefined, "choices");
    item.Options.forEach((value, idx) => {
        const letter = String.fromCharCode(65 + idx), line = el("div", undefined, "choice"), correct = el("input"), answer = el("input");
        correct.type = "radio"; correct.name = "correct"; correct.checked = item.CorrectOption === idx; correct.setAttribute("aria-label", "Správna odpoveď " + letter);
        correct.onchange = () => {item.CorrectOption = idx; delete item.MathProof; save();};
        answer.value = value; answer.setAttribute("aria-label", "Odpoveď " + letter); answer.placeholder = "Odpoveď " + letter;
        answer.oninput = () => {item.Options[idx] = answer.value; delete item.MathProof; save();};
        line.append(correct, answer); choices.append(line);
    });
    const difficulty = el("label","Náročnosť"), select = el("select");
    ["Základná", "Mierne náročná", "Náročná", "Výzva"].forEach((d, i) => select.append(option(i+1, d)));
    select.value = item.Difficulty; select.onchange = () => {item.Difficulty = Number(select.value); save();}; difficulty.append(select);
    sheet.append(choices, field("Vysvetlenie riešenia", item, "Explanation", 3), difficulty, field("Zdroj (nepovinný)", item, "SourceUrl"));
}
function setAnswers() { state.pack.test.Answers = state.pack.test.QuestionIds.map(() => -1); }
function testForm() {
    const p = state.pack, t = p.test;
    const sheet = el("section", undefined, "sheet"); $("form").replaceChildren(sheet);
    sheet.append(el("h2", "Výber otázok"));
    function mode(auto) {
        if (auto && t.QuestionIds.length && !confirm("Zrušiť vlastný výber a prejsť na náhodné otázky?")) { render(); return; }
        state.auto = auto;
        if (auto) { t.QuestionIds = []; setAnswers(); }
        save(); render();
    }
    sheet.append(choice("mode", () => mode(true), state.auto, "Náhodných šesť otázok z banky", true),
        choice("mode", () => mode(false), !state.auto, "Vlastný výber a poradie", true));
    if (state.auto) {
        sheet.append(el("p", "Ak chceš celej triede dať rovnaké zadanie, použi vlastný výber.", "hint")); return;
    }
    sheet.append(el("h3", "Poradie v teste · " + t.QuestionIds.length + " / 6"));
    const ordered = el("ol", undefined, "test-list");
    t.QuestionIds.forEach((id,i) => {
        const q = p.questions.find(q => q.Id === id), li = el("li");
        li.append(el("span", indexLabel(i), "idx"), el("span", q?.Prompt || "Otázka bez zadania", "grow"),
            positionButtons(t.QuestionIds, i, () => {})); ordered.append(li);
    });
    sheet.append(ordered, el("h3","Otázky z banky"));
    const bank = el("div", undefined, "test-bank");
    for (const q of p.questions) {
        const checked = t.QuestionIds.includes(q.Id);
        const label = choice("selected", yes => {
            if (yes) t.QuestionIds.push(q.Id); else t.QuestionIds = t.QuestionIds.filter(id => id !== q.Id);
            setAnswers(); save(); render();
        }, checked, q.Prompt || "Otázka bez zadania");
        label.querySelector("input").disabled = !checked && t.QuestionIds.length >= 6;
        bank.append(label);
    }
    sheet.append(bank);
}
function pastePanel() {
    const details=el("details"), summary=el("summary","Vložiť výsledok zo schránky"), panel=el("div",undefined,"field-panel");
    const label=el("label","Výsledok z Windows verzie"), input=el("textarea");
    input.rows=4; input.maxLength=maxBytes; input.spellcheck=false;
    input.placeholder="Sem vlož odpovede, ktoré žiak skopíroval po samostatnom teste.";
    label.append(input); panel.append(label,button("Skontrolovať vložený výsledok",guard(()=>markText(input.value)),"secondary"));
    details.append(summary,panel); return details;
}
function render() {
    if (!state.pack) return;
    document.querySelectorAll("[data-tab]").forEach(b => b.setAttribute("aria-pressed", String(b.dataset.tab === state.tab)));
    contents(); if (state.tab === "test") testForm(); else editorForm();
}
function getArchive() {
    if (!state.auto && state.pack.test.QuestionIds.length !== 6) throw Error("Do vlastného testu vyber presne šesť otázok.");
    return encode(state.pack);
}
function startGame(bytes) {
    try {
        localStorage.setItem(active, toBase64(bytes));
        sessionStorage.removeItem("numerion.classroom.live");
        sessionStorage.removeItem(active);
    }
    catch { throw Error("Prehliadač nedokázal uložiť učivo. Skontroluj voľné miesto a povoľ úložisko stránky."); }
    location.assign("/?ucivo=1");
}
function showStudentLesson(pack, bytes) {
    const target=$("lesson-preview");
    target.replaceChildren(el("h2",pack.section.Name),el("p",pack.test.Grade + ". ročník · Počet kapitol: " + pack.lessons.length + " · Test: 6 otázok"));
    const ul=el("ul");
    for(const c of pack.lessons) ul.append(el("li",c.Title));
    target.append(ul,button("Vstúpiť na hodinu",guard(() => startGame(bytes)),"primary"));
}
function guard(action) { return async (...args) => { try { await action(...args); } catch (e) { notice(e.message || "Úkon sa nepodaril.",true); } }; }
async function readFile(file) {
    if (!file) return;
    if (location.hash === "#ziak") { state.incoming=null; $("lesson-preview").replaceChildren(); }
    if (file.size > maxBytes) throw Error("Podporované sú školské ZIP súbory do 1 MiB.");
    const bytes=new Uint8Array(await file.arrayBuffer()), pack=decode(bytes);
    if (location.hash === "#ziak") {
        state.incoming = {pack,bytes}; $("offline-entry").open=true; showStudentLesson(pack,bytes); notice("Hodina je pripravená na otvorenie."); return;
    }
    const existing=localStorage.getItem(draftPrefix + pack.test.Id);
    if (existing && !confirm("Nahradiť rozpracovanú hodinu pre tento ročník a tému obsahom zo súboru?")) return;
    const hash = await archiveHash(bytes);
    loadPack(pack, pack.test.QuestionIds.length === 0, hash); save(false); notice("Hodinu môžeš upraviť.");
}
function exported(bytes) {
    const url = URL.createObjectURL(new Blob([bytes], {type:"application/zip"})), a=el("a");
    a.href=url; a.download="Numerion-" + state.pack.test.Id + ".zip"; document.body.append(a); a.click(); a.remove();
    setTimeout(() => URL.revokeObjectURL(url),30000);
}
async function mark(file) {
    if (!file) return;
    if (file.size > maxBytes) throw Error("Výsledok je priveľký.");
    return markText(await file.text());
}
async function markText(text) {
    $("review").hidden=true;
    if (text.length > maxBytes) throw Error("Výsledok je priveľký.");
    let r;
    try { r=JSON.parse(text.replace(/^\uFEFF/,"")); } catch { throw Error("Výsledok testu musí obsahovať celé zadanie odpovedí vo formáte JSON."); }
    const bytes=getArchive(), p=state.pack, ids=r?.QuestionIds, answers=r?.Answers;
    const mh=typeof r?.Id === "string" && /^class-([0-9a-f]{16})-[a-zA-Z0-9-]+$/.exec(r.Id);
    if (!mh || r.Grade !== p.test.Grade || r.Subject !== p.test.Subject || !Array.isArray(ids) || ids.length!==6 ||
        new Set(ids).size!==6 || !Array.isArray(answers) || answers.length!==6 || !answers.every(x => Number.isInteger(x) && x>=0 && x<4))
        throw Error("Výsledok nepatrí k tejto hodine alebo test ešte nebol dokončený.");
    const hash=await archiveHash(bytes);
    if (mh[1] !== hash && mh[1] !== state.originalHash) throw Error("Výsledok pochádza z inej verzie hodiny. Otvor učiteľský ZIP, ktorý dostal žiak.");
    if (!state.auto && !ids.every((id,i) => id === p.test.QuestionIds[i])) throw Error("Poradie otázok sa nezhoduje s pripraveným testom.");
    const qs = ids.map(id=>p.questions.find(q=>q.Id===id));
    if (qs.some(q=>!q)) throw Error("Otázky vo výsledku sa nenachádzajú v otvorenej hodine.");
    const correct=qs.filter((q,i)=>q.CorrectOption===answers[i]).length, target=$("review");
    target.hidden=false;
    target.replaceChildren(el("h2","Správne odpovede: " + correct + " / 6"), el("p", Math.round(correct/6*100) + " % · " + p.section.Name),
        el("p", "Odpovede sú porovnané s touto verziou zadania. Totožnosť žiaka over samostatne.", "hint"));
    qs.forEach((q,i)=>{
        if (q.CorrectOption===answers[i]) return;
        const item=el("details"); item.append(el("summary",q.Prompt),el("p","Odpoveď žiaka: " + q.Options[answers[i]]),
            el("p","Správna odpoveď: " + q.Options[q.CorrectOption]),el("p",q.Explanation)); target.append(item);
    });
    target.scrollIntoView({block:"nearest"});
}
function route() {
    const student=location.hash==="#ziak", live=routeLive();
    $("editor").hidden=student || live || !state.pack; $("student").hidden=!student;
    $("teacher-link").setAttribute("aria-current", student?"false":"page"); $("pupil-link").setAttribute("aria-current",student?"page":"false");
    $("notice").textContent="";
    if (student && state.incoming) showStudentLesson(state.incoming.pack,state.incoming.bytes);
}
async function init() {
    routeLive=bindLiveClassroom(getArchive,notice);
    route(); window.addEventListener("hashchange",route);
    $("open-file").onclick=$("student-file").onclick=()=>$("zip-file").click();
    $("zip-file").onchange=guard(async e=>{const f=e.target.files[0]; e.target.value=""; await readFile(f);});
    $("offline-result-paste").append(pastePanel());
    $("mark").onclick=()=>$("result-file").click();
    $("result-file").onchange=guard(async e=>{const f=e.target.files[0]; e.target.value=""; await mark(f);});
    $("export").onclick=guard(()=>{exported(getArchive()); notice("Stiahnutá kópia učiva je pripravená na samostatné hranie.");});
    $("preview").onclick=guard(()=>startGame(getArchive()));
    const drop=$("drop");
    drop.ondragover=e=>{e.preventDefault(); drop.classList.add("over");}; drop.ondragleave=()=>drop.classList.remove("over");
    drop.ondrop=guard(async e=>{e.preventDefault(); drop.classList.remove("over"); await readFile(e.dataTransfer.files[0]);});
    document.querySelectorAll("[data-tab]").forEach(b=>{b.onclick=()=>{state.tab=b.dataset.tab; $("contents").dataset.scroll="0"; render();};});
    for (const g of [7,8,9]) $("grade").append(option(g,g+". ročník"));
    const response=await fetch("/classroom/predlohy.json"); if(!response.ok) throw Error("Predlohy učiva sa nepodarilo načítať. Obnov stránku.");
    state.starters=await response.json();
    for(const p of state.starters.filter(p=>p.test.Grade===7)) $("topic").append(option(p.test.Subject,p.section.Name));
    let id; try{id=localStorage.getItem(last);}catch{}
    selectTopic(id); route();
    $("grade").onchange=$("topic").onchange=()=>selectTopic("g"+$("grade").value+"-s"+$("topic").value);
}
guard(init)();
