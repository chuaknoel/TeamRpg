"""정착지 15와 현장 N을 통해 실제 주민 이름·질문·조건부 응답을 대조한다."""
import argparse
import json
from pathlib import Path
import re
import shutil
from time import perf_counter

from routes import Routes
from terminal import Terminal, has_text, stamp


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def probe(exe, root, source=None, field=False):
    root.mkdir(parents=True,exist_ok=False)
    slot=root/'slot'
    slot.mkdir()
    if source:
        shutil.copy2(source, slot/'save.json')
    profiles=[person for file in sorted((exe.parent/'Content/residents').glob('*.json')) for person in read(file)]
    assert len(profiles)>=2
    game=Terminal([exe,'--mute','--fast'],slot,root/'terminal.json',80,24)
    results=[]
    try:
        if source:
            game.expect(r'1\. 이어하기');game.send('1\r','이어하기')
            game.expect('0. 정착지로 돌아가기')
            if not field:
                game.send('0\r','정착지로');game.expect('15. 주민과 대화')
        else:
            assert not field
            for prompt, answer in [('2. 새 게임','2\r'),('이름을 입력','유람\r'),('직업을 선택','2\r'),('아무 키나','q')]:
                game.expect(prompt);game.send(answer,prompt)
            game.expect('15. 주민과 대화')
        disk=slot/'save.json'
        before=read(disk)
        world=before['world']
        state=world.get('season')
        completed=state['chapter'] if state else 0
        if state and state['facts'].get(f'c{completed}.done')!='yes': completed-=1
        facts=dict(state['facts']) if state else {}
        if world.get('recipient') is not None: facts['first']='crown' if world['recipient']==0 else 'family'
        if world.get('guideConsent') is not None: facts['guide']=world['guideConsent']
        if world.get('chapterTwoVerdict') is not None: facts['verdict']=world['chapterTwoVerdict']
        def enter():
            game.send('n\r' if field else '15\r','현장 N' if field else '정착지 15')
            return game.expect('이름 또는 번호 · 0. 원래 장소로')
        start=len(game.events); tick=perf_counter()
        listing=enter()
        elapsed=round((perf_counter()-tick)*1000)
        count=len(game.events)-start
        assert '[정착지 사람들]' in listing and count==1
        visible=[p for p in profiles if p['afterChapter']<=completed]
        assert {p['name'] for p in visible}>={'모란','도겸'}
        assert all((p['name']+' · ' in listing)==(p in visible) for p in profiles)
        search_checked=False
        if 'F 검색어' in listing:
            game.send('f 없는직업\r','일치하는 주민 없는 검색')
            game.expect('일치하는 주민이 없습니다')
            game.send('f 염색\r','직업으로 검색');filtered=game.expect('이름 또는 번호')
            assert '도겸 · ' in filtered and '모란 · ' not in filtered
            index=next(i for i,p in enumerate(visible,1) if p['name']=='도겸')
            assert f'{index}. 도겸' in filtered
            game.send('모란\r','검색 결과 밖 주민');game.expect('목록의 이름이나 번호')
            game.send('l\r','검색 초기화');game.expect('이름 또는 번호')
            search_checked=True
        game.send('없는주민\r','잘못된 이름');game.expect('목록의 이름이나 번호')
        for i,person in enumerate(visible):
            name=person['name']
            game.send((name if i%2==0 else str(i+1))+'\r',name+'을 이름/번호로 선택')
            prompt=game.expect('다른 사람 찾기')
            assert has_text(prompt,person['greeting'])
            assert all(has_text(prompt,q['label']) for q in person['questions'])
            if i==0:
                game.send('99\r','잘못된 질문');game.expect('질문 번호를 입력')
            for j,question in enumerate(person['questions'],1):
                game.send(str(j)+'\r',question['label']);screen=game.expect('다른 사람 찾기')
                lines=[]
                for line in question['reply']:
                    expected=Routes.matches(line,facts)
                    actual=has_text(screen,line['text'])
                    assert actual==expected,(name,question['id'],line)
                    if actual: lines.append(line['text'])
                assert lines
                results.append(dict(person=name,question=question['id'],lines=len(lines)))
            if i<len(visible)-1:
                game.send('l\r','다른 사람 목록으로');game.expect('이름 또는 번호')
        game.send('0\r','원래 장소로')
        if field:
            book=read(exe.parent/f"Content/season/ch{state['chapter']:02}.ko.json")
            game.expect('현장으로 · '+re.escape(book['nodes'][state['node']]['title']))
            game.expect('0. 정착지로 돌아가기')
        else:
            game.expect('15. 주민과 대화')
        assert read(disk)==before
    finally:
        game.finish(True)
    result=dict(start=game.start,end=stamp(),complete=completed,source='현장' if field else '정착지',
                entry_commands=count,entry_ms=elapsed,size=[80,24],people=[p['name'] for p in visible],
                questions=results,original_save_equal=True,search_checked=search_checked)
    (root/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False))


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('exe',type=Path);cli.add_argument('evidence',type=Path)
    cli.add_argument('--source',type=Path);cli.add_argument('--field',action='store_true')
    args=cli.parse_args();probe(args.exe.resolve(),args.evidence,args.source,args.field)
