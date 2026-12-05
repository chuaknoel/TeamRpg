"""실제 20장 완료 기록을 별도 슬롯으로 복사해 21~26장을 Windows 콘솔에서 완주한다."""
import argparse
import importlib.util
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
from urllib.parse import urlsplit
from urllib.request import url2pathname

HERE = Path(__file__).resolve().parent
LANTERN = HERE.parent / 'lantern'
sys.path.insert(0, str(LANTERN))
from board import act
from field_card import Card

spec = importlib.util.spec_from_file_location('lantern_campaign', LANTERN / 'campaign.py')
lantern = importlib.util.module_from_spec(spec)
spec.loader.exec_module(lantern)
from routes import Routes
from terminal import Terminal, has_text, stamp


HASHES = {
    'pier': 'de5a45225571a1d8231d3adbff378f20007e243975589c77167dbcbdf00c65bf',
    'raft': 'bac0846fddcf7a52bd6659987f29aa303bef0c1485a541604743df84f568a35d',
    'pass': 'e682185f3ae7554b5fa63aafdcb7aff7bcc4cbaa43bfb2f807724a7bf2f43dc0',
}
# 각 열은 실제로 눌러 볼 결말이다. 번호는 저장 상태에 맞춰 화면에서 결정한다.
OUTCOMES = {
    'bowl': ('inn', 'clinic', 'round'),
    'portion': ('hearth', 'door', 'basket'),
    'reply': ('window', 'pocket', 'knock'),
    'return': ('counter', 'visit', 'pair'),
    'copy': ('margin', 'cover', 'hinge'),
    'legacy': ('table', 'archive', 'ferry'),
}
APPROACHES = (
    ('touch', ('rim', 'base', 'base')),
    ('proof', ('ladle', 'walk', 'return')),
    ('check', ('paper', 'wood', 'wood')),
    ('station', ('wrap', 'bench', 'wrap')),
    ('station', ('bag', 'wall', 'bag')),
    ('lens', ('bowl', 'paper', 'bowl')),
)
MEDIA = {
    'pier': ('fog', ['neuti'], 'landing-water'),
    'raft': ('raft', ['chaerok'], 'raft-timber'),
    'pass': ('crossing', ['neuti', 'chaerok'], 'relay-bell'),
}


def media_check(exe, content, checkpoint, out, policy, scene):
    before = checkpoint.read_bytes()
    result = subprocess.run([exe, '--field-card', checkpoint, out], capture_output=True, timeout=20)
    assert result.returncode == 0, result.stderr.decode('utf-8', errors='replace')
    assert before == checkpoint.read_bytes()
    assets = lantern.read(content / 'presentation/assets.json')
    background, people, sound = MEDIA[policy]
    card = Card(out)
    labels = ' '.join(card.text)
    assert has_text(labels, assets[background]['label'])
    assert has_text(scene, assets[background]['label'])
    for person in people:
        assert has_text(scene, assets[person]['label'])
        assert has_text(labels, assets[person]['label'])
    expected = [assets[k]['file'] for k in [background, *people, sound] if assets[k].get('file')]
    actual = []
    for _, link in card.media:
        uri = urlsplit(link)
        assert uri.scheme == 'file' and not uri.netloc, link
        target = Path(url2pathname(uri.path)).resolve()
        assert target.is_file(), target
        actual.append(target)
    assert actual == [(exe.parent / 'Content/media' / name).resolve() for name in expected], actual
    return dict(background=background, people=people, sound=sound, embedded=expected, unchanged=True)


def ending_check(view, ending, script):
    assert not has_text(view, '여울'), '3장에서 한 번만 공개하기로 한 선택명'
    assert has_text(view, '[본편 결말 · ' + ending['title'] + ']')
    assert has_text(view, ending['recap']) and has_text(view, '[크레디트]')
    for credit in script['credits']:
        assert has_text(view, credit), credit
    for other in script['variants'].values():
        if other != ending:
            assert not has_text(view, other['recap'])


