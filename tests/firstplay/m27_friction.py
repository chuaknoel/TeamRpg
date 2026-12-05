"""실제 Windows 콘솔에서 장비·물약 번호 교정, 부탁 검색과 현장 미리보기를 확인한다."""
import argparse
from pathlib import Path
import re
import shutil
import traceback

from first_run import Walk, digest, has_text, read, stamp, write


ITEM_PROMPT = '장착·해제할 아이템 번호'
BOARD_END = r'0\. 원래 현장으로.*선택:'
ARM = '낡은 짧은 활'


def leave_town(game):
    game.see(r'원하시는 행동.*0\. (게임|임무) 종료.*선택:', 12)
    game.press('0\r', '정상 종료')
    game.see('정말로 게임을 종료', 12)
    game.press('1\r', '슬롯 저장 후 종료')
    game.see('게임을 종료합니다', 12)


def inventory(exe, out):
    (out/'slot').mkdir(parents=True)
    game = Walk(exe, out)
    try:
        game.begin('quick')
        disk = game.slot/'save.json'
        original = read(disk)
        assert original['player']['job'] == '수렵꾼' and original['weapon'] is None
        game.press('2\r', '인벤토리 열기')
        initial = game.see(ITEM_PROMPT, 12)
        assert ARM in initial and '패디드 아머' in initial and '[E]' not in initial
        start = len(game.inputs)
        game.press('9\r', '범위 밖 장비 번호')
        invalid = game.see(ITEM_PROMPT + '|엔터 누르면 계속', 12)
        assert '엔터 누르면 계속' not in invalid and ITEM_PROMPT in invalid, invalid
        assert has_text(invalid, '표시된 번호를 입력하세요') and '[E]' not in invalid
        game.press('1\r', '고친 번호로 바로 장착')
        equipped = game.see(ITEM_PROMPT + '|엔터 누르면 계속', 12)
        assert has_text(equipped, ARM+' 장착 (공격력 21, 방어력 6)'), equipped
        assert has_text(equipped, '[E]'+ARM) and ITEM_PROMPT in equipped
        game.press('1\r', '같은 번호로 바로 해제')
        restored = game.see(ITEM_PROMPT + '|엔터 누르면 계속', 12)
        assert has_text(restored, ARM+' 해제 (공격력 18, 방어력 6)'), restored
        assert ARM in restored and '[E]' not in restored and ITEM_PROMPT in restored
        assert 'Esc' in restored
        game.press('\x1b', '인벤토리에서 Esc 한 번으로 정착지로')
        keys = [e['key'].strip() for e in game.inputs[start:]]
        assert keys == ['9', '1', '1', '\x1b']
        leave_town(game)
        assert read(disk) == original, '장착과 해제를 취소한 최종 저장의 상태가 달라짐'
        return dict(start=game.t.start, end=stamp(), inputs=keys, equipped_attack=21,
                    restored_attack=18, restored_weapon=read(disk)['weapon'], unchanged_after_undo=True)
    finally:
        game.finish()


def listed(screen):
    rows = re.findall(r'(?m)^[ \t]*(\d+)\. (\[[^\]\r\n]+\] [^\r\n]+)', screen)
    assert rows, screen
    return [(number, title.strip()) for number,title in rows]


def potion_shop(exe, out):
    (out/'slot').mkdir(parents=True)
    game = Walk(exe, out)
    try:
        game.begin('quick')
        disk = game.slot/'save.json'
        before = read(disk)
        game.press('3\r', '상점 열기')
        game.choose('잡화 상점')
        game.choose('아이템 구매')
        prompt = '구매할 물약 번호:'
        menu = game.see(prompt, 12)
        assert has_text(menu, '1. 엘릭서 - 1000 G') and before['player']['gold'] == 0
        game.press('99\r', '없는 물약 번호')
        assert '그런 번호는 목록에 없소' in game.see(prompt, 12)
        game.press('1\r', '고친 번호로 바로 엘릭서 선택')
        assert has_text(game.see(prompt, 12), '엘릭서 구매에 1000 G가 부족합니다.')
        game.press('\x1b', '잔액 부족 후 Esc 한 번으로 잡화 상점에 복귀')
        assert '아이템 판매' in game.see(r'0\. 돌아가기.*선택:', 12)
        game.press('\x1b', '상점 목록으로')
        game.choose('나가기')
        leave_town(game)
        after = read(disk)
        for key in ('player', 'inventory', 'purchased'):
            assert after[key] == before[key], key
        return dict(corrected_choice='1', missing_gold=1000, exit_keys=1)
    finally:
        game.finish()


