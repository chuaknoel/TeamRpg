"""플레이어에게 전달할 ZIP을 새 디렉터리에 풀어 내용물과 실제 Windows 플레이를 검사한다."""
import argparse
from hashlib import sha256
import json
import os
from pathlib import Path
import subprocess
import sys
from zipfile import ZipFile


TESTS = Path(__file__).resolve().parent
CONTENT = TESTS.parent / "Content"


def audit(player):
    files = [p for p in player.rglob("*") if p.is_file()]
    source_names = {p.name.casefold() for p in CONTENT.rglob("*") if p.suffix in (".json", ".html")}
    blocked = {".cs", ".csproj", ".sln", ".pdb", ".map", ".zip", ".py", ".ps1"}
    for path in files:
        assert path.suffix.lower() not in blocked and path.name.lower() not in source_names, path
        assert path.name.casefold() not in (".gitattributes", ".gitignore", "mapping.txt", "obfuscar.xml",
                                            "windowsplayer.obfuscar.xml", "highnoon.mp3", "armytiger.wav"), path
    for asset in (CONTENT / "media").rglob("*"):
        if asset.is_file() and not asset.name.startswith("."):
            actual = (player / "Content" / asset.relative_to(CONTENT)).read_bytes()
            assert actual == asset.read_bytes() and not actual.startswith(b"version https://git-lfs"), asset
    code = (player / "TeamRpg.dll").read_bytes()
    clue = json.loads((CONTENT / "chapter2.ko.json").read_bytes())["archive"]["clue"]
    assert all(clue.encode(enc) not in code for enc in ("utf-8", "utf-16le"))
    for path in (b"season/ch26.ko.json", b"residents/17-road.ko.json", b"presentation/field-card.html"):
        assert path not in code, f"내장 원고의 파일 목록 노출: {path!r}"
    for name in ("UseSpecialAction", "WeaponSell", "haberdasherySell"):
        assert name.encode() + b"\0" not in code, f"출시 DLL에 원래 비공개 메서드명이 남았습니다: {name}"
    runtime = player / "Runtime" / "dotnet.exe"
    framework = json.loads((player / "TeamRpg.runtimeconfig.json").read_bytes())["runtimeOptions"]["framework"]
    assert framework["name"] == "Microsoft.NETCore.App" and framework["version"].startswith("10."), framework
    installed = subprocess.check_output([str(runtime), "--list-runtimes"], timeout=15)
    assert f"Microsoft.NETCore.App {framework['version']} [".encode("ascii") in installed, installed
    licenses = list((player / "Licenses").rglob("*.txt")) + list(runtime.parent.glob("*.txt"))
    notices = "\n".join(f.read_text(encoding="utf-8-sig", errors="replace") for f in licenses)
    assert "Mark Heath" in notices and "Microsoft" in notices, "NAudio/.NET 고지 확인 필요"


def run(archive, out):
    out.mkdir(parents=True, exist_ok=False)
    player = out / "한글 경로 Windows Player"
    with ZipFile(archive) as package:
        package.extractall(player)
    audit(player)
    env = dict(os.environ, TEAMRPG_SAVE_DIR=str(out / "launcher-slot"), PYTHONUTF8="1", PYTHONIOENCODING="utf-8")
    # BAT 실행과 인자 전달을 실제 플레이어의 작업 디렉터리 밖에서도 검사한다.
    card = out / "현장 카드.html"
    source = TESTS / "finale/fixtures/pier.json"
    before = source.read_bytes()
    launcher_env = {key: value for key, value in env.items() if not key.startswith("DOTNET_")}
    launcher_env["PATH"] = str(Path(os.environ["SystemRoot"]) / "System32")
    subprocess.run([str(player / "Play.bat"), "--field-card", str(source), str(card)],
                   cwd=out, env=launcher_env, check=True, timeout=30)
    assert card.is_file() and "나루" in card.read_text(encoding="utf-8") and source.read_bytes() == before
    exe = player / "TeamRpg.exe"
    env.update(DOTNET_ROOT=str(player / "Runtime"), DOTNET_ROOT_X64=str(player / "Runtime"))
    cases = [("firstplay/first_run.py", "first", [])]
    cases.extend(("finale/campaign.py", route, [route]) for route in ("pier", "raft", "pass"))
    for script, name, args in cases:
        subprocess.run([sys.executable, str(TESTS / script), str(exe), str(out / name),
                        *args, "--reference-content", str(CONTENT)], cwd=out, env=env, check=True, timeout=240)
    audit(player)
    print(f"검증한 ZIP SHA-256 {sha256(archive.read_bytes()).hexdigest()}", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    run(args.archive.resolve(), args.output.resolve())
