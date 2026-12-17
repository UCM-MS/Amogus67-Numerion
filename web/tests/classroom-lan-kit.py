"""Run the released LAN kit offline, join two pupils and check the teacher's report."""
import argparse
import base64
import hashlib
import json
import os
from pathlib import Path
import shutil
import socket
import subprocess
import tempfile
import time
from urllib.request import Request, urlopen
from zipfile import ZipFile

parser = argparse.ArgumentParser()
parser.add_argument("archive", type=Path)
parser.add_argument("public", type=Path, help="Built public directory matching the LAN archive")
args = parser.parse_args()
with tempfile.TemporaryDirectory(prefix="numerion-kit-") as temporary:
    root = Path(temporary)
    with ZipFile(args.archive) as kit:
        kit.extractall(root)
    release = json.loads((root / "lan/release.json").read_text(encoding="utf-8"))
    cache = root / ".sites-runtime" / ("game-" + release["dataSha256"])
    for file in release["files"]:
        source = args.public / file["path"]
        assert hashlib.sha256(source.read_bytes()).hexdigest() == file["sha256"], file["path"]
        dest = cache / file["path"]
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, dest)
    # Make an accidental second download fail even on a connected developer machine.
    (root / "offline.cjs").write_text("globalThis.fetch = () => { throw Error('Unexpected download'); };", encoding="utf-8")
    with socket.socket() as reservation:
        reservation.bind(("127.0.0.1", 0))
        port = reservation.getsockname()[1]
    address = f"http://127.0.0.1:{port}"

    def post(action, data, token=None):
        headers = {"Content-Type": "application/json"}
        if token:
            headers["Authorization"] = "Bearer " + token
        request = Request(address + "/api/unity/classroom/" + action, json.dumps(data).encode(), headers)
        with urlopen(request, timeout=10) as response:
            result = json.load(response)
        assert result["ok"], result.get("message")
        return result

    env = {**os.environ, "PORT": str(port), "HOST": "127.0.0.1", "NUMERION_STATE_DIR": str(root / ".sites-runtime")}
    with (root / "server.log").open("w+", encoding="utf-8") as log:
        server = subprocess.Popen(["node", "--require", "./offline.cjs", "lan/start.mjs"], cwd=root, env=env, stdout=log, stderr=log)
        try:
            for wait in range(100):
                if server.poll() is not None:
                    log.seek(0)
                    raise RuntimeError(log.read())
                try:
                    with urlopen(address + "/ucitel.html", timeout=1) as index:
                        assert 'id="launch-class"' in index.read().decode()
                    break
                except OSError:
                    time.sleep(0.05)
            else:
                raise RuntimeError("LAN kit did not start")
            for url in ["/", "/lan.html", "/classroom/editor.js", "/classroom/pack.js", "/classroom/live.js",
                        "/classroom/editor.css", "/unity/Build/data-manifest.json"]:
                with urlopen(address + url) as response:
                    assert response.status == 200
            with urlopen(address + "/classroom/predlohy.json") as response:
                book = json.load(response)[1]
            book["lessons"][0]["Explanation"] += " učivo" * 42_000
            book["test"]["QuestionIds"] = [q["Id"] for q in book["questions"][:6]]
            book["test"]["Answers"] = [-1] * 6
            # Use exactly the same validator and ZIP writer as the editor served by this kit.
            material = subprocess.run(
                ["node", "--input-type=module", "-e",
                 "import {readFileSync} from 'node:fs';import {encode,toBase64} from './public/classroom/pack.js';"
                 "process.stdout.write(toBase64(encode(JSON.parse(readFileSync(0,'utf8')))));"],
                cwd=root, input=json.dumps(book).encode(), capture_output=True, check=True
            ).stdout.decode()
            assert len(material) > 196608
            teacher = post("create", {"archive":material})
            code = teacher["code"]
            pupils = [post("join", {"code":code, "alias":alias}) for alias in ["Ela", "Marek"]]
            for pupil in pupils:
                assert pupil["archive"] == material
                assert pupil["fingerprint"] == hashlib.sha256(base64.b64decode(material)).hexdigest()[:16]
            assert pupils[0]["pupilToken"] != pupils[1]["pupilToken"]
            right = [q["CorrectOption"] for q in book["questions"][:6]]
            for participant, count in zip(pupils, [6, 2]):
                answers = right[:count]
                if count == 6:
                    answers[3] = (answers[3] + 1) % 4
                result = post("progress", {"code":code, "questionIds":participant["questionIds"], "answers":answers}, participant["pupilToken"])
                assert result["answered"] == count
            report = post("dashboard", {"code":code}, teacher["teacherToken"])
            students = {p["alias"]: p for p in report["pupils"]}
            assert len(students) == 2
            assert students["Ela"]["correct"] == 5 and students["Ela"]["finished"]
            assert students["Marek"]["answered"] == 2 and not students["Marek"]["finished"]
            assert students["Ela"]["mistakes"][0]["explanation"] == book["questions"][3]["Explanation"]
            assert report["difficulties"][0]["questionId"] == book["questions"][3]["Id"]
            assert post("close", {"code":code}, teacher["teacherToken"])["closed"]
            print(f"{release['version']}: offline LAN kit passed - workbook delivery, 2 pupils, 5/6 score, 2/6 partial, misconception and teacher close")
        finally:
            server.terminate()
            server.wait(timeout=10)
