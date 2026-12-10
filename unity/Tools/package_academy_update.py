"""Prepare the verified Numerion 0.21.0 source delta and four 25% responsibility packages."""

import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import tempfile
import zipfile


ROOT = Path(__file__).resolve().parents[1]
WEB = ROOT.parent / "lumen"
VERSION = "0.21.0"
BASELINE = "0.20.0"
BASE_TAG = f"v{BASELINE}-numerion"
EVIDENCE = f"docs/OVERENIE_{VERSION}"
QA = f"{EVIDENCE}/qa-summary.json"
HANDOFF = f"{EVIDENCE}/TIM-25.txt"
WORKER_PATCH = f"{EVIDENCE}/Peter_Balaz-web-worker.patch"
WORKER_FILES = ("worker/unity-online.mjs", "tests/unity-online.test.mjs")
SETTINGS = "ProjectSettings/ProjectSettings.asset"
PACKAGE_TOOL = "Tools/package_academy_update.py"
IGNORED = {
    "Assets/HDRPDefaultResources/HDRenderPipelineGlobalSettings.asset",
    "Assets/Lumen/Generated/Academy.unity",
}

ROLES = {
    "Ivan_Beneda": ("Ivan Beneda", "Pravidlá denníka, šatník a ročníky", {
        "Assets/Lumen/Core/LearningService.cs", "Assets/Lumen/Core/WardrobeCatalog.cs",
        "Assets/Lumen/Editor/PersistenceValidation.cs", "Assets/Lumen/Editor/WardrobeValidation.cs",
        "Assets/Lumen/Runtime/LumenGame.cs", "Assets/Lumen/Runtime/LumenGame.Study.cs",
        "Assets/Lumen/Runtime/LumenGame.Wardrobe.cs", "Tests/CoreHarness/Program.cs",
    }),
    "Peter_Balaz": ("Peter Baláž", "Zdieľaný profil, synchronizácia a zostavenia", {
        "Assets/Lumen/Editor/LumenProjectBuilder.cs", "Assets/Lumen/Networking/NetworkAppearance.cs",
        "Assets/Lumen/Networking/Tests/EditMode/NetworkValidationTests.cs",
        "Assets/Lumen/Runtime/LumenGame.Shared.cs", "Assets/Lumen/Runtime/SharedOnlineSmokeCheck.cs",
        "Tools/WebPort/LumenWebBuilder.cs", "Tools/export_web_project.py", PACKAGE_TOOL,
    }),
    "Aleksandra_Talyzina": ("Aleksandra Talyzina", "3D modely, svet a animácie", {
        "Assets/Lumen/Editor/AvatarCraftValidation.cs", "Assets/Lumen/Editor/WildlifeValidation.cs",
        "Assets/Lumen/Graphics/GraphicsController.cs", "Assets/Lumen/World/AcademyWorld.Atmosphere.cs",
        "Assets/Lumen/World/AcademyWorld.Expeditions.cs", "Assets/Lumen/World/AcademyWorld.Wildlife.cs",
        "Assets/Lumen/World/AcademyWorld.cs", "Assets/Lumen/World/AvatarCraftDetails.cs",
        "Assets/Lumen/World/AvatarFactory.cs", "Assets/Lumen/World/AvatarVisual.Wardrobe.cs",
        "Assets/Lumen/World/CampusAtmosphere.cs", "Tools/WebPort/GraphicsController.cs",
    }),
    "Alexander_Brezina": ("Alexander Brezina", "Mobilný editor, rozhranie učenia a mapa", {
        "Assets/Lumen/Editor/ProfileValidation.cs", "Assets/Lumen/Editor/SimpleUiValidation.cs",
        "Assets/Lumen/Runtime/LumenCharacterPreview.cs", "Assets/Lumen/Runtime/LumenHud.Map.cs",
        "Assets/Lumen/Runtime/LumenHud.Profile.cs", "Assets/Lumen/Runtime/LumenHud.Study.cs",
        "Assets/Lumen/Runtime/LumenHud.cs", "Tools/WebPort/index.html",
    }),
}


