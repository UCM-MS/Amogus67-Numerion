const films = {
  hodina: {
    title: "Na hodine", audience: "Numerion pre učiteľov", duration: "1:12", file: "/filmy/na-hodine.mp4",
    synopsis: "Od vlastného testu až po odpovede žiakov. Nazrite na hodinu zlomkov z oboch strán lavice.",
    chapters: [[10.2, "Príprava hodiny"], [29.5, "Kód pre triedu"], [50.3, "Výsledky žiakov"]]
  },
  hrac: {
    title: "Ako sa hrá", audience: "Sprievodca pre hráčov", duration: "1:18", file: "/filmy/ako-sa-hra.mp4",
    synopsis: "Sleduj cestu hráča od prvého príkladu v akadémii k ťahu v súboji a na pretekársku trať.",
    chapters: [[8, "Ročník a učebnica"], [34, "Súboj s Iskrou"], [51, "Jazda na čas a licencia"]]
  },
  brana: {
    title: "Prasknutá brána", audience: "Príbehový trailer", duration: "0:45", file: "/trailer.mp4",
    synopsis: "Iskre zostávajú tri štvrtiny energie. Bude jej po záblesku stačiť sila na posledný výpad?",
    chapters: [[2.23, "Akadémia"], [20.96, "Krištáľový hrebeň"], [29.48, "Strážca prahu"]]
  },
  povodny: {
    title: "Prvý trailer s hudbou", audience: "Pôvodný strih bez komentára", duration: "0:32",
    file: "/filmy/povodny-trailer.mp4", poster: "prvy",
    synopsis: "Fontána, Iskra, motokáry a strážca pri bráne. Prvá upútavka s pôvodnou hudbou a zvukmi hry.",
    chapters: [[0, "Akadémia"], [173 / 30, "Divočina"], [348 / 30, "Preteky"]]
  }
};

const video = document.querySelector("#film");
const links = [...document.querySelectorAll("[data-film]")];
const chapterNav = document.querySelector(".chapters");
let current;
let pendingSeek = null;
let mediaRequest;
let localMedia;

function canSeek(time) {
  for (let i = 0; i < video.seekable.length; i++) {
    if (video.seekable.start(i) <= time && video.seekable.end(i) >= time) return true;
  }
  return false;
}

// Some static hosts stream an MP4 but discard Range requests. The complete
// file is seekable in the native player, including when presenting offline
// from the buffer. Fetch only the selected film and cancel when switching.
async function prepareTimeline() {
  if (mediaRequest || localMedia) return;
  const request = new AbortController();
  mediaRequest = request;
  try {
    const response = await fetch(films[current].file, {signal: request.signal});
    if (!response.ok) throw new Error("Video " + response.status);
    const blob = await response.blob();
    if (request.signal.aborted || video.ended) return;
    const resume = !video.paused;
    pendingSeek = pendingSeek ?? video.currentTime;
    localMedia = URL.createObjectURL(blob);
    video.src = localMedia;
    video.preload = "auto";
    video.load();
    if (resume) video.play().catch(() => {});
  } catch (error) {
    if (!request.signal.aborted && pendingSeek !== null) {
      const status = document.querySelector("#playback-status");
      status.textContent = "Kapitolu sa nepodarilo načítať. Skúste ju otvoriť znova.";
      status.hidden = false;
    }
  } finally {
    if (mediaRequest === request) mediaRequest = null;
  }
}

function timeLabel(seconds) {
  const whole = Math.floor(seconds);
  return Math.floor(whole / 60) + ":" + String(whole % 60).padStart(2, "0");
}

function selectFilm() {
  if (location.hash === "#prvy") history.replaceState(null, "", "#povodny");
  const key = location.hash.slice(1);
  const id = Object.hasOwn(films, key) ? key : "hodina";
  if (current === id) return;
  mediaRequest?.abort();
  mediaRequest = null;
  if (localMedia) URL.revokeObjectURL(localMedia);
  localMedia = null;
  current = id;
  pendingSeek = null;
  const film = films[id];
  video.pause();
  video.replaceChildren();
  video.preload = "none";
  video.src = film.file;
  video.poster = "/filmy/" + (film.poster || id) + ".jpg";
  video.setAttribute("aria-label", film.title);
  const captions = document.createElement("track");
  captions.kind = "captions";
  captions.srclang = "sk";
  captions.label = "Slovenčina";
  captions.src = "/filmy/" + id + ".vtt";
  video.append(captions);
  video.load();
  document.title = film.title + " | Filmy z Numerionu";
  document.querySelector("#genre").textContent = film.audience;
  document.querySelector("#film-title").textContent = film.title;
  document.querySelector("#synopsis").textContent = film.synopsis;
  document.querySelector("#runtime").textContent = film.duration || "";
  for (const link of links) {
    if (link.dataset.film === id) link.setAttribute("aria-current", "true");
    else link.removeAttribute("aria-current");
  }
  chapterNav.replaceChildren();
  document.querySelector("#playback-status").hidden = true;
  for (const [start, title] of film.chapters) {
    const button = document.createElement("button");
    button.type = "button";
    const time = document.createElement("span");
    time.textContent = timeLabel(start);
    button.append(time, document.createTextNode(title));
    button.setAttribute("aria-label", title + ", " + timeLabel(start));
    button.addEventListener("click", () => {
      document.querySelector("#playback-status").hidden = true;
      if (video.readyState >= HTMLMediaElement.HAVE_METADATA && (localMedia || canSeek(start))) {
        pendingSeek = null;
        video.currentTime = start;
      } else {
        pendingSeek = start;
        if (video.readyState >= HTMLMediaElement.HAVE_METADATA) prepareTimeline();
      }
      video.play().catch(() => {});
    });
    chapterNav.append(button);
  }
  chapterNav.hidden = film.chapters.length === 0;
}

video.addEventListener("loadedmetadata", () => {
  if (Number.isFinite(video.duration)) document.querySelector("#runtime").textContent = timeLabel(Math.round(video.duration));
  if (pendingSeek !== null && (localMedia || canSeek(pendingSeek))) {
    video.currentTime = pendingSeek;
    pendingSeek = null;
  } else if (pendingSeek !== null) {
    prepareTimeline();
  }
});
video.addEventListener("playing", () => {
  if (Number.isFinite(video.duration) && !canSeek(video.duration - .25)) prepareTimeline();
});
for (const link of links) {
  link.addEventListener("click", event => {
    if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || event.button !== 0) return;
    event.preventDefault();
    if (location.hash !== link.hash) location.hash = link.hash;
    selectFilm();
    video.play().catch(() => {});
    if (video.getBoundingClientRect().top < 0) {
      video.scrollIntoView({ block: "start", behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "instant" : "smooth" });
    }
  });
}
window.addEventListener("hashchange", selectFilm);
selectFilm();
