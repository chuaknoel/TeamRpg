"""실제 M16 체크포인트에서 전투 취소와 패배 복원을 Windows 콘솔로 검사한다."""
import argparse
from pathlib import Path
import re
import shutil
import tempfile

from first_run import digest, has_text, read, stamp, write
from terminal import Terminal, wait


SOURCE = Path(__file__).resolve().parents[1] / 'lantern/fixtures/witness.json'
SOURCE_SHA = '2b4f099497651950909db414f549501a838114246a348d84d37ab24045e0c837'
TARGET = '공격할 몬스터를 선택'
ACTION = '3. 특수행동'
RETRY = '1. 마지막 안전 기록에서 재도전'
MONSTER = re.compile(r'(▶\s*)?물비늘등 \(체력: (\d+), 공격력: (\d+)\)')


def pick(game, label):
    match = re.search(r'(\d+)\. ' + re.escape(label), game.expect(re.escape(label)))
    assert match, label
    game.send(match[1]+'\r', label)


def continue_game(game):
    # 한 행동에서 물약 결과 직후 패배가 발생한다. 누적 화면으로 두 출력을 모두 남긴다.
    game.expect(r'1\. 이어하기');game.send('13\r','표시 설정에서 결과 기록 방식 선택')
    game.expect('0. 돌아가기');game.send('4\r','화면 누적')
    game.expect('0. 돌아가기');game.send('0\r','타이틀')
    game.expect(r'1\. 이어하기');game.send('1\r','실제 M16 기록 이어하기')


def copied_slot(out):
    slot = out/'slot'
    slot.mkdir(parents=True, exist_ok=False)
    data = read(SOURCE)
    assert data['world']['season']['chapter'] == 16 and 'c16.pier' not in data['world']['season']['facts']
    assert '무미야' not in data['inventory'] and '무미야' not in data['purchased']
    # 원본에는 미해결 선택 전투가 있다. 복사본에서 한 번의 음용과 반격으로 패배하도록 한다.
    data['player'].update(health=1, mana=1)
    data['inventory'].append('무미야')
    data['purchased'].append('무미야')
    write(slot/'save.json', data)
    return slot


def drink_and_lose(game, field_name, check_cancel):
    pick(game, '반납함에서 물비늘등을 몰아낸다')
    first = game.expect(TARGET+'|'+ACTION)
    assert TARGET not in first, '단독 대상이 행동 전에 수동 확정을 요구했습니다.'
    action = game.expect('4. 현장 대응')
    assert has_text(action, '남은 대상 한 마리') and MONSTER.search(action)
    assert '다음 행동 ·' in action, '단독 조우에서도 첫 예고를 읽을 수 있어야 합니다.'
    game.send('3\r','물약 메뉴')
    potion = game.expect('0. 돌아가기')
    assert has_text(potion, '2. 무미야 사용 [MP 회복] - 남은 개수: 1')
    if check_cancel:
        game.send('\x1b','Enter 없이 Esc로 물약 취소')
        cancelled = game.expect(ACTION)
        assert '적의 턴' not in cancelled and '물비늘등이 사망' not in cancelled
        game.send('3\r','취소한 물약 보유량 재확인')
        reopened = game.expect('0. 돌아가기')
        assert has_text(reopened, '2. 무미야 사용 [MP 회복] - 남은 개수: 1')
    game.send('2\r','실제 MP 물약을 마시고 첫 반격을 받는다')
    lost = game.expect(RETRY+r'.*0\. 종료')
    assert has_text(lost, '무미야를 사용했습니다!') and '전투에서 패배했습니다' in lost
    assert has_text(lost, '재도전 위치 · 제16장 · '+field_name)
    assert has_text(lost, '복원할 상태 · HP 1/15000 · MP 1/8000')
    assert lost.index('재도전 위치') < lost.index(RETRY) and lost.index('복원할 상태') < lost.index(RETRY)


