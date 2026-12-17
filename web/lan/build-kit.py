"""Package only the classroom server, its pinned WebSocket dependency and small web entries."""
import argparse
import hashlib
import json
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

parser = argparse.ArgumentParser()
parser.add_argument("--public", type=Path, help="Final staged website public directory")
parser.add_argument("--output", type=Path)
args = parser.parse_args()
web = Path(__file__).resolve().parents[1]
public = (args.public or web / "public").resolve()
output = args.output or web / "public" / "numerion-lan.zip"
version = json.loads((public / "numerion-release.json").read_text(encoding="utf-8-sig"))
manifest_path = "unity/Build/data-manifest.json"
manifest = json.loads((public / manifest_path).read_text(encoding="utf-8-sig"))
assert manifest["sha256"] == version["dataSha256"]
files = []
for name in ["WebGL.loader.js", "WebGL.framework.js.unityweb", "WebGL.wasm.unityweb", *[p["file"] for p in manifest["parts"]]]:
    rel = "unity/Build/" + name
    data = (public / rel).read_bytes()
    files.append(dict(path=rel, bytes=len(data), sha256=hashlib.sha256(data).hexdigest()))
dependency = (web / "lan/node_modules/ws").resolve(strict=True)
output.parent.mkdir(parents=True, exist_ok=True)
with ZipFile(output, "w", compression=ZIP_DEFLATED) as archive:
    def add(file, dest=None):
        archive.write(file, dest or file.relative_to(web).as_posix())
    for rel in ["serve.mjs", "lan/relay.mjs", "lan/start.mjs", "lan/package.json",
                "tests/d1-adapter.mjs", "public/academy-engine.js", "drizzle/meta/_journal.json",
                "realtime/ticket.mjs", "realtime/room.mjs"]:
        add(web / rel)
    for pattern in ["drizzle/*.sql", "worker/*.mjs"]:
        for file in sorted(web.glob(pattern)):
            add(file)
    archive.writestr("package.json", json.dumps(dict(private=True,type="module")))
    for file in sorted(dependency.rglob("*")):
        if file.is_file():
            add(file, "lan/node_modules/ws/" + file.relative_to(dependency).as_posix())
    for rel in ["unity/index.html", "unity-data.js", manifest_path, "numerion-release.json"]:
        add(public / rel, "public/" + rel)
    for rel in ["favicon.svg", "lan.html", "ucitel.html"]:
        source = public / rel if (public / rel).is_file() else web / "public" / rel
        if source.exists():
            add(source, "public/" + rel)
    for name in ["classroom"]:
        directory = public / name if (public / name).is_dir() else web / "public" / name
        for file in sorted(directory.rglob("*")):
            if file.is_file():
                add(file, "public/" + name + "/" + file.relative_to(directory).as_posix())
    add(web / "lan/Spustit-LAN.cmd", "Spustit-LAN.cmd")
    add(web / "lan/README.md", "README.md")
    archive.writestr("lan/release.json", json.dumps(dict(version=version["version"], dataSha256=manifest["sha256"], files=files)))
with ZipFile(output) as ready:
    assert ready.testzip() is None and "lan/node_modules/ws/LICENSE" in ready.namelist()
    assert ready.read("public/favicon.svg").lstrip().startswith(b"<svg")
    assert {"worker/classroom.mjs", "public/ucitel.html", "public/classroom/live.js",
            "public/classroom/editor.js", "public/classroom/pack.js", "public/classroom/predlohy.json"} <= set(ready.namelist())
print(f'{version["version"]}: {output} ({output.stat().st_size} B)')
