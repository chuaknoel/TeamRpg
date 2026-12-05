"""Play an ordinary, first-time session in the shipped Windows console with its default preferences."""
import argparse
import json
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "aftertide"))
from terminal import Terminal


def run(exe, evidence, full, direct):
    evidence.mkdir(parents=True, exist_ok=False)
    profile = evidence / "profile"
    game = Terminal([exe], profile, evidence / "terminal.json", columns=105, rows=38)
    clock = time.perf_counter()
    samples = {}

    def take(label, pattern, reply=None, timeout=40):
        nonlocal clock
        text = game.expect(pattern, timeout)
        now = time.perf_counter()
        samples[label] = round(now - clock, 3)
        print(label, samples[label], flush=True)
        clock = now
        if reply is not None:
            game.send(reply, label)
        return text

    try:
        take("title", "2. 새 게임", "2\r")
        take("name", "이름을 입력", "첫원정\r")
        take("job", "직업을 선택하세요", "1\r")
        take("prologue choice", "칙서 요약", "\r" if full else "q")
        if full:
            for page in range(6):
                take(f"unread page {page + 1}", "계속하려면 아무 키나", "x")
        first = take("town", "14. 지나온 장 회고", "12\r")
        if direct:
            assert "12. 첫 의뢰 받으러 가기" in first
            assert "7. 제2장" not in first and "9. 제3장" not in first
        take("first contact", "0. 지금은 떠난다", "1\r")
        take("accept", "Enter를 누르면", "\r")
        take("town after acceptance", "14. 지나온 장 회고", "12\r")
        take("ledger", "1. 귀환 장부를 펼친다", "1\r")
        take("read ledger", "Enter를 누르면", "\r")
        take("town before battle", "14. 지나온 장 회고", "12\r")
        take("dungeon", "1. 쉬운 던전 조사를 시작한다", "1\r")
        start = time.perf_counter()
        for turn in range(90):
            screen = game.expect("공격할 몬스터를 선택|특수행동|계속하려면 아무 키|현장을 조사해 관측패|패배했습니다", 30)
            if "현장을 조사해 관측패" in screen: break
            if "패배했습니다" in screen: raise AssertionError("전투 패배")
            if "공격할 몬스터를 선택" in screen: game.send("\r", "첫 생존 표적")
            elif "특수행동" in screen: game.send("1\r", "기본 공격")
            else: game.send("x", "전투 표기 확인")
        else: raise AssertionError("90개 입력 안에 전투 종료 안 됨")
        samples["battle"] = round(time.perf_counter() - start, 3)
        samples["battle inputs"] = turn
        game.send("1\r", "조사 선택")
        take("tag", "Enter를 누르면", "\r")
        take("town before report", "14. 지나온 장 회고", "12\r")
        take("choose report", "가족에게 먼저", "1\r")
        take("confirm report", "이 보고처로 확정", "1\r")
        take("report", "Enter를 누르면", "\r")
        take("unlock second", "14. 지나온 장 회고", "12\r")
        for label, answer in [("archive","2"),("canal","3"),("verdict","1"),("confirm verdict","1"),("notice","2")]:
            take(label, "선택:", answer + "\r")
        if direct:
            take("unlock third", "Enter. 다음 장 · 제3장", "\r")
        else:
            take("finish second", "선택:", "0\r")
            take("unlock third", "14. 지나온 장 회고", "12\r")
        for label, answer in [("sidepath","2"),("signal","2"),("rescue","1"),("ask","1"),("readback","1")]:
            take(label, "선택:", answer + "\r")
        if direct:
            take("unlock fourth", "Enter. 다음 장 · 제4장", "\r")
        else:
            take("finish third", "선택:", "0\r")
            take("unlock fourth", "14. 지나온 장 회고", "12\r")
        take("chapter four", "0. 정착지로 돌아가기", "1\r")
        take("chapter four field", "0. 정착지로 돌아가기", "0\r")
        take("fourth to town", "14. 지나온 장 회고")
        world = json.loads((profile / "save.json").read_bytes())["world"]
        assert world["chapterTwoStep"] == 4 and world["chapterThreeStep"] == 4
        assert world["guideConsent"] == "public" and world["season"]["chapter"] == 4
        game.finish(force=True)
        game = Terminal([exe], profile, evidence / "resume.json", columns=105, rows=38)
        take("resume title", "1. 이어하기", "1\r")
        resumed = take("resume at field", "0. 정착지로 돌아가기")
        assert "지난 기록 ·" in resumed and "지금 할 일 ·" in resumed
        assert json.loads((profile / "save.json").read_bytes())["world"] == world
    finally:
        game.finish(force=True)
        (evidence / "timings.json").write_text(json.dumps(samples, indent=2), encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("exe", type=Path)
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--full-prologue", action="store_true")
    parser.add_argument("--direct", action="store_true", help="use Enter on the new chapter-completion screens")
    args = parser.parse_args()
    run(args.exe.resolve(), args.evidence.resolve(), args.full_prologue, args.direct)
