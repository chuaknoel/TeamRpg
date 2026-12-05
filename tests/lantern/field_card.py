"""Render an actual saved field through the shipped exporter, then bind media in a disposable copy."""
import argparse
import hashlib
from html.parser import HTMLParser
import json
from pathlib import Path
import shutil
import struct
import subprocess
import tempfile
from urllib.parse import unquote
import wave
import zlib


class Card(HTMLParser):
    def __init__(self, path):
        super().__init__()
        self.media = []
        self.text = []
        self.feed(path.read_text(encoding='utf-8-sig'))

    def handle_starttag(self, tag, attrs):
        if tag in ('img', 'audio'):
            self.media.append((tag, dict(attrs)['src']))

    def handle_data(self, data):
        self.text.append(data)


def png():
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>2I5B', 1, 1, 8, 2, 0, 0, 0)) +
            chunk(b'IDAT', zlib.compress(b'\0\x20\x60\x80')) + chunk(b'IEND', b''))


def check(folder, slot):
    original = slot.read_bytes()
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        build = root / 'game'
        shutil.copytree(folder, build)
        disk = root / 'save.json'
        data = json.loads(original)
        state = data['world']['season']
        if state['chapter'] == 16:
            assert state['node'] == 'done' and state['facts']['c16.loan'] == 'token'
            # CI exercises an in-progress field derived from the archived M16 fixture.
            state.update(chapter=17, node='west')
            state['facts'].update({'c17.arrival':'peg','c17.measure':'foot'})
        assert state['chapter'] == 17
        disk.write_text(json.dumps(data,ensure_ascii=False),encoding='utf-8')
        source = disk.read_bytes()
        exe = build / 'TeamRpg.exe'
        binary = [(p, hashlib.sha256(p.read_bytes()).digest()) for p in (exe, build/'TeamRpg.dll')]
        layout = json.loads((build/'Content/presentation/ch17.json').read_bytes())
        selected = {**layout['default'],**layout['nodes'].get(state['node'],{})}
        catalog = build/'Content/presentation/assets.json'
        assets = json.loads(catalog.read_bytes())
        keys = (selected['background'], selected['portraits'][0], selected['ambience'])
        names = ('배경 시험.png', '초상 시험.png', '물레 소리.wav')
        for key, name in zip(keys, names):
            assets[key]['file'] = name
        catalog.write_text(json.dumps(assets,ensure_ascii=False),encoding='utf-8')

        def render(name, success=True):
            output = root / name
            run = subprocess.run([exe,'--field-card',disk,output],capture_output=True)
            assert (run.returncode == 0) == success, run.stderr.decode('utf-8',errors='replace')
            return Card(output) if success else None

        empty = render('missing.html')
        assert not empty.media and assets[keys[1]]['label'] in empty.text
        media = build/'Content/media'
        media.mkdir(exist_ok=True)
        for name in names[:2]:
            (media/name).write_bytes(png())
        with wave.open(str(media/names[2]), 'wb') as audio:
            audio.setparams((1, 1, 8000, 0, 'NONE', 'not compressed'))
            audio.writeframes(b'\x80'*80)
        card = render('bound.html')
        expected = [(tag,unquote((media/name).as_uri())) for tag,name in zip(('img','img','audio'),names)]
        assert [(tag,unquote(uri)) for tag,uri in card.media] == expected
        assert card.text == empty.text
        assert all(hashlib.sha256(p.read_bytes()).digest() == digest for p,digest in binary)
        assets[keys[0]]['file']='../outside.png'
        catalog.write_text(json.dumps(assets,ensure_ascii=False),encoding='utf-8')
        render('invalid.html',False)
        assert not (root/'invalid.html').exists() and disk.read_bytes() == source
    assert slot.read_bytes() == original
    print('PASS field card: saved choices, text fallback, PNG background/portrait, WAV, path rejection, unchanged binaries and save')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('published',type=Path)
    parser.add_argument('slot',type=Path)
    args = parser.parse_args()
    check(args.published.resolve(),args.slot.resolve())
