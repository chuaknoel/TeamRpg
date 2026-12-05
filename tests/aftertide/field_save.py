"""Reject a real checkpoint, then retry the same field decision with one input."""
import argparse
import json
from pathlib import Path
import re
import shutil

from terminal import Terminal, stamp


def verify(exe, source, out):
    slot = out / 'slot'
    slot.mkdir(parents=True)
    disk = slot / 'save.json'
    original = source.read_bytes()
    shutil.copy2(source, disk)
    assert json.loads(original)['world']['season']['node'] == 'repair'
    game = Terminal([exe.resolve(), '--fast', '--mute'], slot, out / 'terminal.json', 100, 35)
    try:
        game.expect('1. 이어하기')
        game.send('1\r', '5장 수리 직전')
        cases = (
            (r'(\d+)\. 부잔교부터 이어', '선택을 저장하지 못했습니다', 'done'),
            (r'(\d+)\. 다음 장 · 두 번 울리는 장터', '다음 장을 저장하지 못했습니다', 'start'),
        )
        for menu, notice, expected in cases:
            page = game.expect(menu)
            command = re.search(menu, page)[1] + '\r'
            saved = disk.read_bytes()
            with (slot / '.save.lock').open('rb'):
                game.send(command, '저장 잠금 중 선택')
                game.expect(notice)
                page = game.expect(menu)
                assert '탐사를 저장하지 못했습니다' in page
                assert '원하시는 행동' not in page
                assert disk.read_bytes() == saved
            game.send(command, '같은 현장에서 같은 선택 한 번')
            game.expect('지금 할 일')
            state = json.loads(disk.read_bytes())['world']['season']
            assert state['node'] == expected and state['facts']['c5.route'] == 'pontoon'
        game.send('0\r', '정착지')
        game.expect('원하시는 행동')
        game.send('0\r', '종료')
        game.expect('정말로 게임을 종료')
        game.send('1\r', '저장')
        game.expect('게임을 종료합니다')
        final = json.loads(disk.read_bytes())
        assert final['world']['season']['chapter'] == 6
        assert final['player'] == json.loads(original)['player'] and source.read_bytes() == original
    finally:
        game.finish(True)
    result = dict(start=game.start, end=stamp(), same_field_retries=2, commands_per_retry=1)
    (out / 'result.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
    print('PASS 부잔교 수리와 다음 장 진입 · 저장 거절 후 원본 보존, 현장에서 각 1입력 재시도')


if __name__ == '__main__':
    cli = argparse.ArgumentParser()
    cli.add_argument('exe', type=Path)
    cli.add_argument('source', type=Path)
    cli.add_argument('output', type=Path)
    args = cli.parse_args()
    verify(args.exe, args.source, args.output)
