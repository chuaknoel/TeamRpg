"""Check that the original six-entry secret ending still works after the main ending on Windows."""
import argparse
import json
import re
import sys
import tempfile
from pathlib import Path

tests = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(tests / "aftertide"))
from terminal import Terminal


def exercise(executable, evidence, defaults=False):
    fixture = json.loads((tests / "finale/fixtures/pier.json").read_bytes())
    season = fixture["world"]["season"]
    for chapter in range(21, 27):
        cases = json.loads((tests / f"season/paths/ch{chapter}.json").read_bytes())
        case = next(route for route in cases if route["role"] == "crown")
        season["facts"].update(case["expected"])
    season.update(chapter=26, node="done")
    fixture["world"]["secretCodeCount"] = 0

    with tempfile.TemporaryDirectory(prefix="teamrpg-secret-") as temp:
        slot = Path(temp)
        saved = slot / "save.json"
        saved.write_text(json.dumps(fixture, ensure_ascii=False), encoding="utf-8")
        options = [] if defaults else ["--fast", "--mute"]
        if not defaults:
            (slot / "preferences.json").write_text('{"Scroll":true,"Plain":true}', encoding="utf-8")
        game = Terminal([executable, *options], slot, evidence, columns=120, rows=40)
        try:
            game.expect("1. 이어하기")
            game.send("1\r")
            game.expect("E. 결말과 크레디트 다시 보기")
            game.send("e\r")
            text = game.expect("Enter. 정착지로 돌아가기")
            assert "[본편 결말 · 물잔을 놓을 자리]" in text and "[크레디트]" in text
            game.send("\r")
            for i in range(6):
                game.expect("E. 결말과 크레디트 다시 보기")
                game.send("666\r", f"비밀 입력 {i + 1}")
                if i < 5:
                    game.expect("계속하려면 아무 키나")
                    game.send("x")
            game.expect(re.escape("[Y/N]"))
            game.send("y")
            game.expect(re.escape("석양이 진다……."), timeout=30)
            game.send("x")
            game.expect("게임이 종료되었습니다")
        finally:
            game.finish()
        after = json.loads(saved.read_bytes())
        assert after["world"]["season"] == season
        assert after["world"]["guideConsent"] == fixture["world"]["guideConsent"]
        assert after["world"]["requests"] == fixture["world"]["requests"]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("executable", type=Path)
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--defaults", action="store_true", help="use ordinary startup and a new preferences profile")
    args = parser.parse_args()
    exercise(args.executable.resolve(), args.evidence.resolve(), args.defaults)
    print("PASS · 정착지 E 이후 여섯 번의 666, 기존 비밀 엔딩, 본편 기록 보존")