def run(exe, out, policy, source, reference_content=None):
    fixture = HERE / 'fixtures' / (policy + '.json')
    assert lantern.sha(fixture) == HASHES[policy]
    source = (source or fixture).resolve()
    source_hash = lantern.sha(source)
    original = lantern.read(source)
    baseline = original
    world = original['world']
    season = world['season']
    content = reference_content or exe.parent / 'Content'
    assert season['chapter'] == 20 and season['node'] == lantern.read(content / 'season/ch20.ko.json')['end']
    assert season['facts']['c20.done'] == 'yes' and season['facts']['c20.light'] == policy
    guide = world['guideConsent']
    column = list(HASHES).index(policy)
    scripts = lantern.read(content / 'ending.ko.json')
    ending = scripts['variants'][OUTCOMES['legacy'][column]]
    out.mkdir(parents=True, exist_ok=False)
    slot = out / 'slot'
    slot.mkdir()
    disk = slot / 'save.json'
    shutil.copy2(source, disk)
    assert lantern.sha(disk) == source_hash
    started = stamp()
    logs, history = [], []

    def launch():
        log = out / f'terminal-{len(logs)+1}.json'
        logs.append(log)
        # 한글 원고 한 줄을 가상 터미널의 우측 경계에서 잘라 재도색하지 않는다.
        game = Terminal([exe, '--mute', '--fast'], slot, log, 260, 48)
        try:
            game.expect(r'1\. 이어하기')
            game.send('1\r', '실제 슬롯 이어하기')
        except BaseException:
            game.finish(True)
            raise
        return game

    t = launch()
    try:
        for chapter, (key, values) in enumerate(OUTCOMES.items(), 21):
            book = lantern.read(content / f'season/ch{chapter}.ko.json')
            layout = lantern.read(content / f'presentation/ch{chapter}.json')
            before = baseline
            graph = Routes(book, before['world'])
            approach, choices = APPROACHES[chapter-21]
            target = {f'c{chapter}.{key}': values[column], f'c{chapter}.{approach}': choices[column]}
            if chapter == 21:
                target['c21.arrival'] = ('pier', 'raft', 'relay')[column]
            steps = graph.steps(target)
            chapter_start = stamp()
            inputs, conditions, wrong = [], [], []

            def checkpoint(state):
                data = lantern.read(disk)
                old_world = before['world']
                expected = {
                    **old_world, 'season': {
                        'chapter': chapter, 'node': state.node,
                        'facts': {**old_world['season']['facts'], **dict(state.flags)},
                    },
                }
                assert data == {**before, 'world': expected}, (chapter, state)
                return data

            prompt = r'(\d+)\. 다음 장 · ' + re.escape(book['title'])
            number = re.search(prompt, t.expect(prompt)).group(1)
            t.send(number + '\r', f'{chapter}장 진입')
            conditions.extend(lantern.current_scene(t, book, graph.start, graph, layout))
            assert not has_text(t.expect('선택:'), '여울')
            checkpoint(graph.start)
            media = None
            if chapter == 21:
                archived = out / 'chapter21-start.json'
                shutil.copy2(disk, archived)
                media = media_check(exe, content, archived, out / 'chapter21-start.html', policy, t.expect('선택:'))

            # 실행 간에 이미 진행 중이거나 끝난 부탁은 보존한다. 새 부탁 8종은 세 경로로 나뉜다.
            quests = lantern.read(content / f'requests/ch{chapter}.ko.json')
            eligible = [q for q in quests if Routes.matches(q, graph.context)]
            assert len(eligible) == 1
            quest_id = eligible[0]['id']
            if quest_id in before['world'].get('requests', {}):
                locked = disk.read_bytes()
                t.send('r\r', '현재 주민 부탁 확인')
                t.expect(r'\[현장 주민 부탁\].*0. 원래 현장으로.*선택:')
                t.send('0\r', '진행 중인 부탁 유지')
                t.expect('현장으로 · ' + re.escape(book['nodes'][graph.start.node]['title']) + '.*선택:')
                assert disk.read_bytes() == locked
                quest = {'quest': quest_id, 'preserved': True}
            else:
                quest = act(t, content, disk, chapter, policy, column % 2, quest_id=quest_id)
                before = {**before, 'world': {**before['world'], 'requests': lantern.read(disk)['world']['requests']}}
            locked = disk.read_bytes()
            t.send('98765\r', '표시 범위 밖 번호')
            t.expect('화면에 표시된 번호')
            assert disk.read_bytes() == locked
            previous = graph.start
            for index, option, state in steps:
                for other, (position, to) in graph.options(previous):
                    if to == previous and other['id'] not in wrong:
                        locked = disk.read_bytes()
                        t.send(str(position) + '\r', other['label'])
                        lantern.current_scene(t, book, previous, graph, layout)
                        assert disk.read_bytes() == locked
                        wrong.append(other['id'])
                if option.get('set', {}).get(f'c{chapter}.done') == 'yes':
                    locked = disk.read_bytes()
                    t.send('v ' + str(index) + '\r', '결정 직전 미리보기')
                    t.expect(r'\[미리보기\]')
                    assert disk.read_bytes() == locked
                t.send(str(index) + '\r', option['label'])
                conditions.extend(lantern.current_scene(t, book, state, graph, layout))
                assert not has_text(t.expect('선택:'), '여울')
                baseline = checkpoint(state)
                inputs.append({'number': index, 'id': option['id'], 'label': option['label'], 'node': state.node})
                if chapter == 23 and len(inputs) == 1:
                    saved = disk.read_bytes()
                    t.finish(True)
                    t = None
                    t = launch()
                    lantern.current_scene(t, book, state, graph, layout)
                    assert saved == disk.read_bytes()
                    resumed = {'chapter': chapter, 'node': state.node, 'sha256': lantern.sha(disk), 'time': stamp()}
                previous = state

            assert previous.node == book['end']
            locked = disk.read_bytes()
            context = {**graph.context, **dict(previous.flags)}
            if chapter == 26:
                ending_check(t.expect('선택:'), ending, scripts)
                t.send('e\r', '현장에서 본편 결말과 크레디트 재생')
                ending_check(t.expect('선택:'), ending, scripts)
                assert disk.read_bytes() == locked
            voices, direct = lantern.residents(t, content, book, previous, context, True)
            assert voices and direct and disk.read_bytes() == locked
            t.send('0\r', '정착지')
            t.expect('원하시는 행동')
            t.send('14\r', '회고 목록')
            listing = t.expect('0. 정착지로 돌아가기')
            assert has_text(listing, f"{chapter}. {book['title']}")
            assert not re.search(rf'\b{chapter+1}\. ', listing)
            t.send(str(chapter) + '\r', book['title'] + ' 회고')
            shown = t.expect('0. 정착지로 돌아가기')
            assert not has_text(shown, '여울')
            assert has_text(shown, book['review']['body'])
            recap = lantern.check_lines(shown, book['review']['details'], context)
            t.send('0\r', '정착지 복귀')
            t.expect('원하시는 행동')
            assert disk.read_bytes() == locked
            shutil.copy2(disk, out / f'chapter{chapter}.json')
            fastest = len(graph.steps())
            assert fastest <= 3
            history.append(dict(chapter=chapter, title=book['title'], start=chapter_start, end=stamp(),
                                inputs=inputs, result=target, shortest=fastest, reachable_states=len(graph.parent),
                                retry=wrong, preserved_facts=len(before['world']['season']['facts']),
                                scene_conditions=conditions, recap=recap, residents=voices, direct=direct,
                                quest=quest, media=media, save_sha256=lantern.sha(disk)))
            if chapter < 26:
                t.send('10\r', '종료한 장에서 계속')
        t.send('0\r', '게임 종료')
        t.expect('정말로 게임을 종료')
        t.send('1\r', '슬롯 저장 후 종료')
        t.expect('게임을 종료합니다')
        assert lantern.read(disk) == baseline
        t.finish(True)
        t = None
        t = launch()
        hub = t.expect('원하시는 행동.*선택:')
        assert has_text(hub, '본편 완료 · 〈' + ending['title'] + '〉')
        assert '다음 장으로 · 제27장' not in hub
        t.send('e\r', '이어하기 뒤 정착지에서 결말과 크레디트 재생')
        ending_check(t.expect('Enter. 정착지로 돌아가기'), ending, scripts)
        t.send('\r', '정착지로 돌아간다')
        t.expect('원하시는 행동')
        t.send('12\r', '본편 완료 뒤 주민 부탁 열기')
        t.expect(r'\[현장 주민 부탁\].*0. 원래 현장으로.*선택:')
        t.send('0\r', '정착지에 복귀')
        t.expect('원하시는 행동')
        t.send('10\r', '마지막 현장 돌아보기')
        revisit = t.expect(re.escape(book['nodes'][book['end']]['title']) + '.*선택:')
        assert has_text(revisit, 'E. 결말과 크레디트 다시 보기') and '[크레디트]' not in revisit
        t.send('0\r', '마지막 현장에서 정착지로')
        t.expect('원하시는 행동')
        assert lantern.read(disk) == baseline
        t.send('0\r', '최종 종료')
        t.expect('정말로 게임을 종료')
        t.send('1\r', '정상 저장 종료')
        t.expect('게임을 종료합니다')
    finally:
        if t is not None:
            t.finish(True)
    assert lantern.read(disk) == baseline
    assert lantern.sha(disk) == lantern.sha(out / 'chapter26.json')
    assert lantern.sha(source) == source_hash and lantern.sha(fixture) == HASHES[policy]
    report = dict(start=started, end=stamp(), exe=str(exe), assembly_sha256=lantern.sha(exe.with_suffix('.dll')),
                  policy=policy, guide=guide, source=str(source), source_sha256=source_hash, fixture_sha256=HASHES[policy],
                  original_unmodified=True, chapter23_resume=resumed, chapters=history, legacy=ending['title'],
                  ending_field_replayed=True, ending_resumed_town_replayed=True, final_save_sha256=lantern.sha(disk),
                  previous_guide_consent_preserved=True, chosen_name_omitted=True, postgame_requests_and_field=True,
                  terminal_logs=[p.name for p in logs], actual_inputs=sum(len(lantern.read(p)['events']) for p in logs))
    (out / 'result.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print(f"{policy} · {ending['title']} · {report['actual_inputs']}회 · {started}~{report['end']}")


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('exe', type=Path)
    cli.add_argument('output', type=Path)
    cli.add_argument('policy', choices=HASHES)
    cli.add_argument('--source', type=Path, help='같은 등 결말을 가진 실제 M20 완료 파일')
    cli.add_argument('--reference-content', type=Path, help='보호된 배포본과 대조할 원본 Content 경로')
    args = cli.parse_args()
    run(args.exe.resolve(), args.output.resolve(), args.policy, args.source, args.reference_content)
