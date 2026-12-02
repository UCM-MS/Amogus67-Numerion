"""Verified first-party Numerion 0.18.0 delta and four honest responsibility/review packages.

This is an explicit allowlist, not an export of the whole working tree. Existing paid assets,
generated scenes/HDRP state, builds, libraries, credentials and older QA remain excluded.
"""
from pathlib import Path
import argparse
import hashlib
import json
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION, BASELINE = "0.18.0", "0.17.0"
EVIDENCE = Path("docs/OVERENIE_0.18.0")
ROLES = {
    "Ivan_Beneda": (
        "Ivan Beneda", "Fyzické terénne výpravy a matematika",
        ["Assets/Lumen/Core/OfflineFieldExpeditionRules.cs",
         "Assets/Lumen/Runtime/LumenGame.Expeditions.cs",
         "Assets/Lumen/Runtime/LumenGame.FieldExpeditions.cs",
         "Assets/Lumen/Runtime/LumenHud.Expeditions.cs",
         "Assets/Lumen/Runtime/LumenHud.FieldExpeditions.cs",
         "Tools/FieldExpeditionHarness/FieldExpeditionHarness.csproj",
         "Tools/FieldExpeditionHarness/Program.cs"],
        "Prejsť body A/B na všetkých troch ostrovoch, skontrolovať deväť matematických otázok, "
        "obnovenie zápisníka, nesprávnu odpoveď a prvú odmenu. Overiť, že návšteva menu nedáva "
        "pozorovania a odpoveď/odmena vyžadujú skutočnú polohu pri bode B."
    ),
    "Peter_Balaz": (
        "Peter Baláž", "Integrácia PC/web a overenie",
        ["Assets/Lumen/Editor/LumenProjectBuilder.cs",
         "Assets/Lumen/Runtime/OnlineAcademyClient.Chat.cs",
         "Assets/Lumen/Editor/OfflineFieldExpeditionValidation.cs",
         "Assets/Lumen/Editor/AvatarCraftValidation.cs",
         "Assets/Lumen/Editor/WorldPlacementValidation.cs",
         "Assets/Lumen/Editor/MapExperienceValidation.cs",
         "Assets/Lumen/Editor/AcademyRouteValidation.cs",
         "Assets/Lumen/Editor/NpcLifeValidation.cs",
         "Assets/Lumen/Editor/PetAnimationValidation.cs",
         "Assets/Lumen/Editor/ResidentAudioValidation.cs",
         "Assets/Lumen/Editor/EmoteExperienceValidation.cs",
         "Tools/WebPort/LumenWebBuilder.cs",
         "Tools/WebPort/index.html",
         "Tools/package_field_update.py"],
        "Zlúčiť štyri časti, zopakovať príslušné Unity kontroly a zostavenia PC aj Web. "
        "Overiť uloženie, dotykové ovládanie a gestá v spoločnej miestnosti. Samostatný webový "
        "worker nie je súčasťou Unity záplaty; jeho zmenu prevziať z webového repozitára podľa "
        "poznámky WEB-WORKER-0.18.0.txt."
    ),
    "Aleksandra_Talyzina": (
        "Aleksandra Talyzina", "Umiestnenie sveta, kamera, postavy a peti",
        ["Assets/Lumen/World/AcademyWorld.cs",
         "Assets/Lumen/World/AcademyWorld.Arena.cs",
         "Assets/Lumen/World/AcademyWorld.Expeditions.cs",
         "Assets/Lumen/World/AcademyWorld.RestGarden.cs",
         "Assets/Lumen/World/CampusPlacementPlan.cs",
         "Assets/Lumen/World/CampusResidents.cs",
         "Assets/Lumen/World/ExplorerCameraCollision.cs",
         "Assets/Lumen/World/ExplorerCameraOccluder.cs",
         "Assets/Lumen/World/SyntyAcademyDecor.cs",
         "Assets/Lumen/World/AvatarFactory.cs",
         "Assets/Lumen/World/AvatarCraftDetails.cs",
         "Assets/Lumen/World/CompanionCraftDetails.cs",
         "Assets/Lumen/World/CompanionModels.cs",
         "Assets/Lumen/World/CompanionModelMotion.cs"],
        "Prejsť koridory, korene stromov, lavičky, šesť fyzických bodov a priblíženie kamery. "
        "Posúdiť detaily postáv/petov, siluety a čitateľnosť na menšom displeji. Zachovať "
        "pôvodné ID staníc a príchodové body; nevkladať zakúpené zdrojové balíky do odovzdania."
    ),
    "Alexander_Brezina": (
        "Alexander Brezina", "Gestá, originálne zvuky a rozhranie",
        ["Assets/Lumen/Runtime/LumenEmoteGraphics.cs",
         "Assets/Lumen/Runtime/LumenHud.Chat.cs",
         "Assets/Lumen/World/AvatarVisual.Emotes.cs",
         "Assets/Lumen/Runtime/LumenHud.Emotes.cs",
         "Assets/Lumen/Runtime/LumenHud.Theme.cs",
         "Assets/Lumen/Runtime/LumenHud.Mobile.cs",
         "Tools/generate_emote_audio.py",
         "Assets/Lumen/Resources/Audio/emote-clap.wav",
         "Assets/Lumen/Resources/Audio/emote-dance.wav",
         "Assets/Lumen/Resources/Audio/emote-point.wav",
         "Assets/Lumen/Resources/Audio/emote-salute.wav"],
        "Posúdiť nové gestá, ich ikony a štyri pôvodné zvuky, striedme menu a dotykové plochy. "
        "Skúsiť zrušenie gesta pohybom, obmedzenie pohybu, stíšenie a čitateľnosť/scroll na "
        "telefóne. Zapísať iba skutočne vykonaný review alebo vlastné úpravy."
    ),
}