def board(exe, out, source):
    (out/'slot').mkdir(parents=True)
    disk = out/'slot/save.json'
    checksum = digest(source)
    shutil.copyfile(source, disk)
    season = read(disk)['world']['season']
    book = read(exe.parent/f"Content/season/ch{season['chapter']:02}.ko.json")
    field = book['nodes'][season['node']]['title']
    quests = {q['id']:q for q in read(exe.parent/'Content/requests.ko.json')}
    game = Walk(exe, out)
    try:
        game.see(r'1\. 이어하기', 12); game.press('1\r', '이전 기록 이어하기')
        game.see(re.escape(field)+'.*선택:', 12)
        game.press('R\r', '현재 현장에서 주민 부탁 열기')
        all_rows = listed(game.see(BOARD_END, 12))
        game.press('F 도겸\r', '도겸이 참여하는 부탁 검색')
        filtered = listed(game.see(BOARD_END, 12))
        assert len(all_rows)>len(filtered)>=2, (all_rows,filtered)
        first = next(number for number,title in filtered if '새벽 한 바퀴' in title)
        second = next(number for number,title in filtered if '빛이 없어도 찾는 천' in title)
        assert first!=second
        game.press(first+'\r', '첫 번째 부탁 자세히')
        offer = game.see(BOARD_END, 12)
        assert '부탁을 맡는다' in offer and has_text(offer, quests['quiet-wheel']['offer'])
        before = len(game.inputs)
        game.press('L\r', '같은 검색 결과로 한 번에 복귀')
        returned = game.see(r'\[현장 주민 부탁\].*'+BOARD_END+'|표시된 번호를 입력하세요', 12)
        assert 'L. 검색 결과로' in offer and '[현장 주민 부탁]' in returned, (offer, returned)
        assert listed(returned)==filtered and len(game.inputs)-before==1
        game.press(first+'\r', '같은 부탁을 다시 열기')
        assert '검색 결과로 (Esc)' in game.see(BOARD_END, 12)
        game.press('\x1b', 'Enter 없이 검색 결과로')
        assert listed(game.see(BOARD_END, 12)) == filtered
        game.press(second+'\r', '보존된 번호로 두 번째 부탁 자세히')
        other = game.see(BOARD_END, 12)
        assert '부탁을 맡는다' in other and 'L. 검색 결과로' in other
        assert has_text(other, quests['dye-label']['offer'])
        before = len(game.inputs)
        game.press('0\r', '두 번째 상세에서 원래 현장으로')
        place = game.see('현장으로 · '+re.escape(field)+'.*선택:', 12)
        assert '[현장 주민 부탁]' not in place and len(game.inputs)-before==1
        assert digest(disk)==checksum, '검색 및 상세 왕복 중 슬롯이 변경됨'
        game.press('R\r', '다시 게시판 열기'); assert listed(game.see(BOARD_END,12))==all_rows
        game.press('F 도겸\r', '같은 검색어 확인'); assert listed(game.see(BOARD_END,12))==filtered
        game.press('L\r', '검색 목록에서 전체 목록 열기'); assert listed(game.see(BOARD_END,12))==all_rows
        game.press('0\r', '게시판에서 원래 현장으로'); game.see('현장으로 · '+re.escape(field)+'.*선택:',12)
        game.press('0\r', '정착지로 돌아가기')
        leave_town(game)
        assert digest(disk)==checksum and digest(source)==checksum, '원본 또는 종료 슬롯 해시가 변경됨'
        return dict(start=game.t.start,end=stamp(),source=str(source),field=field,filtered=filtered,
                    original_sha256=checksum,final_sha256=digest(disk),detail_to_filtered_inputs=1,
                    detail_to_field_inputs=1,full_list_restored=True)
    finally:
        game.finish()


