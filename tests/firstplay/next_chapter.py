"""Check the shape of a completed field and the effect of Enter with a real M16 slot."""
import argparse
import json
from pathlib import Path
import re
import shutil
import sys

tests = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(tests / 'aftertide'))
from terminal import Terminal, stamp


def run(exe, output, legacy):
    output.mkdir(parents=True,exist_ok=False)
    slot = output/'slot'
    slot.mkdir()
    disk = slot/'save.json'
    archived = tests/'lantern/fixtures/token.json'
    initial = archived.read_bytes()
    shutil.copy2(archived, disk)
    game = Terminal([exe],slot,output/'console.json',180,46)
    try:
        game.expect('1. 이어하기')
        game.send('1\r','16장 완료 슬롯 불러오기')
        menu=game.expect(r'\d+\. 다음 장 · 일곱 번째 발판.*선택:',40)
        match=re.search(r'(\d+)\. 다음 장 · 일곱 번째 발판', menu)
        choices_before=len(re.findall(r'(?m)^\s*\d+\. ',menu[:match.start()]))
        assert disk.read_bytes()==initial
        if not legacy:
            assert choices_before==0 and 'Enter' in menu[match.end():match.end()+24]
            assert '이곳에서 더 할 일' in menu
        game.send('\r','완료 현장에서 Enter')
        if legacy:
            game.expect('화면에 표시된 번호를 입력하세요')
            assert disk.read_bytes()==initial
            game.send(match[1]+'\r','화면에서 다음 장 번호 찾아 이동')
        game.expect(r'제17장 · 일곱 번째 발판.*선택:',40)
        state = json.loads(disk.read_bytes())['world']['season']
        assert state['chapter']==17 and state['node']=='start'
        assert state['facts']==json.loads(initial)['world']['season']['facts']
        entered = disk.read_bytes()
        game.send('\r','미완료 현장의 빈 입력은 선택하지 않음')
        game.expect('화면에 표시된 번호를 입력하세요')
        assert disk.read_bytes()==entered
        game.send('0\r','현장 나가기')
        game.expect('원하시는 행동')
        game.send('0\r','종료')
        game.expect('정말로 게임을 종료')
        game.send('1\r','저장 후 종료')
        game.expect('게임을 종료합니다')
    finally:
        game.finish()
    result=dict(start=game.start,end=stamp(),legacy=legacy,preceding_numbered_options=choices_before,
                advance_inputs=2 if legacy else 1,first_enter_advances=not legacy,source_intact=archived.read_bytes()==initial)
    (output/'result.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    print(json.dumps(result))


if __name__=='__main__':
    cli=argparse.ArgumentParser()
    cli.add_argument('exe',type=Path)
    cli.add_argument('output',type=Path)
    cli.add_argument('--legacy',action='store_true')
    args=cli.parse_args()
    run(args.exe.resolve(),args.output.resolve(),args.legacy)