WORKER_NOTE = (
    "NUMERION 0.18.0 — samostatný webový worker\n\n"
    "Tieto štyri časti sú záplata Unity projektu 0.17.0. Neobsahujú zdrojový súbor webového "
    "workera ani jeho testy, ktoré patria do samostatného webového repozitára. Jeho rozšírenie "
    "zoznamu gest treba prevziať a overiť v danom repozitári. Unity balíky samy neaktualizujú "
    "API chatu ani verejný web. Sprievodná záplata Numerion-0.18.0-Peter_Balaz-web-worker.patch "
    "v priečinku odovzdania obsahuje iba dva zmenené súbory samostatného webového repozitára. "
    "Peter pri integrácii skontroluje zodpovedajúcu webovú zmenu "
    "a skutočný záznam publikovania; neoznačí ju za súčasť týchto ZIP súborov.\n\n"
    "Pôvodný /classic, platené zdrojové assety, osobné nastavenia, prihlasovacie údaje, "
    "Library/Builds, vygenerovaná scéna/HDRP stav a historické priečinky overenia nie sú "
    "súčasťou tejto záplaty.\n"
)


def source(relative):
    relative = Path(relative)
    if relative.is_absolute():
        raise ValueError("Only repository-relative allowlisted paths are accepted")
    path = (ROOT / relative).resolve()
    path.relative_to(ROOT)
    if not path.is_file():
        raise FileNotFoundError(path)
    return path


def digest(data):
    return hashlib.sha256(data).hexdigest()


def paths(role):
    selected = [Path(p) for p in role[2]]
    selected += [Path(p + ".meta") for p in role[2] if p.startswith("Assets/") and p.endswith((".cs", ".wav"))]
    return selected


def note(role):
    files = "\n".join("- " + p.as_posix() for p in paths(role))
    return (f"NUMERION {VERSION} — {role[0]}\nOblasť: {role[1]}\n"
            "Podiel zodpovednosti za ďalšiu kontrolu a odovzdanie: 25 %.\n\n"
            f"ÚLOHA PRI PREVZATÍ\n{role[3]}\n\nSÚBORY ČASTI\n{files}\n\n"
            f"Záplata existujúceho projektu {BASELINE}; nie samostatná hra ani zostavenie. "
            "Najprv vytvoriť pracovnú kópiu pôvodného projektu a zlúčiť všetky štyri časti, pretože "
            "partial triedy, svet a kontroly na seba nadväzujú. Zachovať priložené Unity .meta. "
            "ProjectSettings/ProjectSettings.asset je iba v hlavnom balíku. Pôvodné zálohy nenahrádzať.\n\n"
            "Pripravené s asistenciou Codexu. Mená určujú zodpovednosť za nasledujúcu kontrolu "
            "a vlastné spracovanie; nie sú tvrdením o samostatnom autorstve, minulých hodinách "
            "alebo hotových ľudských commitoch. 25 % nevyjadruje podiel bajtov ani historickej práce. "
            "Každý pri odovzdaní uvedie iba skutočne vykonanú prácu a overenia. Rozsah skutočného "
            "overenia je v qa-summary.json. Balík nič automaticky nepublikuje.\n")


