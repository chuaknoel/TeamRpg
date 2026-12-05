"""수렵꾼이 구매 전에 직업 제한을 읽고 거절 뒤 안내받은 키로 목록에 복귀한다."""
import argparse
from pathlib import Path
import re

from first_run import Walk, has_text, read, stamp, write


def sword_entry(catalog):
    # ConPTY can repaint the name and stats on separate physical lines.
    text = " ".join(catalog.split())
    entry = re.search(r"(\d+)\.\s*무딘\s*강철검\s*\|\s*공격력\s*\+3\s*\|\s*0\s*G\s*\[검투사\s*전용\]", text)
    assert entry, catalog
    return entry


def check(exe, out):
    (out / "slot").mkdir(parents=True, exist_ok=False)
    game = Walk(exe, out)
    try:
        game.begin("quick")
        disk = game.slot / "save.json"
        initial = read(disk)
        game.press("3\r", "첫 상점 방문")
        game.choose("무기 상점")
        game.choose("아이템 구매")
        catalog = game.see("구매할 아이템 번호:")
        sword = sword_entry(catalog)
        assert "낡은 짧은 활" in catalog and "K2" not in catalog
        game.press(sword[1] + "\r", "수렵꾼으로 강철검 선택")
        refusal = game.see("아무 키.*무기 목록")
        assert has_text(refusal, "다른 걸 알아보게"), refusal
        game.press(" ", "안내에 따라 목록으로 복귀")
        again = game.see("구매할 아이템 번호:")
        assert sword_entry(again)[1] == sword[1] and "낡은 짧은 활" in again
        game.press("0\r", "무기 구입 종료")
        game.choose("돌아가기")
        game.choose("나가기")
        game.choose("게임 종료")
        game.see("정말로 게임을 종료")
        game.press("1\r", "저장하고 종료")
        game.see("게임을 종료합니다")
        final = read(disk)
        for key in ("player", "inventory", "weapon", "armor"):
            assert final[key] == initial[key], key
        write(out / "result.json", dict(start=game.t.start, end=stamp(), sword=sword[0],
                                        return_input="Space", possessions_preserved=True))
    finally:
        game.finish()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("exe", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    check(args.exe.resolve(), args.output.resolve())
