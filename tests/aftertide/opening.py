"""빈 슬롯부터 자유 조작까지 기본 대사 속도로 재고 실제 키 입력을 기록한다."""
import argparse
import json
from pathlib import Path
from time import perf_counter

from terminal import Terminal, stamp


def measure(exe, folder, key):
    folder.mkdir(parents=True, exist_ok=False)
    started = perf_counter()
    elapsed = lambda: round((perf_counter() - started) * 1000)
    term = Terminal([exe, '--mute'], folder/'slot', folder/'terminal.json', 100, 36)
    try:
        term.expect(r'2\. 새 게임')
        title_ms = elapsed()
        term.send('2\r', '새 게임')
        term.expect('이름을 입력')
        term.send('유람\r', '같은 이름')
        term.expect('직업을 선택')
        term.send('2\r', '수렵꾼 선택')
        term.expect('아무 키나 누르세요')
        term.send(key, '출발 방식 선택')
        departure = elapsed()
        for _ in range(30):
            scene = term.expect('원하시는 행동|아무 키나 누르세요', timeout=120)
            if '원하시는 행동' in scene:
                break
            term.send('x', '읽은 페이지 넘기기')
        else:
            raise AssertionError('30페이지 안에 정착지 행동을 고를 수 없습니다')
        term.expect('0. 게임 종료')
        menu = elapsed()
        commands = len(term.events)
        term.send('1\r', '정착지 첫 실제 행동 · 상태 보기')
        term.expect('공격력|방어력')
        result = dict(start=term.start, end=stamp(), title_ms=title_ms, town_ms=menu,
                      town_after_departure_ms=menu-departure, first_action_ms=elapsed(),
                      commands_to_town=commands, page_turns=commands-4,
                      default_text_speed=True, key=key)
    finally:
        term.finish(True)
    (folder/'result.json').write_text(json.dumps(result, indent=2, ensure_ascii=False), encoding='utf-8')
    return result


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('exe', type=Path)
    cli.add_argument('evidence', type=Path)
    cli.add_argument('--key', choices=['q', 'g', 'x'], required=True)
    cli.add_argument('--samples', type=int, default=3)
    args = cli.parse_args()
    for run in range(1, args.samples + 1):
        print(measure(args.exe.resolve(), args.evidence/f'run-{run}', args.key), flush=True)