def archive(target, selected, payloads, notes):
    files = {p.as_posix(): payloads[p] for p in sorted(set(selected), key=lambda p: p.as_posix())}
    generated = {name: text.encode("utf-8") for name, text in notes.items()}
    manifest = {
        "version": VERSION, "baseline": BASELINE, "packageType": "first-party game delta",
        "responsibilityPercentPerMember": 25,
        "files": [{"file": name, "bytes": len(data), "sha256": digest(data)} for name, data in files.items()],
        "generatedNotes": list(generated),
        "excludedExternalComponent": "Separate web repository worker and worker tests; see WEB-WORKER-0.18.0.txt",
    }
    files.update(generated)
    files[f"MANIFEST-{VERSION}.json"] = json.dumps(manifest, ensure_ascii=False, indent=2).encode("utf-8")
    with zipfile.ZipFile(target, "x", zipfile.ZIP_DEFLATED) as out:
        for name, data in files.items():
            out.writestr(name, data)
    with zipfile.ZipFile(target) as check:
        if check.testzip() is not None:
            raise RuntimeError("ZIP CRC failed: " + str(target))
        for name, data in files.items():
            if digest(check.read(name)) != digest(data):
                raise RuntimeError("ZIP content mismatch: " + name)
    return {"file": str(target), "bytes": target.stat().st_size, "sha256": digest(target.read_bytes()), "entries": len(files)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ready", action="store_true", help="Package only after the actual build and browser checks are recorded.")
    if not parser.parse_args().ready:
        parser.error("Requires --ready after actual build and browser QA; no archives have been created.")
    summary = json.loads(source(EVIDENCE / "qa-summary.json").read_text(encoding="utf-8"))
    if (summary.get("version") != VERSION
            or any(type(summary.get(key)) is not int or summary[key] != 0 for key in ("nativeBuildExit", "webBuildExit"))
            or summary.get("browserVerified") is not True):
        raise RuntimeError("Actual QA gate not met for " + VERSION)
    settings = source("ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
    if not re.search(r"(?m)^\s*bundleVersion:\s*" + re.escape(VERSION) + r"\s*$", settings):
        raise RuntimeError("Wrong project version")
    for line in settings.splitlines():
        if re.search(r"(?i)(password|passwd|secret|token|api[_-]?key)\s*:", line) and line.split(":", 1)[1].strip() not in ("", '""', "''", "{}", "0"):
            raise RuntimeError("Credential-like setting; refusing export")
    common = [EVIDENCE / "qa-summary.json", EVIDENCE / "TIM-25.txt", Path("docs/NUMERION-0.18.0.md")]
    all_paths = common + [Path("ProjectSettings/ProjectSettings.asset")]
    for role in ROLES.values():
        all_paths += paths(role)
    # Read a single source snapshot before writing any archive, so all four shares and main agree.
    payloads = {p: source(p).read_bytes() for p in sorted(set(all_paths), key=lambda p: p.as_posix())}
    destination = ROOT.parent / "NUMERION-0.18.0-BALIKY"
    targets = {key: destination / f"Numerion-0.18.0-{key}-25-percent.zip" for key in ROLES}
    main_zip = ROOT.parent / "Numerion-0.18.0-zmeny.zip"
    for target in [main_zip, *targets.values()]:
        if target.exists():
            raise FileExistsError(target)
    destination.mkdir(exist_ok=True)
    result = [archive(targets[key], common + paths(role), payloads,
                      {f"README-{key}.txt": note(role), "WEB-WORKER-0.18.0.txt": WORKER_NOTE}) for key, role in ROLES.items()]
    result.append(archive(main_zip, all_paths, payloads,
                          {**{f"README-{key}.txt": note(role) for key, role in ROLES.items()}, "WEB-WORKER-0.18.0.txt": WORKER_NOTE}))
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
