"""Exercise the published exporter with presentation states derived from the three M20 saves."""
import argparse
import hashlib
from html.parser import HTMLParser
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
from urllib.parse import urlsplit
from urllib.request import url2pathname


class Card(HTMLParser):
    def __init__(self, path):
        super().__init__()
        self.images = []
        self.audio = []
        self.text = []
        self.feed(path.read_text(encoding="utf-8"))

    def handle_starttag(self, tag, pairs):
        if tag == "img":
            self.images.append(dict(pairs))
        if tag == "audio":
            self.audio.append(dict(pairs))

    def handle_data(self, data):
        self.text.append(data)


def load(path):
    return json.loads(path.read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).digest()


def verify(published):
    tests = Path(__file__).resolve().parent
    routes = {
        "pier": (["neuti"], "landing-water", "crown"),
        "raft": (["chaerok"], "raft-timber", "family"),
        "pass": (["neuti", "chaerok"], "relay-bell", "private"),
    }
    catalog = load(published / "Content/presentation/assets.json")
    fixture_hashes = {p: digest(p) for p in (tests / "fixtures").glob("*.json")}
    with tempfile.TemporaryDirectory() as temp:
        root = Path(temp)
        dry = root / "without-media"
        shutil.copytree(published, dry, ignore=shutil.ignore_patterns("media"))
        builds = (published, dry)
        binaries = {p: digest(p) for build in builds for p in (build / "TeamRpg.exe", build / "TeamRpg.dll")}

        def export(build, state, name):
            slot = root / f"{name}.json"
            output = root / f"{name}.html"
            source = json.dumps(state, ensure_ascii=False).encode("utf-8")
            slot.write_bytes(source)
            subprocess.run([str(build / "TeamRpg.exe"), "--field-card", str(slot), str(output)],
                           check=True, capture_output=True)
            assert slot.read_bytes() == source, "export modified its input save"
            return Card(output)

        for route, (actors, sound, role) in routes.items():
            saved = load(tests / "fixtures" / f"{route}.json")
            season = saved["world"]["season"]
            assert (season["chapter"], season["node"], season["facts"]["c20.light"]) == (20, "done", route)
            season.update(chapter=21, node="start")
            card = export(published, saved, f"{route}-entry")
            assert len(card.images) == len(actors) and len(card.audio) == 1
            for tag, key in zip(card.images, actors):
                asset = catalog[key]
                assert tag.get("alt") == asset["description"] and asset["label"] in card.text
                assert file_target(tag) == (published / "Content/media" / asset["file"]).resolve()
            audio = card.audio[0]
            assert "controls" in audio and "autoplay" not in audio and audio.get("preload") == "none"
            assert file_target(audio) == (published / "Content/media" / catalog[sound]["file"]).resolve()
            assert catalog[sound]["description"] in card.text
            absent = export(dry, saved, f"{route}-missing")
            assert absent.text == card.text and not absent.images and not absent.audio

            for ch in range(21, 27):
                route_plan = next(r for r in load(tests.parent / "season" / "paths" / f"ch{ch}.json")
                                  if r["role"] == role)
                season["facts"].update(route_plan["expected"])
                season.update(chapter=ch, node="done")
                finale = export(published, saved, f"{route}-ch{ch}")
                assert any(f"제{ch}장" in line for line in finale.text)
                location = { "pier": "여관의 낮은 식탁", "raft": "정정 기록을 읽는 서고", "pass": "읽기방으로 향하는 첫 배" }
                if ch == 26:
                    assert location[route] in finale.text

        bowl = load(tests / "fixtures/pier.json")
        season = bowl["world"]["season"]
        season.update(chapter=21, node="sling")
        season["facts"].update({"c21.arrival": "pier", "c21.touch": "rim"})
        repairs = export(published, bowl, "bowl-repair")
        assert [file_target(img).name for img in repairs.images] == ["gyeori.webp"]
        assert catalog["gyeori"]["description"] == repairs.images[0]["alt"]
        assert all(digest(path) == original for path, original in {**fixture_hashes, **binaries}.items())


def file_target(tag):
    uri = urlsplit(tag["src"])
    assert uri.scheme == "file" and not uri.netloc
    path = Path(url2pathname(uri.path)).resolve()
    assert path.is_file()
    return path


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("published", type=Path)
    verify(parser.parse_args().published.resolve())
    print("PASS three finale entries, portraits and opt-in audio, captions, missing media, six chapters, three endings, unchanged input and binaries")
