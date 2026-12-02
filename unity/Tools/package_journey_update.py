"""Verified first-party Numerion 0.17.0 delta and four responsibility/review packages."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION, BASELINE = "0.17.0", "0.16.0"
EVIDENCE = Path("docs/OVERENIE_0.17.0")
ROLES = {'Ivan_Beneda': ('Ivan Beneda',
                 'Cesta poznania a matematické súboje',
                 ['Assets/Lumen/Core/OfflineJourneyRules.cs',
                  'Assets/Lumen/Runtime/LumenGame.Shared.cs',
                  'Tools/BattleHarness/Program.cs'],
                 ['browser-journey.jpg', 'browser-journey-clear.jpg'],
                 'Overiť poradie šiestich výziev, dve správne odpovede/výhru, uloženie a prvý bonus; prejsť '
                 'všetky ročníky so základnými petmi.'),
 'Peter_Balaz': ('Peter Baláž',
                 'Integrácia PC/web a overenie',
                 ['Assets/Lumen/Editor/OfflineJourneyValidation.cs',
                  'Assets/Lumen/Editor/EmoteExperienceValidation.cs',
                  'Assets/Lumen/Editor/LumenProjectBuilder.cs',
                  'Assets/Lumen/Editor/MobileExperienceValidation.cs',
                  'Tools/WebPort/LumenWebBuilder.cs',
                  'Tools/WebPort/index.html',
                  'Tools/package_journey_update.py'],
                 [],
                 'Zlúčiť všetky časti, zopakovať zostavenia a relevantné kontroly; preveriť uloženie, '
                 'mobilné vstupy a nové gestá v spoločnej miestnosti.'),
 'Aleksandra_Talyzina': ('Aleksandra Talyzina',
                         'Modely petov, postavy a stromy',
                         ['Assets/Lumen/World/CompanionCraftDetails.cs',
                          'Assets/Lumen/World/CompanionModels.cs',
                          'Assets/Lumen/World/CompanionModelMotion.cs',
                          'Assets/Lumen/World/AvatarFactory.cs',
                          'Assets/Lumen/World/AvatarVisual.Emotes.cs',
                          'Assets/Lumen/World/AcademyWorld.cs',
                          'Assets/Lumen/World/AcademyWorld.Canopies.cs',
                          'Assets/Lumen/Editor/PetAnimationValidation.cs',
                          'Assets/Lumen/Editor/CompanionLifeValidation.cs'],
                         [],
                         'Posúdiť mimiku a detaily desiatich petov, labky pri prikrčení, šesť pôvodných gest '
                         'a koruny stromov; zaznamenať len skutočne vykonaný review/vlastné úpravy.'),
 'Alexander_Brezina': ('Alexander Brezina',
                       'Súbojové efekty, zvuky a mobilné UI',
                       ['Assets/Lumen/Runtime/LumenBattlePresentation.cs',
                        'Assets/Lumen/Runtime/LumenBattleEffects.cs',
                        'Assets/Lumen/Runtime/BattlePresentationTracker.cs',
                        'Assets/Lumen/Runtime/AcademyAudio.Soundscape.cs',
                        'Assets/Lumen/Runtime/AcademyAudio.cs',
                        'Assets/Lumen/Runtime/LumenGame.Chat.cs',
                        'Assets/Lumen/Runtime/LumenGame.cs',
                        'Assets/Lumen/Runtime/LumenHud.Battle.cs',
                        'Assets/Lumen/Runtime/LumenHud.Emotes.cs',
                        'Assets/Lumen/Runtime/LumenHud.cs',
                        'Assets/Lumen/Runtime/LumenHud.Mobile.cs',
                        'Assets/Lumen/Editor/BattleEffectsValidation.cs',
                        'Assets/Lumen/Editor/BattlePresentationValidation.cs',
                        'Tools/generate_emote_audio.py',
                        'Assets/Lumen/Resources/Audio/emote-wave.wav',
                        'Assets/Lumen/Resources/Audio/emote-cheer.wav',
                        'Assets/Lumen/Resources/Audio/emote-heart.wav',
                        'Assets/Lumen/Resources/Audio/emote-laugh.wav',
                        'Assets/Lumen/Resources/Audio/emote-think.wav',
                        'Assets/Lumen/Resources/Audio/emote-gg.wav'],
                       ['browser-emotes-mobile.jpg', 'browser-battle-0.17.jpg'],
                       'Prehrať tri štýly útokov a štít, skontrolovať časovanie/HP, vypočúvať šesť '
                       'originálnych zvukov, skúsiť pohyb po gestách a ovládanie/scroll na reálnom '
                       'telefóne.')}


def source(relative):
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
    return selected + [EVIDENCE / p for p in role[3]]


def note(role):
    return (f"NUMERION {VERSION} — {role[0]}\nOblasť: {role[1]}\nPodiel zodpovednosti za kontrolu a ďalšie odovzdanie: 25 %.\n\n"
            f"ÚLOHA PRI PREVZATÍ\n{role[4]}\n\n"
            f"Záplata existujúceho projektu {BASELINE}; nie samostatný projekt ani zostavenie hry. "
            "Všetky štyri časti treba zlúčiť do pracovnej kópie a zachovať Unity .meta. "
            "ProjectSettings a spoločný záznam overenia sú v hlavnom balíku. Pôvodné zálohy nenahrádzať.\n\n"
            "Pripravené s asistenciou Codexu. Mená určujú zodpovednosť za ďalšiu kontrolu a odovzdanie, "
            "nie tvrdenie o samostatnom autorstve, minulých hodinách alebo hotových ľudských commitoch. "
            "Každý uvedie len skutočne vykonanú prácu. Balík nič automaticky nepublikuje.\n")


def archive(target, selected, notes):
    files = {p.as_posix(): source(p).read_bytes() for p in sorted(set(selected), key=lambda p: p.as_posix())}
    manifest = {"version": VERSION, "baseline": BASELINE, "packageType": "first-party game delta", "responsibilityPercentPerMember": 25,
                "files": [{"file": p, "bytes": len(b), "sha256": digest(b)} for p, b in files.items()]}
    files.update({p: text.encode("utf-8") for p, text in notes.items()})
    files["MANIFEST-0.17.0.json"] = json.dumps(manifest, ensure_ascii=False, indent=2).encode("utf-8")
    with zipfile.ZipFile(target, "x", zipfile.ZIP_DEFLATED) as out:
        for p, data in files.items(): out.writestr(p, data)
    with zipfile.ZipFile(target) as check:
        if check.testzip() is not None: raise RuntimeError("ZIP CRC failed")
        for p, data in files.items():
            if digest(check.read(p)) != digest(data): raise RuntimeError("ZIP content mismatch: " + p)
    return {"file": str(target), "bytes": target.stat().st_size, "sha256": digest(target.read_bytes()), "entries": len(files)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ready", action="store_true")
    if not parser.parse_args().ready: parser.error("Requires --ready after actual build and browser QA.")
    summary = json.loads(source(EVIDENCE / "qa-summary.json").read_text(encoding="utf-8"))
    if summary.get("version") != VERSION or any(type(summary.get(key)) is not int or summary[key] != 0 for key in ("nativeBuildExit", "webBuildExit")) or summary.get("browserVerified") is not True:
        raise RuntimeError("QA gate not met")
    settings = source("ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
    if not re.search(r"(?m)^\s*bundleVersion:\s*0\.17\.0\s*$", settings): raise RuntimeError("Wrong project version")
    for line in settings.splitlines():
        if re.search(r"(?i)(password|passwd|secret|token|api[_-]?key)\s*:", line) and line.split(":", 1)[1].strip() not in ("", '""', "''", "{}", "0"):
            raise RuntimeError("Credential-like setting; refusing export")
    common = [EVIDENCE / "qa-summary.json", EVIDENCE / "TIM-25.txt", Path("docs/NUMERION-0.17.0.md")]
    all_paths = common + [Path("ProjectSettings/ProjectSettings.asset")]
    for role in ROLES.values(): all_paths += paths(role)
    for p in set(all_paths): source(p)
    destination = ROOT.parent / "NUMERION-0.17.0-BALIKY"
    targets = {key: destination / f"Numerion-0.17.0-{key}-25-percent.zip" for key in ROLES}
    main_zip = ROOT.parent / "Numerion-0.17.0-zmeny.zip"
    for target in [main_zip, *targets.values()]:
        if target.exists(): raise FileExistsError(target)
    destination.mkdir(exist_ok=True)
    result = [archive(targets[key], common + paths(role), {f"README-{key}.txt": note(role)}) for key, role in ROLES.items()]
    result.append(archive(main_zip, all_paths, {f"README-{key}.txt": note(role) for key, role in ROLES.items()}))
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__": main()
