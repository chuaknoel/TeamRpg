"""M2의 실제 v1 완료 기록에서 시작해 같은 프로세스와 슬롯으로 최신 장까지 진행한다."""
import argparse
from collections import deque
import hashlib
import json
from pathlib import Path
import re
import shutil

from routes import Routes
from terminal import Terminal, has_text, stamp


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def route(book, world, goal):
    old=world.get('season',{}).get('facts',{})
    fixed=dict(old,first='crown' if world['recipient']==0 else 'family',guide=world['guideConsent'],
               verdict=world['chapterTwoVerdict'])
    start=(book['start'], ())
    queue=deque([start]);parent={start:None}
    while queue:
        state=queue.popleft();node,flaglist=state;flags=dict(flaglist)
        if node==book['end'] and all(flags.get(k)==v for k,v in goal.items()):
            path=[]
            while parent[state] is not None:
                state,index,choice=parent[state]
                path.append((index,choice))
            return list(reversed(path))
        options=[c for c in book['nodes'][node]['choices'] if Routes.matches(c,{**fixed,**flags})]
        for index,choice in enumerate(options,1):
            changes=choice.get('set',{})
            if choice.get('battle') or any(k in goal and goal[k]!=v for k,v in changes.items()): continue
            updated={**flags,**changes}
            if 'c4.report' in changes:
                updated['c4.contact']='family' if fixed['guide']=='family' else ('call' if fixed['guide']=='public' and changes['c4.report']=='rollcall' else 'none')
            target=(choice['to'],tuple(sorted(updated.items())))
            if target not in parent:
                parent[target]=(state,index,choice);queue.append(target)
    raise AssertionError((book['number'],goal,'완주 경로 없음'))


def run(exe, source, out, last):
    out.mkdir(parents=True,exist_ok=False);slot=out/'slot';slot.mkdir()
    disk=slot/'save.json'; shutil.copy2(source,disk);shutil.copy2(source,out/'original-v1.json')
    before=read(disk); digest=hashlib.sha256(source.read_bytes()).hexdigest()
    assert before['version']==1 and before['world']['chapterTwoStep']==4
    public=before['world']['chapterTwoVerdict']=='public';consent='public' if public else 'family'
    story=read(exe.parent/'Content/chapter3.ko.json')
    detail=[];keep={4,10,last};query='sidepath' if public else 'sluice'
    game=Terminal([exe,'--fast','--mute'],slot,out/'terminal.json',140,48)
    try:
        game.expect('1. 이어하기');game.send('1\r','M2 v1 원본 이어하기')
        game.expect(re.escape(story['scenes']['entryPublic' if public else 'entrySealed'][:32]))
        for key in (query,'signal','rescue'):
            puzzle=story['puzzles'][key];index=puzzle['correct']
            game.expect(re.escape(puzzle['options'][index-1][:15]));game.send(str(index)+'\r',key)
        game.expect('정착지로 돌아가기');game.send('1\r','공개 범위를 직접 질문')
        game.expect('정착지로 돌아가기');game.send(('1' if public else '2')+'\r','본인에게 되읽기')
        game.expect('제3장 완료');game.send('0\r','3장 종료');game.expect('원하시는 행동')
        state=read(disk)
        assert state['world']['guideConsent']==consent and state['player']==before['player']
        shutil.copy2(disk,out/'chapter03.json')
        detail.append(dict(chapter=3,at=stamp(),format=state['version'],route=query,consent=consent))
        game.send('10\r','첫 후속 장')
        for number in range(4,last+1):
            book=read(exe.parent/f'Content/season/ch{number:02}.ko.json')
            if number>4:
                prompt=game.expect(r'\d+\. 다음 장 · '+re.escape(book['title']))
                key=re.search(r'(\d+)\. 다음 장 · '+re.escape(book['title']),prompt).group(1)
                game.send(key+'\r',f'{number}장 진입')
            game.expect(re.escape(book['nodes'][book['start']]['title']))
            goals={4:{'c4.report':'rollcall' if public else 'sealed'},
                   10:{'c10.trip':'direct' if public else 'walk','c10.custody':'town' if public else 'rotate'}}
            if not public and number==10:
                goals[10].update({'c10.pier':'yes','c10.kitchen':'yes','c10.post':'yes'})
            steps=route(book,state['world'],goals.get(number,{}))
            carried=state['world'].get('season',{}).get('facts',{})
            for index,choice in steps:
                game.expect(re.escape(choice['label'][:12]));game.send(str(index)+'\r',choice['label'])
                game.expect(re.escape(book['nodes'][choice['to']]['title']))
            state=read(disk);world=state['world'];facts=world['season']['facts']
            assert world['season']['node']==book['end'] and facts[f'c{number}.done']=='yes'
            assert all(facts.get(k)==v for k,v in carried.items()) and world['guideConsent']==consent
            assert all(facts.get(k)==v for k,v in goals.get(number,{}).items())
            detail.append(dict(chapter=number,at=stamp(),format=state['version'],decisions=len(steps),carry=len(carried)))
            if number in keep: shutil.copy2(disk,out/f'chapter{number:02}.json')
        game.send('0\r','정착지');game.expect('원하시는 행동');game.send('14\r','완주 후 최근 장 회고')
        listing=game.expect('0. 정착지로 돌아가기');assert f'{last}. '+book['title'] in listing
        game.send(str(last)+'\r','마지막 장 회고');page=game.expect('0. 정착지로 돌아가기')
        recap=book.get('review') or read(exe.parent/'Content/recap.ko.json')[last-1]
        assert has_text(page,recap['body'])
        game.send('0\r','정착지로');game.expect('원하시는 행동');game.send('0\r','종료')
        game.expect('정말로 게임을 종료');game.send('1\r','최종 저장');game.expect('게임을 종료합니다|게임이 종료되었습니다')
        assert read(disk)==state and hashlib.sha256(source.read_bytes()).hexdigest()==digest
    finally:
        game.finish(True)
    report=dict(start=game.start,end=stamp(),source=str(source),sha256=digest,hero=before['player']['name'],
                consent=consent,same_slot_and_process=True,chapters=detail)
    (out/'result.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print(f"{report['hero']} {report['start']} ~ {report['end']} · 3~{last}장 완료")


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__);cli.add_argument('exe',type=Path);cli.add_argument('v1',type=Path)
    cli.add_argument('out',type=Path);cli.add_argument('--last',type=int,required=True);args=cli.parse_args()
    run(args.exe.resolve(),args.v1,args.out,args.last)
