"""실제 구 M26 완료 저장을 별도 프로필에 복사하고 엔딩·회고·현장 복귀를 대조한다."""
import argparse
import shutil
from pathlib import Path
import re

from first_run import Walk, digest, has_text, read, stamp, write


FIXTURES = {
    'pier': '4a633de9a6f48e900dbe0a0f2207c70377b7d61c06d494061ea92017446cc0e8',
    'raft': '5014f41279dc152cc13d122f12b6befca95abf0e23cb634ab185fa378fdfc3dd',
    'pass': 'e47e01e1916d76495c5a850a421509f74fb7545e495309a492fb805be7f33326',
}


def read_completed_chapters(w, book, ending, content, disk, checksum):
    """완료 슬롯에서 목록·상세·오입력·직접 이동을 실제 키로 확인한다."""
    w.choose('지나온 장 회고')
    ready = r'0\. 정착지로 돌아가기.*선택:'
    listing = w.see(r'\[지나온 장 회고\].*' + ready)
    chapter = re.search(r'(\d+)\. ' + re.escape(book['title']), listing)[1]
    w.press(chapter + '\r', '읽고 싶은 장 번호 선택')
    first = read(content/'recap.ko.json')[0]
    final = w.see(ready)
    assert has_text(final, book['review']['body']) and has_text(final, ending['recap'])
    assert '1. '+first['title'] not in final, '상세 아래에서 전체 목록을 다시 출력함'
    assert 'L' in final and 'Esc' in final
    for _ in range(6):
        w.press('99\r', '없는 장 번호')
        invalid = w.see('표시된 번호나 명령.*' + ready, 12)
        assert '1~26' in invalid and '1. '+first['title'] not in invalid
    w.press('1\r', '목록을 거치지 않고 첫 장 읽기')
    first_page = w.see(ready)
    assert has_text(first_page, first['title']) and has_text(first_page, first['body'])
    w.press('l\r', '장 목록 다시 열기')
    listing = w.see(ready)
    assert has_text(listing, '26. '+book['title'])
    assert digest(disk) == checksum
    w.press('\x1b', 'Esc 한 번으로 정착지에 복귀')


def run(exe, source, out):
    origin = read(source)
    facts = origin['world']['season']['facts']
    assert facts['c26.done'] == 'yes'
    ending = read(exe.parent/'Content/ending.ko.json')['variants'][facts['c26.legacy']]
    book = read(exe.parent/'Content/season/ch26.ko.json')
    checksum = digest(source)
    if source.parent == Path(__file__).resolve().parent/'fixtures':
        assert checksum == FIXTURES[source.stem]
    out.mkdir(parents=True, exist_ok=False)
    slot = out/'slot'; slot.mkdir()
    disk = slot/'save.json'; shutil.copyfile(source, disk)
    w = Walk(exe, out)
    try:
        w.choose('이어하기')
        hub = w.see(r'원하시는 행동.*0\. (게임|임무) 종료.*선택:')
        assert has_text(hub, '본편 완료 · 〈'+ending['title']+'〉')
        w.press('e\r', '이전 M26 엔딩 재생')
        view = w.see('Enter. 정착지로 돌아가기')
        assert has_text(view, ending['recap']) and '[크레디트]' in view
        w.press('\r', '크레디트에서 정착지로', 'page')
        read_completed_chapters(w, book, ending, exe.parent/'Content', disk, checksum)
        w.choose('마지막 현장 돌아보기')
        w.see(r'제26장.*선택:')
        w.press('0\r', '현장에서 정착지로')
        w.see(r'원하시는 행동.*0\. (게임|임무) 종료.*선택:')
        assert digest(disk) == checksum
        w.press('0\r','게임 종료'); w.see('정말로 게임을 종료')
        w.press('1\r','저장 확인'); w.see('게임을 종료합니다')
        assert read(disk)==origin and digest(disk)==checksum and digest(source)==checksum
    finally:
        w.finish()
    write(out/'result.json',dict(start=w.t.start,end=stamp(),legacy=facts['c26.legacy'],
          source=str(source),source_sha256=checksum,final_sha256=digest(disk),inputs=len(w.inputs),
          completed_chapters=26,unchanged=True,guide=origin['world']['guideConsent']))


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('exe',type=Path); p.add_argument('source',type=Path); p.add_argument('output',type=Path)
    a=p.parse_args(); run(a.exe.resolve(),a.source.resolve(),a.output.resolve())
