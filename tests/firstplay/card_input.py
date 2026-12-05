"""Use a real console and save to verify P preserves each opening prompt when the card cannot open."""
import argparse
import json
import os
from pathlib import Path
import sys
import tempfile
from unittest.mock import patch

TESTS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TESTS / "aftertide"))
from terminal import Terminal


def verify(exe):
    source = (TESTS / "m3/fixtures/crown-v1.json").read_bytes()
    with tempfile.TemporaryDirectory() as temporary:
        root = Path(temporary)
        # Occupy the card directory with a file. Every P exercises the normal
        # error recovery without starting a desktop browser during automation.
        (root / "IntoTheAbyss-FieldCards").write_text("occupied")
        for name, updates, prompt in [
            ("notice", dict(stage=0, recipient=None, chapterTwoStep=0, chapterTwoVerdict=None), "마지막 점호 수락"),
            ("archive", dict(chapterTwoStep=0, chapterTwoVerdict=None), "필적 대조"),
            ("route", {}, "빨랫줄"),
            ("consent", dict(chapterThreeStep=3, guideConsent=None), "어떤 말을 듣는 데 동의"),
        ]:
            slot = root / name
            slot.mkdir()
            state = json.loads(source)
            if name == "consent":
                state["version"] = 2
            state["world"].update(updates)
            disk = slot / "save.json"
            disk.write_text(json.dumps(state, ensure_ascii=False), encoding="utf-8")
            with patch.dict(os.environ, {"TEMP": str(root), "TMP": str(root)}):
                game = Terminal([exe, "--fast", "--mute"], slot, root / f"{name}.log.json")
            try:
                game.expect("1. 이어하기")
                game.send("1\r")
                game.expect(prompt)
                game.expect("P. 장면 카드 열기")
                before = disk.read_bytes()
                game.send("p\r")
                game.expect("장면 카드를 열 수 없습니다")
                game.expect("원래 선택으로 돌아왔습니다")
                assert disk.read_bytes() == before
                if name == "consent":
                    game.send("1\r")
                    game.expect("방금 들은 말을")
                    game.send("P\r")
                    game.expect("원래 선택으로 돌아왔습니다")
                    assert disk.read_bytes() == before
                game.send("0\r")
                if name == "notice":
                    game.expect("Enter를 누르면 돌아갑니다")
                    game.send("\r")
                game.expect("게임 종료")
                before = disk.read_bytes()
                game.send("P\r")
                game.expect("장면 카드를 열 수 없습니다")
                assert disk.read_bytes() == before
            finally:
                game.finish(True)
    print("PASS actual terminal P in opening contact, archive, waterway, consent, readback, and town; unchanged saves")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("published", type=Path)
    verify((parser.parse_args().published / "TeamRpg.exe").resolve())