def single(exe, out, retry_first):
    slot = copied_slot(out)
    disk = slot/'save.json'
    game = Terminal([exe,'--fast','--mute'], slot, out/'terminal.json', 160, 42)
    try:
        continue_game(game)
        pick(game,'반납 나루의 물자국을 살핀다')
        game.expect('반납함에서 물비늘등을 몰아낸다.*선택:')
        safe = disk.read_bytes()
        season = read(disk)['world']['season']
        assert season['node']=='pier'
        book = read(exe.parent/'Content/season/ch16.ko.json')
        field_name = book['nodes'][season['node']]['title']
        drink_and_lose(game, field_name, True)
        assert disk.read_bytes()==safe
        if retry_first:
            game.send('1\r','안내된 현장으로 재도전')
            game.expect(re.escape(field_name)+'.*반납함에서 물비늘등을 몰아낸다.*선택:')
            assert disk.read_bytes()==safe
            # 재시도 전투 화면이 다시 보유 1개를 제시하고 실제 사용을 허용해야 한다.
            drink_and_lose(game, field_name, False)
            game.send('2\r','같은 기록의 정착지로')
            game.expect(r'원하시는 행동.*0\. 임무 종료.*선택:')
            game.send('0\r','정상 종료');game.expect('정말로 게임을 종료')
            game.send('1\r','안전 기록 저장');game.expect('게임을 종료합니다')
        else:
            game.send('0\r','패배 화면의 종료')
            assert wait(game.proc.process,5000)==0, '패배 화면의 0으로 종료되지 않았습니다.'
        assert disk.read_bytes()==safe and read(disk)['inventory'].count('무미야')==1
        return dict(start=game.start,end=stamp(),location=field_name,offered_hp=1,offered_mp=1,
                    restored_potions=1,final_sha256=digest(disk),retry=retry_first)
    finally:
        game.finish(True)


def targets(game):
    # 같은 종 두 마리의 수치가 우연히 같을 때도 화살표의 줄 번호로 구분한다.
    view = game.expect(TARGET+r'.*?물비늘등 \(체력: \d+, 공격력: \d+\).*?물비늘등 \(체력: \d+, 공격력: \d+\)')
    rows = MONSTER.findall(view)
    assert len(rows)==2 and sum(bool(cursor) for cursor,_,_ in rows)==1, rows
    return [(int(hp),int(attack)) for _,hp,attack in rows], next(i for i,(cursor,_,_) in enumerate(rows) if cursor)


def two_targets(exe, out):
    slot = copied_slot(out);disk=slot/'save.json'
    with tempfile.TemporaryDirectory(prefix='teamrpg-dual-') as tmp:
        # 격리한 게시본에서는 인원수만 2로 고정한다. 원래 앱과 카탈로그에는 쓰지 않는다.
        publish = Path(tmp)/'game'
        shutil.copytree(exe.parent,publish)
        catalog = publish/'Content/monsters.json'
        model = read(catalog)
        encounter = next(e for e in model['encounters'] if e['id']=='pier-ripple')
        assert encounter['count']=={'min':1,'max':1}
        encounter['count']={'min':2,'max':2}
        write(catalog,model)
        game = Terminal([publish/exe.name,'--fast','--mute'],slot,out/'terminal.json',160,42)
        try:
            continue_game(game)
            pick(game,'반납 나루의 물자국을 살핀다')
            game.expect('반납함에서 물비늘등을 몰아낸다.*선택:')
            safe=disk.read_bytes()
            pick(game,'반납함에서 물비늘등을 몰아낸다')
            stats,first=targets(game);assert first==0
            game.send('\x1b[B','살아 있는 두 번째 적으로 이동');assert targets(game)==(stats,1)
            for key,label in [('\x1b','Esc 단독'),('0\r','기존 0번')]:
                game.send('\r','두 번째 대상 확정');action=game.expect('대상 다시 선택')
                assert '다음 행동 ·' in action and '0 / Esc' in action
                game.send(key,label+'으로 대상 변경');assert targets(game)==(stats,1)
                assert disk.read_bytes()==safe
            game.send('\r','같은 대상 재확정');game.expect('대상 다시 선택')
            game.send('3\r','물약 목록');game.expect('0. 돌아가기')
            game.send('2\r','실제 행동 한 번 진행')
            game.expect(RETRY+r'.*0\. 종료');game.send('0\r','패배 화면에서 종료')
            assert wait(game.proc.process,5000)==0 and disk.read_bytes()==safe
            return dict(start=game.start,end=stamp(),synthetic_count=2,retained_zero_based_index=1,stats=stats)
        finally:
            game.finish(True)


def main():
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('exe',type=Path);cli.add_argument('output',type=Path)
    args=cli.parse_args();exe=args.exe.resolve();out=args.output.resolve()
    out.mkdir(parents=True,exist_ok=False)
    assert digest(SOURCE)==SOURCE_SHA
    catalog=exe.parent/'Content/monsters.json'
    before=digest(catalog)
    report={'fixture_sha256':SOURCE_SHA,'catalog_sha256':before,'start':stamp()}
    report['retry_then_town']=single(exe,out/'retry',True)
    report['defeat_exit']=single(exe,out/'exit',False)
    report['fixed_multi']=two_targets(exe,out/'multi')
    assert digest(SOURCE)==SOURCE_SHA and digest(catalog)==before
    report['end']=stamp();write(out/'result.json',report)
    print('PASS solo auto-target, potion Esc, retry destination, defeat 1/2/0, restored potion, two-target Esc/0')


if __name__=='__main__':
    main()
