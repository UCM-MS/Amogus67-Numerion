"""Package the first-party Numerion 0.15.1 UI delta after explicit QA approval."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION = "0.15.1"
EVIDENCE = Path("docs/OVERENIE_0.15.1")
SUMMARY = EVIDENCE / "qa-summary.json"
TEAM = EVIDENCE / "TIM-25.txt"
ROLES = {
    "Ivan_Beneda": {
        "name": "Ivan Beneda", "area": "Matematika a tok učenia",
        "files": ["Assets/Lumen/Runtime/LumenHud.Study.cs", "Assets/Lumen/Runtime/LumenHud.Tutorial.cs"],
        "proof": [],
        "changed": "Učivo a prvé kroky majú stručnejší obsah a jasný ďalší krok.",
        "review": "Overiť úplnosť matematického zadania a spätnej väzby; prejsť tutorial od nového profilu; skontrolovať, že skrytie podrobností nemení odmeny ani hodnotenie."
    },
    "Peter_Balaz": {
        "name": "Peter Baláž", "area": "Integrácia PC Web a overenie",
        "files": ["Assets/Lumen/Editor/LumenProjectBuilder.cs", "Assets/Lumen/Editor/MobileExperienceValidation.cs", "Assets/Lumen/Editor/TutorialValidation.cs", "Assets/Lumen/Editor/SimpleUiValidation.cs", "Tools/WebPort/LumenWebBuilder.cs", "Tools/WebPort/index.html"],
        "proof": [],
        "changed": "Zostavenia a kontroly jednoduchého UI; webový obal s rozbaľovacími možnosťami a verziou 0.15.1.",
        "review": "Prevziať všetky štyri časti, zopakovať relevantné Editor kontroly, zostaviť PC aj Web a overiť vstupy, menu a ukladanie. Verejný web publikovať až z rovnakého overeného zdroja."
    },
    "Aleksandra_Talyzina": {
        "name": "Aleksandra Talyzina", "area": "Čitateľnosť sveta a navigácia",
        "files": ["Assets/Lumen/Runtime/LumenHud.Navigation.cs"],
        "proof": ["browser-desktop.jpg"],
        "changed": "Kompaktnejšia navigácia a menej prvkov zakrývajúcich pohľad na svet; priložený skutočný webový záber.",
        "review": "Posúdiť čitateľnosť cieľa a navigácie na svetlom aj tmavom pozadí, dohliadnuť na voľný výhľad na postavu a interakčné miesto; zmenu grafického zámeru zapísať podľa skutočnej práce."
    },
    "Alexander_Brezina": {
        "name": "Alexander Brezina", "area": "Rozhranie a prezentácia",
        "files": ["Assets/Lumen/Runtime/LumenHud.cs", "Assets/Lumen/Runtime/LumenHud.Theme.cs", "Assets/Lumen/Runtime/LumenHud.Mobile.cs"],
        "proof": ["browser-study-mobile.jpg", "browser-topic-mobile.jpg"],
        "changed": "Zjednodušená hlavná ponuka a HUD, menej textu naraz, dotyková ponuka s priamou mapou; priložené skutočné mobilné webové zábery.",
        "review": "Prejsť nový a existujúci profil, všetky cesty menu a návrat; skontrolovať scroll, dlhé zadania, 44 CSS dotykové plochy, úzku obrazovku a popisy do prezentácie."
    }
}


def safe_file(relative):
    path = (ROOT / relative).resolve()
    path.relative_to(ROOT)
    if not path.is_file():
        raise FileNotFoundError(path)
    return path


def sha(data):
    return hashlib.sha256(data).hexdigest()


def source_paths(role):
    paths = [Path(p) for p in role["files"]]
    paths += [Path(p + ".meta") for p in role["files"] if p.startswith("Assets/") and p.endswith(".cs")]
    paths += [EVIDENCE / p for p in role["proof"]]
    return paths


def readme(role):
    files = "\n".join("- " + p.as_posix() for p in source_paths(role))
    return (f"NUMERION {VERSION} — {role['name']}\n"
            f"Oblasť: {role['area']}\nPodiel plánovanej kontroly a odovzdania: 25 %\n\n"
            f"ZMENENÁ OBLASŤ\n{role['changed']}\n\nSÚBORY TEJTO ČASTI\n{files}\n\n"
            f"NASLEDUJÚCA KONTROLA\n{role['review']}\n\n"
            "PREVZATIE\nToto je záplata existujúceho projektu 0.15.0, nie samostatná hra. "
            "Najprv vytvoriť pracovnú kópiu pôvodného projektu a následne zlúčiť všetky štyri časti, "
            "pretože partial triedy a nové kontroly na seba nadväzujú. Zachovať priložené Unity .meta súbory. "
            "ProjectSettings/ProjectSettings.asset je v hlavnom balíku; verziu z neho uplatniť v integračnej kópii.\n\n"
            "Zmeny sú pripravené s asistenciou Codexu. Priradenie člena je zodpovednosť za kontrolu a ďalšie "
            "spracovanie, nie tvrdenie o jeho samostatnom autorstve, odpracovaných hodinách alebo hotových commitoch. "
            "Každý pri vlastnom odovzdaní uvedie len skutočne vykonané úpravy a overenia. "
            "Rozsah overenia opisuje priložený qa-summary.json. Balík nič automaticky nepublikuje.\n")


def make_archive(target, relative_paths, extra_text):
    sources = {}
    for relative in sorted(set(relative_paths), key=lambda p: p.as_posix()):
        sources[relative.as_posix()] = safe_file(relative).read_bytes()
    manifest = {
        "version": VERSION, "baseline": "0.15.0", "packageType": "first-party UI delta",
        "responsibilityPercentPerMember": 25,
        "files": [{"file": name, "bytes": len(data), "sha256": sha(data)} for name, data in sources.items()],
        "generatedNotes": list(extra_text)
    }
    with zipfile.ZipFile(target, "x", compression=zipfile.ZIP_DEFLATED) as archive:
        for name, data in sources.items():
            archive.writestr(name, data)
        for name, text in extra_text.items():
            archive.writestr(name, text.encode("utf-8"))
        archive.writestr("MANIFEST-UI-0.15.1.json", json.dumps(manifest, ensure_ascii=False, indent=2).encode("utf-8"))
    with zipfile.ZipFile(target) as archive:
        if archive.testzip() is not None:
            raise RuntimeError("CRC validation failed: " + str(target))
        for name, data in sources.items():
            if sha(archive.read(name)) != sha(data):
                raise RuntimeError("Content validation failed: " + name)
        for name, text in extra_text.items():
            if archive.read(name) != text.encode("utf-8"):
                raise RuntimeError("Generated note validation failed: " + name)
    return {"file": str(target), "bytes": target.stat().st_size, "sha256": sha(target.read_bytes()), "entries": len(sources) + len(extra_text) + 1}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ready", action="store_true", help="Root has explicitly approved final packaging after QA.")
    args = parser.parse_args()
    if not args.ready:
        parser.error("Final packaging requires explicit --ready and a passing qa-summary.json.")
    summary = json.loads(safe_file(SUMMARY).read_text(encoding="utf-8"))
    for name in ("nativeBuildExit", "webBuildExit"):
        if type(summary.get(name)) is not int or summary[name] != 0:
            raise RuntimeError("QA gate not met: " + name)
    if summary.get("browserVerified") is not True:
        raise RuntimeError("QA gate not met: browserVerified")
    if "version" in summary and summary["version"] != VERSION:
        raise RuntimeError("QA version does not match " + VERSION)
    settings = safe_file("ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
    if not re.search(r"(?m)^\s*bundleVersion:\s*0\.15\.1\s*$", settings):
        raise RuntimeError("Project bundleVersion is not 0.15.1")
    # Project settings are first-party but must not carry platform credentials.
    for line in settings.splitlines():
        if re.search(r"(?i)(password|passwd|secret|token|api[_-]?key)\s*:", line):
            value = line.split(":", 1)[1].strip()
            if value not in ("", '""', "''", "{}", "0"):
                raise RuntimeError("Nonempty credential-like project setting; refusing export")
    common = [SUMMARY, TEAM]
    all_paths = common + [Path("ProjectSettings/ProjectSettings.asset")]
    for role in ROLES.values():
        all_paths += source_paths(role)
    # Explicit required proofs even if a future role assignment changes.
    for proof in ("browser-desktop.jpg", "browser-study-mobile.jpg", "browser-topic-mobile.jpg"):
        safe_file(EVIDENCE / proof)
    for relative in set(all_paths):
        safe_file(relative)
    destination = ROOT.parent / "NUMERION-UI-0.15.1-BALIKY"
    main_zip = ROOT.parent / "Numerion-UI-0.15.1-zmeny.zip"
    targets = {key: destination / f"Numerion-UI-0.15.1-{key}-25-percent.zip" for key in ROLES}
    for target in [main_zip, *targets.values()]:
        if target.exists():
            raise FileExistsError(target)
    destination.mkdir(exist_ok=True)
    results = []
    for key, role in ROLES.items():
        results.append(make_archive(targets[key], common + source_paths(role), {f"README-{key}.txt": readme(role)}))
    notes = {f"README-{key}.txt": readme(role) for key, role in ROLES.items()}
    notes["README-HLAVNY-BALIK.txt"] = ("NUMERION 0.15.1 UI\nZáplata existujúceho projektu 0.15.0. "
        "Obsahuje výhradne explicitne vybrané first-party zdroje UI, validačné skripty, verziu projektu a skutočné dôkazy overenia. "
        "Neobsahuje úplný projekt ani zostavenie hry. Všetky štyri časti zlúčiť do jednej pracovnej kópie; samostatné osobné ZIPy slúžia na rozdelenie kontroly a odovzdania. "
        "Paid assety, .git, prihlasovacie údaje a logy nie sú súčasťou balíka. Podiely 25 % určujú budúcu kontrolu, nie historické autorstvo.\n")
    results.append(make_archive(main_zip, all_paths, notes))
    print(json.dumps(results, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
