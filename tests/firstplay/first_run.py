"""빈 프로필과 기본 설정으로 실제 Windows 콘솔을 조작하고 입력 직전 화면을 남긴다."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys
import time

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'aftertide'))
from legacy import route
from terminal import Terminal, escapes, has_text, stamp


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf-8')


def read(file):
    return json.loads(file.read_bytes())


def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()


class Walk:
    def __init__(self, exe, out, reference_content=None):
        self.exe = exe
        self.content = reference_content or exe.parent / 'Content'
        self.root = out
        self.slot = out / 'slot'
        self.clock = time.perf_counter()
        self.last = self.clock
        self.inputs = []
        self.goals = []
        self.inspections = []
        self.checkpoints = []
        self.chapter = 0
        self.t = Terminal([exe], self.slot, out / 'terminal.json', 120, 36)

    def see(self, pattern, timeout=120):
        return self.t.expect(pattern, timeout)

    def press(self, key, note, kind='decision'):
        now = time.perf_counter()
        view = escapes.sub('', self.t.raw[self.t.cursor:])
        lines = [line.strip() for line in view.splitlines() if line.strip()]
        self.inputs.append(dict(chapter=self.chapter, at=stamp(), since_start_ms=round((now-self.clock)*1000),
                                since_last_ms=round((now-self.last)*1000), kind=kind, key=key, note=note,
                                view='\n'.join(lines)))
        self.last = now
        self.t.send(key, note)

    def choose(self, label, note=None):
        pattern = r'(\d+)\. (?:(?!\d+\. )[^\r\n])*?' + label
        # 단서 본문이 같은 어구를 먼저 써도 번호가 출력될 때까지 기다린다.
        view = self.see(pattern)
        option = re.search(pattern, view)
        self.press(option[1] + '\r', note or label)

    def goal(self, title, detail):
        self.goals.append(dict(chapter=self.chapter, at=stamp(), title=title, goal=detail,
                               inputs_so_far=len(self.inputs)))

    def archive(self, name):
        disk = self.slot / 'save.json'
        directory = self.root / 'stages'
        directory.mkdir(exist_ok=True)
        snapshot = disk.read_bytes()
        data = json.loads(snapshot)
        path = directory / (name+'.json')
        if path.exists():
            return
        path.write_bytes(snapshot)
        world = data['world']; season = world.get('season') or {}
        self.checkpoints.append(dict(file=path.name,at=stamp(),sha256=digest(path),stage=world['stage'],
              chapter2=world['chapterTwoStep'],chapter3=world['chapterThreeStep'],chapter=season.get('chapter'),
              node=season.get('node')))

    def begin(self, opening):
        title = self.see(r'2\. 새 게임')
        assert '1. 이어하기' not in title
        self.press('2\r', '새 게임')
        self.see('이름을 입력'); self.press('여행자\r', '이름 입력')
        self.see('수렵꾼'); self.press('2\r', '수렵꾼 선택')
        instructions = self.see('아무 키나 누르세요|Enter. 직업 이야기부터 읽기')
        if opening == 'quick':
            assert 'Q.' in instructions
            self.press('q', '화면에 표시된 Q 출발')
        else:
            self.press('\r', '일반 출발')
        for _ in range(40):
            scene = self.see('원하시는 행동|아무 키나 누르세요')
            if '원하시는 행동' in scene:
                break
            self.press('\r', '처음 보는 서막 페이지를 다 읽은 뒤 계속', 'page')
        else:
            raise AssertionError('서막 페이지 반복')
        menu = self.see('0. 게임 종료.*선택:')
        tick = time.perf_counter()
        self.opening = dict(start=opening, title_to_town_ms=round((tick-self.clock)*1000),
                            commands=len(self.inputs), page_turns=sum(x['kind']=='page' for x in self.inputs),
                            full_first_page_ms=next((x['since_last_ms'] for x in self.inputs if x['kind']=='page'), None),
                            town_menu=menu[menu.rindex('원하시는 행동'):])
        write(self.root / 'opening.json', self.opening)
        self.archive('C01-start')

    def finish(self):
        self.t.finish(True)
        write(self.root / 'actions.json', self.inputs)
        write(self.root / 'goals.json', self.goals)
        write(self.root / 'inspections.json', self.inspections)
        write(self.root / 'checkpoints.json', self.checkpoints)


def menu_objective(w):
    view = w.see(r'원하시는 행동.*0\. 게임 종료.*선택:')
    goal = re.search(r'12\. ([^\r\n]+)', view)
    assert goal, view[-800:]
    w.goal('정착지', goal[1])
    w.press('12\r', goal[1], 'objective')


def back(w):
    w.see('Enter를 누르면|Enter.*돌아')
    w.press('\r', '장면을 닫아 정착지로', 'page')


def first_chapter(w):
    w.chapter = 1
    if '7. 제2장' in w.opening['town_menu']:
        w.press('7\r', '첫 정착지에 표시된 2장 조사', 'detour')
        locked = w.see('0. 정착지로 돌아가기.*선택:')
        assert '잠겨' in locked or '마치고' in locked
        w.press('0\r', '잠긴 장에서 돌아가기', 'detour')
    menu_objective(w)
    w.choose('마지막 점호 수락')
    back(w); menu_objective(w)
    w.see('귀환 장부를 펼친다'); w.archive('C01-ledger')
    w.choose('귀환 장부를 펼친다')
    back(w); menu_objective(w)
    w.choose('쉬운 던전 조사를 시작한다')
    for turn in range(120):
        view = w.see('공격할 몬스터를 선택|3. 특수행동|계속하려면 아무 키|현장을 조사해|패배했습니다')
        assert '패배했습니다' not in view, '보통 난이도 첫 전투에서 패배'
        if '현장을 조사해' in view:
            break
        if '공격할 몬스터를 선택' in view:
            w.press('\r', '표시된 적 선택', 'target')
            view = w.see('3. 특수행동')
        if '3. 특수행동' in view:
            w.press('2\r' if turn < 10 else '1\r', '공격 행동 선택', 'battle')
        else:
            w.press('\r', '공격·피격 경과 넘기기', 'battle-page')
    else:
        raise AssertionError('첫 전투 입력 반복')
    w.choose('현장을 조사해')
    back(w); menu_objective(w)
    w.choose('왕실에 송부'); w.choose('이 보고처로 확정'); back(w)


def transition(w, chapter):
    view = w.see(r'제'+str(chapter)+r'장 완료.*선택:')
    if re.search(r'Enter[^\r\n]*(다음|이어|제[34]장)', view, re.IGNORECASE):
        w.press('\r', '장 완료에서 표시된 Enter 직행', 'next')
    else:
        assert '0. 정착지로 돌아가기' in view
        w.press('0\r', '다음 장을 찾기 위해 정착지로', 'next')
        menu_objective(w)


def early_story(w):
    w.chapter = 2
    menu_objective(w)
    content = w.content
    testimony = read(content / 'chapter2.ko.json')
    lines = read(content / 'dialogue.ko.json')['lines']
    labels = (testimony['archive']['options'][1], testimony['canal']['options'][2],
              lines['chapter2.07'], lines['chapter2.12'], lines['chapter2.15'])
    for i, label in enumerate(labels):
        cue = re.escape(label[:12])
        w.see(cue)
        if i<2:
            w.archive(('C02-archive', 'C02-canal')[i])
        w.choose(cue, label)
    transition(w, 2)
    w.chapter = 3
    story = read(w.content / 'chapter3.ko.json')
    for key in ('sidepath', 'signal', 'rescue'):
        puzzle = story['puzzles'][key]
        label = puzzle['options'][puzzle['correct']-1]
        w.see(re.escape(label[:12]))
        w.archive('C03-'+key)
        w.choose(re.escape(label[:12]), label)
    w.see('정착지로 돌아가기.*선택:')
    w.archive('C03-consent')
    w.press('1\r', '길잡이에게 공개 범위 직접 질문')
    w.see('정착지로 돌아가기.*선택:')
    w.press('1\r', '공개 점호 한 번으로 되읽기')
    transition(w, 3)


def inspect_field(w, book, node, index, view, disk):
    before = disk.read_bytes()
    number = book['number']
    report = dict(chapter=number, node=node, at=stamp(), entry=view, goal=book['nodes'][node]['goal'])
    if '선택 미리보기' in view:
        w.press('v '+str(index)+'\r', '화면에 표시된 선택 미리보기', 'preview')
        start = time.perf_counter()
        preview = w.see(r'\[미리보기\].*선택:')
        report.update(preview=preview, preview_response_ms=round((time.perf_counter()-start)*1000))
    if re.search(r'\bJ\.', view, re.IGNORECASE):
        w.press('j\r', '화면에서 발견한 현장 수첩', 'journal')
        start = time.perf_counter()
        journal = w.see(r'\[현장 수첩.*선택:')
        report.update(journal=journal, journal_response_ms=round((time.perf_counter()-start)*1000))
    assert disk.read_bytes() == before
    report['unchanged_sha256'] = digest(disk)
    w.inspections.append(report)


def season(w):
    disk = w.slot / 'save.json'
    for n in range(4,27):
        w.chapter = n
        book = read(w.content / f'season/ch{n:02}.ko.json')
        if n > 4:
            view = w.see(r'다음 장 · '+re.escape(book['title'])+'.*선택:')
            if re.search(r'Enter[^\r\n]*(다음 장|이어)|\[Enter로 계속\]', view, re.IGNORECASE):
                w.press('\r', f'{n}장으로 Enter', 'next')
            else:
                option = re.search(r'(\d+)\. 다음 장 · '+re.escape(book['title']), view)
                assert option, view[-1000:]
                w.press(option[1]+'\r', f'{n}장으로', 'next')
        w.see(re.escape(book['nodes'][book['start']]['title'])+'.*선택:')
        w.archive(f'C{n:02}-start')
        saved = read(disk)
        steps = route(book, saved['world'], {})
        node = book['start']
        for position, (i, choice) in enumerate(steps):
            view = w.see(re.escape(book['nodes'][node]['title'])+'.*선택:')
            assert has_text(view, book['nodes'][node]['goal']), (n, node)
            assert has_text(view, f"{i}. "+choice['label']), (n, choice['id'])
            w.goal(book['nodes'][node]['title'], book['nodes'][node]['goal'])
            if n in (5, 6, 8, 10, 11):
                w.archive(f'C{n:02}-{node}')
            if position == 0 and n in (4, 8, 11, 16, 17, 26):
                inspect_field(w, book, node, i, view, disk)
            w.press(str(i)+'\r', choice['label'])
            node = choice['to']
        assert node == book['end']
        end = w.see(re.escape(book['nodes'][node]['title'])+'.*선택:')
        saved = read(disk)
        if n in (8, 16, 26):
            w.archive(f'C{n:02}-done')
        assert saved['world']['season']['facts'][f'c{n}.done'] == 'yes'
        w.goal(book['nodes'][node]['title'], book['nodes'][node]['goal'])
        if n in (4, 8, 11, 16, 17, 26):
            w.inspections.append(dict(chapter=n, node=node, at=stamp(), end_menu=end))
        if n == 26:
            assert '[크레디트]' in end and '본편 결말' in end
        write(w.root / f'progress-{n:02}.json', dict(chapter=n,at=stamp(),commands=len(w.inputs),
              shortest_route=len(steps),facts=len(saved['world']['season']['facts'])))


def campaign(w):
    first_chapter(w)
    early_story(w)
    season(w)
    w.press('0\r', '엔딩에서 정착지로')
    w.see('원하시는 행동.*0. 게임 종료.*선택:'); w.press('0\r', '정상 종료')
    w.see('정말로 게임을 종료'); w.press('1\r', '완주 슬롯 저장')
    w.see('게임을 종료합니다')
    disk = w.slot / 'save.json'
    world = read(disk)['world']
    assert world['chapterTwoStep']==4 and world['chapterThreeStep']==4
    assert all(world['season']['facts'][f'c{n}.done']=='yes' for n in range(4,27))
    write(w.root/'result.json',dict(start=w.t.start,end=stamp(),application=str(w.exe),arguments=[],
          profile_was_empty=True,profile_injected=False,driver_knows_route=True,runtime_ms=round((time.perf_counter()-w.clock)*1000),
          opening=w.opening,inputs=len(w.inputs),chapters=26,legacy=world['season']['facts']['c26.legacy'],
          receipt=digest(disk),content_assembly=digest(w.exe.with_suffix('.dll'))))


def run(exe, out, opening, only_opening, reference_content=None):
    out.mkdir(parents=True, exist_ok=False)
    (out / 'slot').mkdir()
    assert not any((out / 'slot').iterdir())
    w = Walk(exe, out, reference_content)
    try:
        w.begin(opening)
        if not only_opening:
            campaign(w)
    finally:
        w.finish()
    print(f"{opening} · {len(w.inputs)}회 · {w.t.start} ~ {stamp()}", flush=True)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('exe', type=Path); cli.add_argument('output', type=Path)
    cli.add_argument('--opening', choices=['full','quick'], default='full')
    cli.add_argument('--only-opening', action='store_true')
    cli.add_argument('--reference-content', type=Path, help='보호된 배포본과 대조할 원본 Content 경로')
    a = cli.parse_args()
    run(a.exe.resolve(), a.output.resolve(), a.opening, a.only_opening, a.reference_content)
