"""Verified first-party Numerion 0.19.0 delta and four responsibility/review packages.

Explicit allowlist only: no paid assets, generated scene/HDRP state, builds, credentials,
historical QA folders, or claimed human authorship. This script never publishes a site.
"""
from pathlib import Path
import argparse
import hashlib
import json
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION, BASELINE = "0.19.0", "0.18.0"
EVIDENCE = Path("docs/OVERENIE_0.19.0")
ROLES = {
    "Ivan_Beneda": (
        "Ivan Beneda", "Rozšírenie peších terénnych výprav a matematiky",
        ["Assets/Lumen/Core/OfflineFieldExpeditionRules.cs",
         "Assets/Lumen/Runtime/LumenGame.FieldExpeditions.cs",
         "Assets/Lumen/Runtime/LumenHud.FieldExpeditions.cs",
         "Assets/Lumen/Runtime/LumenHud.Expeditions.cs",
         "Tools/FieldExpeditionHarness/FieldExpeditionHarness.csproj",
         "Tools/FieldExpeditionHarness/Program.cs"],
        "Prejsť tri nové úlohy pri zásobách, priestorových modeloch a výskumných dátach; "
        "overiť deväť nových otázok pre 7.–9. ročník. Skontrolovať pôvodné tri výpravy, uložené "
        "receipty, zápisník a jednorazové odmeny. Nové oblasti sa majú dosiahnuť chôdzou; "
        "otvorenie výberu nesmie odmeňovať ani teleportovať hráča."
    ),
    "Peter_Balaz": (
        "Peter Baláž", "Zdieľaná miestnosť, integrácia PC/web a overenie",
        ["Assets/Lumen/Runtime/SharedPeerPlayback.cs",
         "Assets/Lumen/Runtime/OnlineAcademyClient.cs",
         "Assets/Lumen/Runtime/LumenGame.Shared.cs",
         "Assets/Lumen/Runtime/LumenHud.Online.cs",
         "Assets/Lumen/Editor/SharedPeerPlaybackValidation.cs",
         "Assets/Lumen/Editor/OnlineInterfaceValidation.cs",
         "Assets/Lumen/Editor/OfflineFieldExpeditionValidation.cs",
         "Assets/Lumen/Editor/ResidentAudioValidation.cs",
         "Assets/Lumen/Editor/LumenProjectBuilder.cs",
         "Tools/WebPort/LumenWebBuilder.cs",
         "Tools/WebPort/index.html",
         "Tools/prepare_shared_playtest.py",
         "Tools/package_expedition_update.py"],
        "Zlúčiť všetky štyri časti, skontrolovať prehrávanie pohybu vzdialeného hráča, "
        "odchod a návrat do miestnosti a správne uvoľnenie objektov. Zopakovať príslušné "
        "Unity kontroly a PC/Web zostavenia. V spoločnej HTTPS miestnosti overiť skutočný "
        "PC klient spolu s prehliadačom; samotný lokálny test netvrdiť ako hotové spoločné "
        "hranie. Rozsah a obmedzenia prevziať zo záznamu skutočného overenia."
    ),
    "Aleksandra_Talyzina": (
        "Aleksandra Talyzina", "Matematické modely, povrchy a prostredie",
        ["Assets/Lumen/World/AcademyWorld.cs",
         "Assets/Lumen/World/AcademyWorld.Architecture.cs",
         "Assets/Lumen/World/AcademyWorld.FieldMissions.cs",
         "Assets/Lumen/World/AcademyWorld.SurveyorCraft.cs",
         "Assets/Lumen/World/SurveyorCraftResources.cs",
         "Assets/Lumen/Editor/SurveyorCraftValidation.cs"],
        "Posúdiť mierku povrchov, škáry a detaily ciest, čitateľnosť pomeru 2 : 3, modelov "
        "kocky/kvádra a dátových stĺpcov. Prejsť nové body A/B a predné obchádzky kioskov. "
        "Overiť limit geometrie a zánik dočasných zdrojov; pôvodné textúry a platené balíky "
        "nekopírovať do tejto záplaty. Zachovať stanice, príchodové body a pôvodné trasy."
    ),
    "Alexander_Brezina": (
        "Alexander Brezina", "Súboje, pohyb petov a mobilná kamera",
        ["Assets/Lumen/Runtime/LumenBattleEffects.cs",
         "Assets/Lumen/Runtime/LumenBattlePresentation.cs",
         "Assets/Lumen/Runtime/BattlePresentationTracker.cs",
         "Assets/Lumen/Runtime/LumenHud.Battle.cs",
         "Assets/Lumen/Runtime/LumenHud.cs",
         "Assets/Lumen/World/CompanionLife.cs",
         "Assets/Lumen/World/CompanionModelMotion.cs",
         "Assets/Lumen/Editor/BattleEffectsValidation.cs",
         "Assets/Lumen/Editor/BattlePresentationValidation.cs",
         "Assets/Lumen/Editor/CompanionLifeValidation.cs",
         "Assets/Lumen/Editor/PetAnimationValidation.cs",
         "Assets/Lumen/Runtime/LumenTouchControls.cs",
         "Assets/Lumen/Runtime/LumenGame.cs",
         "Assets/Lumen/Runtime/LumenHud.Settings.cs",
         "Assets/Lumen/Editor/MobileControlValidation.cs"],
        "Posúdiť časovanie súbojových efektov a pohyb petov pri chôdzi, zastavení a otáčaní. "
        "Prejsť dotykové otáčanie a nové vycentrovanie kamery, rozhranie nastavení, obmedzenie "
        "pohybu a krátku obrazovku. Výkon a vzhľad posúdiť na skutočnom zariadení; zapisovať "
        "iba naozaj vykonaný review alebo vlastné úpravy."
    ),
}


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
            "Najprv vytvoriť pracovnú kópiu pôvodného projektu a zlúčiť všetky štyri časti, "
            "pretože partial triedy, svet a kontroly na seba nadväzujú. Zachovať Unity .meta. "
            "ProjectSettings/ProjectSettings.asset je iba v hlavnom balíku. Pôvodné zálohy "
            "nenahrádzať. Zostavenia, Library, vygenerovaná scéna/HDRP stav, osobné nastavenia, "
            "prihlasovacie údaje, platené assety a staršie overenia nie sú priložené.\n\n"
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
    parser.add_argument("--ready", action="store_true", help="Package only after actual build and browser checks are recorded.")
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
    common = [EVIDENCE / "qa-summary.json", EVIDENCE / "TIM-25.txt", Path("docs/NUMERION-0.19.0.md")]
    all_paths = common + [Path("ProjectSettings/ProjectSettings.asset")]
    for role in ROLES.values():
        all_paths += paths(role)
    # All role archives and main use the same already-read source snapshot.
    payloads = {p: source(p).read_bytes() for p in sorted(set(all_paths), key=lambda p: p.as_posix())}
    destination = ROOT.parent / "NUMERION-0.19.0-BALIKY"
    targets = {key: destination / f"Numerion-0.19.0-{key}-25-percent.zip" for key in ROLES}
    main_zip = ROOT.parent / "Numerion-0.19.0-zmeny.zip"
    for target in [main_zip, *targets.values()]:
        if target.exists():
            raise FileExistsError(target)
    destination.mkdir(exist_ok=True)
    result = [archive(targets[key], common + paths(role), payloads, {f"README-{key}.txt": note(role)}) for key, role in ROLES.items()]
    result.append(archive(main_zip, all_paths, payloads, {f"README-{key}.txt": note(role) for key, role in ROLES.items()}))
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
