"""실제 23장 완료 복사본으로 24장 모형 보자기 심화의 목표·세 선택·저장 결과를 확인한다."""
import argparse
from pathlib import Path
import re
import shutil

from first_run import Walk, digest, has_text, read, stamp, write


def run(exe, source, out):
    old = read(source); sha = digest(source)
    world = old['world']; facts = world['season']['facts']
    assert world['season']['chapter'] == 23 and facts['c23.done'] == 'yes'
    book = read(exe.parent/'Content/season/ch24.ko.json')
    out.mkdir(parents=True, exist_ok=False)
    slot = out/'slot'; slot.mkdir()
    disk = slot/'save.json'; shutil.copyfile(source, disk)
    w = Walk(exe,out)
    try:
        w.choose('이어하기')
        page = w.see('다음 장 · '+book['title']+'.*선택:')
        if '[Enter로 계속]' in page:
            w.press('\r', '24장으로 Enter')
        else:
            w.choose('다음 장 · '+book['title'])
        w.choose('솔미와 빈 보자기'); w.choose('모형 보자기')
        detail = book['nodes']['trial']
        entry = w.see(re.escape(detail['title'])+'.*선택:')
        assert has_text(entry, detail['goal'])
        assert all(has_text(entry, c['label']) for c in detail['choices'])
        snapshot = disk.read_bytes()
        w.press('99\r','범위 밖 입력으로 정상 선택 보존')
        w.see('화면에 표시된 번호')
        assert disk.read_bytes() == snapshot
        w.press('1\r', detail['choices'][0]['label'])
        w.see('제24장 완료.*선택:')
        saved=read(disk)
        assert saved['world']['season']['facts']['c24.return']=='pair'
        assert all(saved['world']['season']['facts'].get(k)==v for k,v in facts.items())
        w.press('0\r','정착지로')
        w.see(r'원하시는 행동.*0\. (게임|임무) 종료.*선택:')
        w.press('0\r','게임 종료'); w.see('정말로 게임을 종료')
        w.press('1\r','저장 확인'); w.see('게임을 종료합니다')
        assert read(disk) == saved and digest(source)==sha
    finally:
        w.finish()
    write(out/'result.json',dict(start=w.t.start,end=stamp(),source_sha256=sha,goal=detail['goal'],
          screen=entry,choices=[c['label'] for c in detail['choices']],outcome='pair',
          invalid_input_preserved=True,old_facts_preserved=len(facts),actual_inputs=len(w.inputs)))


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('exe',type=Path); p.add_argument('source',type=Path); p.add_argument('out',type=Path)
    a=p.parse_args(); run(a.exe.resolve(),a.source.resolve(),a.out.resolve())
