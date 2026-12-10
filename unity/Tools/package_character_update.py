"""Verified first-party Numerion 0.20.0 character/economy delta and four responsibility/review packages.

Explicit allowlist only: no paid assets, generated scene/HDRP state, builds, credentials,
historical QA folders, or claimed human authorship. The explicit first-party web patch is included only in the integration and main packages. This script never publishes a site.
"""
from pathlib import Path
import argparse
import hashlib
import json
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION, BASELINE = "0.20.0", "0.19.0"
EVIDENCE = Path("docs/OVERENIE_0.20.0")
ROLES = {
    "Ivan_Beneda": (
        "Ivan Beneda", "Herné mince a trvalé kozmetické odomknutia",
        ["Assets/Lumen/Core/WardrobeCatalog.cs",
         "Assets/Lumen/Runtime/LumenGame.Wardrobe.cs",
         "Assets/Lumen/Editor/WardrobeValidation.cs"],
        "Skontrolovať štyri deterministické doplnky, ich ceny a presné jednorazové odpočítanie "
        "herných mincí. Overiť nedostatok mincí, neplatnú voľbu, opakované stlačenie, staré "
        "uloženie a vlastníctvo po načítaní. Nákup iba odomyká vzhľad; nesmie pridávať silu, "
        "meniť učivo, automaticky potvrdiť rozpracovanú postavu ani účtovať druhýkrát."
    ),
    "Peter_Balaz": (
        "Peter Baláž", "Integrácia PC/web, prenos vzhľadu a zostavenia",
        ["Assets/Lumen/Core/LearningService.cs",
         "Assets/Lumen/Networking/NetworkAppearance.cs",
         "Assets/Lumen/Networking/Tests/EditMode/NetworkValidationTests.cs",
         "Assets/Lumen/Runtime/LumenGame.cs",
         "Assets/Lumen/Runtime/LumenGame.Shared.cs",
         "Assets/Lumen/Runtime/SharedOnlineSmokeCheck.cs",
         "Assets/Lumen/Editor/SharedPeerPlaybackValidation.cs",
         "Assets/Lumen/Editor/LumenProjectBuilder.cs",
         "Tools/export_web_project.py",
         "Tools/WebPort/LumenWebBuilder.cs",
         "Tools/WebPort/index.html",
         "Tools/prepare_shared_playtest.py",
         "Tools/package_character_update.py",
         "docs/OVERENIE_0.20.0/Peter_Balaz-web-worker.patch"],
        "Zlúčiť všetky štyri časti a skontrolovať normalizáciu a prenos nových doplnkov "
        "medzi PC a webom aj pri starom uloženom profile. Zopakovať Unity kontroly, oba "
        "buildy a skutočné spoločné hranie; samotný headless alebo lokálny test nenazývať "
        "vizuálnym či hardvérovým overením všetkých zariadení. Priloženú web-worker.patch "
        "aplikovať do samostatného webového repozitára, nikdy do Unity Assets. Zachovať "
        "existujúci server, uloženia a oprávnenia; neprepisovať celú históriu."
    ),
    "Aleksandra_Talyzina": (
        "Aleksandra Talyzina", "Detailná postava a štyri nové 3D doplnky",
        ["Assets/Lumen/World/AvatarFactory.cs",
         "Assets/Lumen/World/AvatarCraftDetails.cs",
         "Assets/Lumen/World/AvatarVisual.Wardrobe.cs",
         "Assets/Lumen/Editor/AvatarCraftValidation.cs"],
        "Posúdiť remeselné detaily tváre, účesu a oblečenia a čitateľnosť okuliarov, šatky, "
        "slúchadiel a plášťa v hre aj náhľade. Overiť pôvodné účesy a doplnky, gestá, "
        "artikulované kĺby, korene modelu a rozpočet geometrie. Zachovať kolízie a "
        "zdieľané zdroje. Neposudzovať výkon iba podľa počtu automatických kontrol."
    ),
    "Alexander_Brezina": (
        "Alexander Brezina", "3D editor postavy a zjednodušená ponuka",
        ["Assets/Lumen/Runtime/LumenHud.Profile.cs",
         "Assets/Lumen/Runtime/LumenCharacterPreview.cs",
         "Assets/Lumen/Runtime/LumenHud.cs",
         "Assets/Lumen/Runtime/LumenHud.Theme.cs",
         "Assets/Lumen/Runtime/LumenHud.Mobile.cs",
         "Assets/Lumen/Editor/ProfileValidation.cs",
         "Assets/Lumen/Editor/MobileExperienceValidation.cs",
         "Assets/Lumen/Editor/SimpleUiValidation.cs"],
        "Prejsť jednotlivé kroky editora, živý náhľad a otáčanie postavy; odlíšiť náhľad "
        "zamknutého doplnku od jeho kúpy a uloženia vzhľadu. Overiť, že zrušenie zachová "
        "pôvodnú postavu a že menu neukazuje všetky nástroje naraz. Skúsiť malé a krátke "
        "obrazovky, potvrdenie, scrollovanie, klávesnicu a dotykové plochy na skutočnom "
        "zariadení; zapísať iba naozaj vykonané kontroly a vlastné úpravy."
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
            "pretože partial triedy, nové doplnky a kontroly na seba nadväzujú. Zachovať Unity .meta. "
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
    common = [EVIDENCE / "qa-summary.json", EVIDENCE / "TIM-25.txt", Path("docs/NUMERION-0.20.0.md")]
    all_paths = common + [Path("ProjectSettings/ProjectSettings.asset")]
    for role in ROLES.values():
        all_paths += paths(role)
    # All role archives and main use the same already-read source snapshot.
    payloads = {p: source(p).read_bytes() for p in sorted(set(all_paths), key=lambda p: p.as_posix())}
    destination = ROOT.parent / "NUMERION-0.20.0-BALIKY"
    targets = {key: destination / f"Numerion-0.20.0-{key}-25-percent.zip" for key in ROLES}
    main_zip = ROOT.parent / "Numerion-0.20.0-zmeny.zip"
    for target in [main_zip, *targets.values()]:
        if target.exists():
            raise FileExistsError(target)
    destination.mkdir(exist_ok=True)
    result = [archive(targets[key], common + paths(role), payloads, {f"README-{key}.txt": note(role)}) for key, role in ROLES.items()]
    result.append(archive(main_zip, all_paths, payloads, {f"README-{key}.txt": note(role) for key, role in ROLES.items()}))
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