def field_preview(exe, out):
    source = Path(__file__).resolve().parents[1]/'lantern/fixtures/token.json'
    slot = out/'slot'
    slot.mkdir(parents=True)
    disk = slot/'save.json'
    shutil.copyfile(source, disk)
    before = disk.read_bytes()
    game = Walk(exe, out)
    try:
        game.see(r'1\. 이어하기', 12)
        game.press('1\r', '16장 완료 지점 이어하기')
        field = game.see(r'다음 장 · .*선택:', 12)
        next_number = re.search(r'(\d+)\. 다음 장 · ', field)[1]
        for key in ('\r', '0\r', '\x1b'):
            game.press('V 99\r', '없는 번호를 미리 보기')
            choices = game.see('미리 볼 번호', 12)
            assert next_number+'. 다음 장' in choices, choices
            game.press(key, '번호 교정에서 취소')
            game.see('선택:', 12)
            assert disk.read_bytes() == before, '취소하며 다음 장을 저장함'
        for prefix in ('', 'V '):
            game.press('V\r', '번호를 보며 미리보기')
            game.see('미리 볼 번호', 12)
            game.press(prefix+next_number+'\r', '다음 장 번호를 미리보기로만 사용')
            preview = game.see(r'\[미리보기\].*선택:', 12)
            assert '다음 장' in preview and disk.read_bytes() == before
        game.press('\r', '일반 현장에서 다음 장 진행을 명시적으로 선택')
        game.see(r'제17장.*선택:', 12)
        assert read(disk)['world']['season']['chapter'] == 17
        game.press('0\r', '정착지로 이동')
        town = game.see('원하시는 행동.*선택:', 12)
        goal = re.search(r'12\. 지금 할 일로 · ([^\r\n]+)', town)[1].strip()
        current = disk.read_bytes()
        game.press('6\r', '정착지 야전수첩 열기')
        journal = game.see('사건철 열기.*선택:', 12)
        assert has_text(journal, '현재 목표 · '+goal), journal
        assert '제1장' in journal and disk.read_bytes() == current
        game.press('0\r', '야전수첩에서 정착지로')
        leave_town(game)
        return dict(start=game.t.start, end=stamp(), next_number=next_number,
                    corrected_without_saving=True, journal_goal=goal)
    finally:
        game.finish()


def main():
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('exe',type=Path)
    cli.add_argument('output',type=Path,help='아직 없는 새 증거 디렉터리')
    cli.add_argument('--source',type=Path,default=Path(__file__).resolve().parents[1]/'finale/fixtures/pier.json',
                     help='도겸의 두 부탁이 아직 남은 실제 11~25장 계승 슬롯')
    args=cli.parse_args();exe=args.exe.resolve();out=args.output.resolve()
    out.mkdir(parents=True,exist_ok=False)
    report={'start':stamp(), 'assembly_sha256':digest(exe.with_suffix('.dll'))}
    failed=[]
    for name, check, extra in [('inventory',inventory,()), ('potion_shop',potion_shop,()),
                               ('board',board,(args.source.resolve(),)), ('preview',field_preview,())]:
        try:
            report[name]=check(exe, out/name, *extra)
            print('PASS',name,flush=True)
        except Exception as exc:
            failed.append(name)
            report[name]={'error':repr(exc)}
            print('FAIL',name,flush=True)
            traceback.print_exc()
    report['end']=stamp()
    write(out/'result.json', report)
    return bool(failed)


if __name__=='__main__':
    raise SystemExit(main())
