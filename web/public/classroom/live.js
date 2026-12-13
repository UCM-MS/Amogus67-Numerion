import { archiveHash, decode, maxBytes, toBase64 } from "./pack.js";

const apiBase = "/api/unity/classroom/";
const teacherKey = "numerion.classroom.teacher";
const pupilKey = "numerion.classroom.live";
const bookKey = "numerion.classroom.lesson";
const joinKey = "numerion.classroom.join-request";
const createKey = "numerion.classroom.create-request";
const $ = id => document.getElementById(id);
const onThisComputer = ["localhost","127.0.0.1","[::1]"].includes(location.hostname);
const codeOf = input => (input || "").trim().toUpperCase();
const clock = ms => new Date(ms).toLocaleTimeString("sk-SK", {hour:"2-digit", minute:"2-digit"});
const calendar = ms => new Date(ms).toLocaleString("sk-SK", {day:"numeric",month:"numeric",hour:"2-digit",minute:"2-digit"});
function node(tag, text, cls) {
    const el = document.createElement(tag);
    if (text != null) el.textContent = text;
    if (cls) el.className = cls;
    return el;
}
function stored(key) {
    try { return JSON.parse(sessionStorage.getItem(key)); } catch { return null; }
}
function keep(key, data) {
    try { sessionStorage.setItem(key, JSON.stringify(data)); }
    catch { throw new Error("Prehliadač nepovolil uloženie hodiny do tejto karty. Povoľ úložisko a skús to znova."); }
}
function requestId(key, scope) {
    const pending = stored(key);
    if (pending?.scope === scope) return pending.id;
    const id = Array.from(crypto.getRandomValues(new Uint8Array(16)), x => x.toString(16).padStart(2, "0")).join("");
    keep(key, {scope,id});
    return id;
}

// Excel uses the Slovak list separator. Quoting handles separators and newlines;
// a leading apostrophe keeps mathematical expressions and aliases as literal text.
function resultsCsv(pupils) {
    function cell(value) {
        if (typeof value === "number") return String(value);
        let text = String(value ?? "").replace(/\r\n?|\n/g, "\r\n");
        const start = text.normalize("NFKC").replace(/^[\s\p{Cf}\p{Cc}]+/u, "");
        if (/^[=+@-]/.test(start) || /^[\t\r\n]/.test(text)) text = "'" + text;
        return '"' + text.replace(/"/g, '""') + '"';
    }
    const rows = [["Prezývka","Stav testu","Zodpovedané","Počet otázok","Správne v odovzdanom teste",
        "Chybné úlohy","Odpovede žiaka","Správne riešenia","Vysvetlenia"]];
    for (const pupil of pupils) {
        const mistakes = pupil.mistakes || [];
        function list(field) {
            return mistakes.map((item,i) => {
                const value = String(item[field] ?? "");
                return mistakes.length > 1 ? (i + 1) + ". " + value : value;
            }).join("\r\n");
        }
        rows.push([pupil.alias, pupil.finished ? "Odovzdané" : pupil.answered ? "Rozpracované" : "Pripojený",
            pupil.answered, pupil.total, pupil.finished ? pupil.correct : "", list("prompt"), list("selected"), list("expected"), list("explanation")]);
    }
    return "\uFEFF" + rows.map(row => row.map(cell).join(";")).join("\r\n") + "\r\n";
}

async function post(action, body, token) {
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 18000);
    let response, result;
    try {
        response = await fetch(apiBase + action, {method:"POST", body:JSON.stringify(body), signal:controller.signal,
            credentials:"same-origin", cache:"no-store", headers:{"Content-Type":"application/json", ...(token ? {Authorization:"Bearer " + token} : {})}});
        result = await response.json();
    } catch { throw new Error("Triedny server sa neozval. Skontroluj pripojenie a skús to znova."); }
    finally { clearTimeout(timer); }
    if (!response.ok || !result?.ok) {
        const error = new Error(result?.error || "Žiadosť o triednu hodinu sa nepodarila.");
        error.status = response.status;
        throw error;
    }
    return result;
}

