"""Exercise opening field cards and mid-journey media against the published game."""
import argparse
from copy import deepcopy
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

TESTS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TESTS / "finale"))
from field_card import Card, digest, file_target, load


def verify(published):
    fixtures = [TESTS / "m3/fixtures" / f"{branch}-v1.json" for branch in ("crown", "family")]
    middle = TESTS / "lantern/fixtures/token.json"
    checksums = {p: digest(p) for p in [*fixtures, middle, published / "TeamRpg.exe", published / "TeamRpg.dll"]}
    catalog = load(published / "Content/presentation/assets.json")
    media = published / "Content/media"
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        dry = root / "no-media"
        shutil.copytree(published, dry, ignore=shutil.ignore_patterns("media"))

        def export(slot, actors, sound, *, build=published, seen=(), hidden=()):
            disk = root / "save.json"
            if isinstance(slot, Path):
                shutil.copy2(slot, disk)
            else:
                disk.write_text(json.dumps(slot, ensure_ascii=False), encoding="utf-8")
            source = disk.read_bytes()
            output = root / "field.html"
            if output.exists():
                output.unlink()
            cmd = [str(build / "TeamRpg.exe"), "--field-card", str(disk), str(output)]
            run = subprocess.run(cmd, capture_output=True)
            assert run.returncode == 0, (run.stderr + run.stdout).decode("utf-8", "replace")
            assert disk.read_bytes() == source
            card = Card(output)
            assert [file_target(image).name for image in card.images] == (
                [f"{key}.webp" for key in actors] if build == published else [])
            assert [file_target(audio).name for audio in card.audio] == (
                [f"{sound}.wav"] if sound and build == published else [])
            for image, key in zip(card.images, actors):
                assert image["alt"] == catalog[key]["description"]
                assert file_target(image) == (media / catalog[key]["file"]).resolve()
            for audio in card.audio:
                assert "controls" in audio and "autoplay" not in audio and audio["preload"] == "none"
            text = "\n".join(card.text)
            for key in actors:
                assert catalog[key]["label"] in text
            if sound:
                assert catalog[sound]["description"] in text
            assert all(s in text for s in seen), seen
            assert all(s not in text for s in hidden), hidden
            return text

        crown, family = map(load, fixtures)
        export(fixtures[0], ["naru"], "landing-water", seen=["가족들의 옆길"])
        export(fixtures[1], [], "canal-drip", seen=["제한 통행 수문"])
        for stage, actors, sound, expected in [
            (0, [], "archive-pages", "마지막 점호 수락"),
            (1, ["innkeeper"], "inn-hearth", "귀환 장부를 펼친다"),
            (2, [], "landing-water", "쉬운 던전 조사를 시작한다"),
            (3, [], "archive-pages", "가족에게 먼저 보여 주기"),
        ]:
            state = deepcopy(crown)
            state["world"].update(stage=stage, recipient=None, chapterTwoStep=0, chapterTwoVerdict=None)
            text = export(state, actors, sound, seen=[expected], hidden=["길잡이의 응답", "여울", "세른", "제빵사"])
            if stage == 1:
                assert export(state, actors, sound, build=dry) == text

        for data, portraits in ((crown, ("seren", "naru")), (family, ("naru", "seren"))):
            for step, actor in enumerate(portraits):
                state = deepcopy(data)
                state["world"].update(chapterTwoStep=step, chapterTwoVerdict=None)
                export(state, [actor], "archive-pages" if actor == "seren" else "canal-drip", hidden=["여울"])
        for step in range(1, 4):
            state = deepcopy(crown)
            state["version"] = 2
            state["world"].update(chapterThreeStep=step, guideConsent=None)
            export(state, [], "canal-drip" if step < 3 else None, hidden=["여울", "한 번 부르세요"])

        token = load(middle)
        # Project the archived playthrough onto each earlier chapter boundary.
        def season(chapter, node, *, done=False, patch=None):
            state = deepcopy(token)
            world = state["world"]["season"]
            world.update(chapter=chapter, node=node)
            world["facts"] = {k: v for k, v in world["facts"].items()
                              if int(k[1:k.index(".")]) < chapter + int(done)}
            world["facts"].update(patch or {})
            return state

        for ch, node, actors, sound in (
            (4, "start", ["innkeeper", "naru"], "inn-hearth"),
            (5, "receipt", ["baker"], "bakery-oven"), (6, "start", [], "market-bell"),
            (7, "dock", [], "ferry-oars"), (8, "tower", [], "market-bell"),
            (9, "bread", ["baker"], "bakery-oven"), (10, "helm", [], "ferry-oars"),
            (11, "test", ["moran"], None), (13, "start", [], None), (14, "start", [], None),
            (15, "start", [], None), (16, "start", [], None),
        ):
            export(season(ch, node), actors, sound, seen=[f"제{ch}장"])
        for lane, actors in [("hinge", ["moran"]), ("hoist", [])]:
            export(season(12, "start", patch={"c11.lane": lane}), actors, None)
        export(middle, [], None, seen=["다음 장 · 제17장", "이곳에서 더 할 일"])
        # At the last opening checkpoint the regular next action is chapter four.
        ready = deepcopy(token)
        ready["version"] = 2
        del ready["world"]["season"]
        export(ready, ["innkeeper", "naru"], "inn-hearth", seen=["제4장"])
        assert all(digest(path) == before for path, before in checksums.items())


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("published", type=Path)
    verify(parser.parse_args().published.resolve())
    print("PASS opening and chapter 4-16 cards, exact routes and faces, media fallback, private responses, unchanged saves")