def git(repo, *args, patch=None):
    result = subprocess.run(["git", "-C", str(repo), *args], input=patch,
                            stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if result.returncode:
        raise RuntimeError(result.stderr.decode("utf-8", errors="replace").strip())
    return result.stdout


def names(data):
    return set(data.decode("utf-8").rstrip("\0").split("\0")) - {""}


def read_source(relative):
    path = (ROOT / relative).resolve()
    path.relative_to(ROOT)
    return path.read_bytes()


def collect():
    changes = names(git(ROOT, "diff", "--name-only", "--no-renames", "-z", BASE_TAG, "--"))
    changes |= names(git(ROOT, "ls-files", "--others", "--exclude-standard", "-z"))
    common = {QA, HANDOFF}
    main_only = {SETTINGS}
    for path in ("README.md", f"docs/NUMERION-{VERSION}.md"):
        if path in changes:
            common.add(path)
    owners = {path: key for key, (_, _, paths) in ROLES.items() for path in paths}
    if len(owners) != sum(len(paths) for _, _, paths in ROLES.values()):
        raise ValueError("A source path was assigned to multiple roles.")
    groups = {key: set() for key in ROLES}
    for path in sorted(changes - common - main_only - IGNORED):
        if path.startswith("docs/OVERENIE_"):
            continue
        owner = owners.get(path.removesuffix(".meta"))
        if owner is None:
            raise ValueError(f"Assign changed file before packaging: {path}")
        groups[owner].add(path)
        if path.startswith("Assets/") and path.endswith(".cs"):
            groups[owner].add(path + ".meta")

    worker_delta = names(git(WEB, "diff", "--name-only", "-z", BASE_TAG, "--", *WORKER_FILES))
    if worker_delta != set(WORKER_FILES):
        raise ValueError("The v0.21 worker patch must contain both allowlisted changes.")
    patch = git(WEB, "diff", "--binary", "--no-color", "--no-ext-diff", BASE_TAG, "--", *WORKER_FILES)
    git(WEB, "apply", "--check", "--reverse", "-", patch=patch)
    groups["Peter_Balaz"].add(WORKER_PATCH)
    for key, group in groups.items():
        if not group:
            raise ValueError(f"Missing release scope for {key}")
    return common, main_only, groups, patch


def require_verified(payloads):
    qa = json.loads(payloads[QA].decode("utf-8-sig"))
    if (qa.get("version") != VERSION or qa.get("browserVerified") is not True
            or any(type(qa.get(key)) is not int or qa[key] != 0 for key in ("nativeBuildExit", "webBuildExit"))):
        raise ValueError("Record actual Windows, WebGL and browser checks in the QA summary first.")
    settings = payloads[SETTINGS].decode("utf-8-sig")
    if not re.search(r"(?m)^\s*bundleVersion:\s*" + re.escape(VERSION) + r"\s*$", settings):
        raise ValueError("Wrong Unity project version.")
    for line in settings.splitlines():
        if re.search(r"(?i)(password|passwd|secret|token|api[_-]?key)\s*:", line):
            if line.split(":", 1)[1].strip() not in ("", '""', "''", "{}", "0"):
                raise ValueError("Credential-like value in Unity settings.")


def digest(data):
    return hashlib.sha256(data).hexdigest()


def role_note(key, paths):
    name, scope, _ = ROLES[key]
    files = "\n".join(f"- {path}" for path in sorted(paths))
    return (f"Numerion {VERSION} · {name} · 25 %\n{scope}\n\n"
            f"Postup prevzatia a kontrola úlohy sú v {HANDOFF}.\n"
            f"Rozsah vykonaných testov je v {QA}.\n"
            "Zlúč všetky štyri časti so základom 0.20.0. Zachovaj Unity .meta.\n"
            "Meno označuje zodpovednosť za ďalšie odovzdanie. Pri commite uveď vlastnú vykonanú prácu.\n\n"
            f"Súbory tejto časti\n{files}\n").encode("utf-8")


def archive(target, payloads, notes):
    manifest = {
        "version": VERSION, "baseline": BASELINE, "responsibilityPercentPerMember": 25,
        "packageType": "first-party game delta",
        "files": [{"file": path, "bytes": len(data), "sha256": digest(data)}
                  for path, data in sorted(payloads.items())],
        "generatedNotes": sorted(notes),
    }
    entries = payloads | notes | {f"MANIFEST-{VERSION}.json": json_bytes(manifest)}
    with zipfile.ZipFile(target, "x", compression=zipfile.ZIP_DEFLATED) as output:
        for path, data in sorted(entries.items()):
            output.writestr(path, data)
    with zipfile.ZipFile(target) as output:
        if output.testzip() or set(output.namelist()) != set(entries):
            raise RuntimeError(f"Invalid ZIP contents: {target.name}")
        for path, data in entries.items():
            if digest(output.read(path)) != digest(data):
                raise RuntimeError(f"ZIP digest mismatch: {path}")
    content = target.read_bytes()
    return {"file": target.name, "bytes": len(content), "sha256": digest(content)}


def json_bytes(data):
    return (json.dumps(data, ensure_ascii=False, indent=2) + "\n").encode("utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--dry-run", action="store_true", help="Show the assigned paths without writing files.")
    mode.add_argument("--ready", action="store_true", help="Package the verified source snapshot locally.")
    args = parser.parse_args()
    common, main_only, groups, patch = collect()
    sources = (common | main_only | set().union(*groups.values())) - {WORKER_PATCH}
    if args.dry_run:
        for path in sources - {QA}:
            read_source(path)
        print(json.dumps({"roles": {key: sorted(paths) for key, paths in groups.items()},
                          "shared": sorted(common), "completeDeltaOnly": sorted(main_only)}, indent=2))
        return

    payloads = {path: read_source(path) for path in sources} | {WORKER_PATCH: patch}
    require_verified(payloads)
    destination = ROOT.parent / f"NUMERION-{VERSION}-BALIKY"
    if destination.exists():
        raise FileExistsError(destination)
    notes = {key: (f"README-{key}.txt", role_note(key, paths)) for key, paths in groups.items()}
    with tempfile.TemporaryDirectory(prefix=".numerion-package-", dir=ROOT.parent) as temporary:
        staging = Path(temporary) / destination.name
        staging.mkdir()
        results = []
        for key, paths in groups.items():
            target = staging / f"Numerion-{VERSION}-{key}-25-percent.zip"
            name, note = notes[key]
            results.append(archive(target, {path: payloads[path] for path in common | paths}, {name: note}))
        results.append(archive(staging / f"Numerion-{VERSION}-zmeny.zip", payloads, dict(notes.values())))
        manifest = {"version": VERSION, "baseline": BASELINE, "responsibilityPercentPerMember": 25,
                    "unityBaseline": git(ROOT, "rev-parse", BASE_TAG).decode().strip(),
                    "workerBaseline": git(WEB, "rev-parse", BASE_TAG).decode().strip(), "archives": results}
        (staging / "package-manifest.json").write_bytes(json_bytes(manifest))
        staging.rename(destination)
    print(destination)


if __name__ == "__main__":
    main()