export function bindLiveClassroom(getArchive, notice) {
    let teacher = stored(teacherKey), busy = false, joining = false, poll, generation = 0, lastDrawn = "";
    let visibleReport = null;
    if (teacher && (!teacher.teacherToken || teacher.expiresAt <= Date.now())) {
        sessionStorage.removeItem(teacherKey); teacher = null;
    }
    const launchLabel = () => {
        $("launch-class").textContent = teacher && !teacher.closed && teacher.closesAt>Date.now() ? "Prehľad hodiny" : "Spustiť hodinu";
        $("review-closed").hidden = !teacher || !teacher.closed || teacher.expiresAt<=Date.now();
    };
    function persistTeacher(room, token) {
        const {code,title,grade,subject,fingerprint,closesAt,expiresAt,closed} = room;
        teacher = {code,title,grade,subject,fingerprint,closesAt,expiresAt,closed,teacherToken:token};
        keep(teacherKey, teacher); launchLabel();
    }
    const link = () => {
        const url = new URL("/ucitel.html", location.origin);
        url.searchParams.set("kod", teacher.code); url.hash = "ziak";
        return url.href;
    };
    function showError(id, message) {
        const box=$(id); box.hidden=!message; box.textContent=message || "";
    }
    function header() {
        $("live-title").textContent=teacher.title;
        $("live-subtitle").textContent=teacher.grade + ". ročník · " + (teacher.closed ? "Ukončená hodina" : "Prehľad hodiny");
        $("room-code").textContent=teacher.code;
        $("end-class").hidden=teacher.closed;
        $("share-class").hidden=teacher.closed;
        $("share-class").textContent=onThisComputer?"Pripojiť ďalšie zariadenie":"Kopírovať odkaz pre žiakov";
        if(teacher.closed) $("join-address").hidden=true;
        $("room-lifetime").textContent=teacher.closed ? "Prehľad je k dispozícii do " + calendar(teacher.expiresAt) + "."
            : "Hodina sa automaticky uzavrie o " + clock(teacher.closesAt) + ".";
    }
    function draw(data) {
        const pupils=data.pupils || [], difficulties=(data.difficulties || []).filter(item => item.misses > 0);
        visibleReport={code:data.code, pupils};
        $("download-results").disabled=!pupils.length;
        const completed=pupils.filter(p => p.finished).length, fingerprint=JSON.stringify([pupils,difficulties,data.closed]);
        if (lastDrawn===fingerprint) return;
        lastDrawn=fingerprint;
        $("roll-summary").textContent=pupils.length ? "Pripojení · " + pupils.length + "   /   Odovzdané testy · " + completed
            : data.closed ? "Do tejto hodiny sa nepripojil žiadny žiak." : "Čakám na prvého žiaka.";
        const roll=$("roll-list"), expanded = new Set(Array.from(roll.querySelectorAll("details[open]"),item=>item.dataset.alias));
        const focused=document.activeElement?.closest(".learner")?.dataset.alias;
        const fragment=document.createDocumentFragment();
        for(const pupil of pupils) {
            const row=node("details",null,"learner"), title=node("summary");
            row.dataset.alias=pupil.alias; row.open=expanded.has(pupil.alias);
            const status=pupil.finished ? "Odovzdané · " + pupil.correct + " / " + pupil.total
                : pupil.answered ? "V teste · " + pupil.answered + " / " + pupil.total : "Pripojený";
            title.append(node("span",pupil.alias,"learner-label"),node("span",status,"learner-status"+(pupil.finished ? " done" : "")));
            const detail=node("div",null,"detail-content");
            detail.append(node("p","Pripojenie o " + clock(pupil.joinedAt) + (pupil.finishedAt ? " · Odovzdanie o "+clock(pupil.finishedAt) : "")));
            const mistakes=pupil.mistakes || [];
            if(!mistakes.length && pupil.finished) detail.append(node("p","Všetky odpovede sú správne."));
            for(const error of mistakes) {
                const item=node("div",null,"mistake");
                item.append(node("h3",error.prompt),node("p","Odpoveď žiaka · "+error.selected),node("p","Správna odpoveď · "+error.expected));
                if(error.explanation) item.append(node("p",error.explanation));
                detail.append(item);
            }
            row.append(title,detail); fragment.append(row);
        }
        roll.replaceChildren(fragment);
        if(focused) Array.from(roll.children).find(item=>item.dataset.alias===focused)?.querySelector("summary")?.focus({preventScroll:true});
        const misses=$("class-misses"); misses.replaceChildren();
        if(!difficulties.length) misses.append(node("p",pupils.some(p=>p.answered) ? "Zatiaľ sa neobjavila žiadna chyba." : "Po prvých odpovediach tu uvidíš otázky, pri ktorých žiaci zaváhali."));
        for(const item of difficulties) {
            const line=node("div",null,"difficulty-line");
            line.append(node("span",item.prompt),node("span","Chybne "+item.misses+" z "+item.attempts)); misses.append(line);
        }
    }
    async function refresh() {
        clearTimeout(poll);
        const here=++generation, current=teacher;
        if(!current || location.hash!=="#trieda") return;
        $("refresh-class").disabled=true;
        let retry=true;
        try {
            const data=await post("dashboard",{code:current.code},current.teacherToken);
            if(here!==generation || teacher?.code!==current.code) return;
            showError("live-error","");
            persistTeacher(data,current.teacherToken); header(); draw(data);
            retry=!data.closed;
        } catch(error) {
            if(here!==generation) return;
            showError("live-error",error.message);
            if([401,403,404,410].includes(error.status)){
                retry=false; sessionStorage.removeItem(teacherKey); teacher=null; launchLabel();
                visibleReport=null; $("download-results").disabled=true;
                $("end-class").hidden=true; $("share-class").hidden=true; $("room-code").textContent="";
                $("roll-list").replaceChildren(); $("class-misses").replaceChildren(); $("roll-summary").textContent="";
                $("join-address").hidden=true;
                $("room-lifetime").textContent="V editore môžeš otvoriť novú hodinu.";
            }
        } finally {
            if(here===generation) {
                $("refresh-class").disabled=!teacher;
                if(retry && teacher && !document.hidden && location.hash==="#trieda") poll=setTimeout(refresh,3500);
            }
        }
    }
    $("launch-class").onclick=async()=>{
        if(busy) return;
        if(teacher&&!teacher.closed && teacher.closesAt>Date.now()) { location.hash="trieda"; return; }
        busy=true; $("launch-class").disabled=true;
        try {
            const bytes=getArchive(), id=await archiveHash(bytes);
            const data=await post("create",{archive:toBase64(bytes),createKey:requestId(createKey,id)});
            persistTeacher(data,data.teacherToken); sessionStorage.removeItem(createKey);
            lastDrawn=""; visibleReport=null; $("download-results").disabled=true; $("join-address").hidden=true; location.hash="trieda";
        } catch(error) { notice(error.message,true); }
        finally { busy=false; $("launch-class").disabled=false; }
    };
    $("share-class").onclick=async()=>{
        if(!teacher) return;
        if(onThisComputer) {
            notice("Na ďalšom zariadení otvor adresu Wi-Fi z okna školského servera. V časti Pre žiaka zadaj kód "+teacher.code+".");
            return;
        }
        const url=link();
        try { await navigator.clipboard.writeText(url); notice("Odkaz pre žiakov je v schránke."); }
        catch { const field=$("join-address");field.hidden=false;field.value=url;field.focus();field.select(); }
    };
    $("refresh-class").onclick=refresh;
    $("download-results").onclick=()=>{
        if (!teacher || !visibleReport || visibleReport.code!==teacher.code || !visibleReport.pupils.length) return;
        if (teacher.expiresAt<=Date.now()) { refresh(); return; }
        const csv=new Blob([resultsCsv(visibleReport.pupils)],{type:"text/csv;charset=utf-8"});
        const url=URL.createObjectURL(csv), link=document.createElement("a");
        link.href=url; link.download="numerion-vysledky-"+teacher.grade+"-rocnik-"+new Date().toLocaleDateString("sv-SE")+".csv";
        document.body.append(link); link.click(); link.remove();
        setTimeout(()=>URL.revokeObjectURL(url),4000);
    };
    $("end-class").onclick=async()=>{
        if(busy || !teacher || !confirm("Ukončiť hodinu pre celú triedu? Žiaci už nebudú môcť odovzdávať odpovede.")) return;
        busy=true; ++generation; clearTimeout(poll); $("end-class").disabled=true;
        try {
            const data=await post("close",{code:teacher.code},teacher.teacherToken);
            persistTeacher(data,teacher.teacherToken); header(); draw(data); showError("live-error",""); $("refresh-class").disabled=false;
        } catch(error) { showError("live-error",error.message); if(teacher && !teacher.closed) poll=setTimeout(refresh,3500); }
        finally { busy=false; $("end-class").disabled=false; }
    };
    $("join-code").oninput=()=>{ $("join-code").value=codeOf($("join-code").value); };
    $("join-form").onsubmit=async(event)=>{
        event.preventDefault();
        if(joining) return;
        const alias=$("join-alias").value.trim(), code=codeOf($("join-code").value);
        if(!/^[A-Z0-9]{6}$/.test(code) || !alias) { showError("join-error","Zadaj šesťznakový kód a prezývku."); return; }
        joining=true; $("enter-class").disabled=true; showError("join-error","");
        try {
            const previous=stored(pupilKey);
            const resume = previous?.code===code && previous.alias?.toLocaleLowerCase("sk")===alias.toLocaleLowerCase("sk");
            const room=resume ? await post("resume",{code},previous.pupilToken)
                : await post("join",{code,alias,joinKey:requestId(joinKey,code+"|"+alias.toLocaleLowerCase("sk"))});
            if(typeof room.archive!=="string" || room.archive.length>4*Math.ceil(maxBytes/3))
                throw new Error("Táto hodina neobsahuje platnú učebnicu.");
            const bytes=Uint8Array.from(atob(room.archive),c=>c.charCodeAt(0));
            decode(bytes);
            if(await archiveHash(bytes)!==room.fingerprint) throw new Error("Učebnica sa nenačítala celá. Skús to znova.");
            const {fingerprint,questionIds,answers,finished,closesAt,expiresAt,closed}=room;
            const credentials={code,alias:room.alias,pupilToken:resume?previous.pupilToken:room.pupilToken,
                fingerprint,questionIds,answers,finished,closesAt,expiresAt,closed};
            try { sessionStorage.setItem(bookKey,room.archive); keep(pupilKey,credentials); }
            catch { throw new Error("Prehliadač nemôže uložiť hodinu. Povoľ úložisko a skús to znova."); }
            sessionStorage.removeItem(joinKey);
            location.assign("/?ucivo=1&trieda="+encodeURIComponent(code));
        } catch(error) { showError("join-error",error.message); }
        finally { joining=false; $("enter-class").disabled=false; }
    };
    const previous=stored(pupilKey);
    const providedCode=codeOf(new URLSearchParams(location.search).get("kod"));
    if(/^[A-Z0-9]{6}$/.test(providedCode)) $("join-code").value=providedCode;
    else if(previous && previous.expiresAt>Date.now()) $("join-code").value=previous.code;
    if(previous && previous.code===$("join-code").value) $("join-alias").value=previous.alias;
    document.addEventListener("visibilitychange",()=>{ if(!document.hidden && location.hash==="#trieda") refresh(); });
    launchLabel();
    return function routeLive(){
        clearTimeout(poll); ++generation;
        const active=location.hash==="#trieda";
        $("live").hidden=!active;
        if(active) {
            if(!teacher) { location.replace("#ucitel"); return false; }
            header(); refresh();
        }
        return active;
    };
}
