"""전 장 완료 슬롯의 복사본을 다음 장으로 이어 실제 키 입력과 재기동을 검증한다."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil

from routes import Routes
from terminal import Terminal, stamp


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def test_chapter(exe, source, output, number, targets, limit, mistake=None, town_next=False):
    output.mkdir(parents=True, exist_ok=False)
    slot = output/'slot'
    slot.mkdir()
    disk = slot/'save.json'
    shutil.copy2(source, disk)
    digest = hashlib.sha256(source.read_bytes()).hexdigest()
    previous = read(disk)
    world = previous['world']
    carry = world['season']['facts']
    assert world['season']['chapter'] == number - 1 and carry[f'c{number-1}.done']=='yes'
    books = exe.parent/'Content/season'
    prior_book = read(books/f'ch{number-1:02}.ko.json')
    assert world['season']['node'] == prior_book['end']
    book = read(books/f'ch{number:02}.ko.json')
    graph = Routes(book, world)
    direct = graph.steps()
    if limit is not None:
        assert len(direct) <= limit, (number,'최단 경로의 선택 횟수',len(direct),limit)
    steps = graph.steps(targets)
    started = stamp()

    def snapshot(node, flags):
        restored = read(disk)
        new_world = restored['world']
        assert {k:v for k,v in new_world.items() if k!='season'} == {k:v for k,v in world.items() if k!='season'}
        assert new_world['season'] == dict(chapter=number,node=node,facts={**carry,**dict(flags)}), new_world['season']
        return restored

    def launch(part):
        game = Terminal([exe, '--fast','--mute'],slot,output/f'terminal-{part}.json',120,40)
        game.expect(r'1\. 이어하기')
        game.send('1\r','이어하기')
        return game

    lines_checked = 0
    checked_mistake = None

    def field(game, node, flags):
        nonlocal lines_checked
        raw=game.expect(re.escape(book['nodes'][node]['title'])+'.*0. 정착지로 돌아가기')
        rendered=''.join(raw.split())
        context={**graph.context,**dict(flags)}
        for line in book['nodes'][node]['lines']:
            if graph.matches(line,context):
                assert ''.join(line['text'].split()) in rendered,(node,line['text'])
                lines_checked+=1

    game = launch(1)
    try:
        page = game.expect(r'\d+\. 다음 장 · '+re.escape(book['title']))
        select = re.search(r'(\d+)\. 다음 장 · '+re.escape(book['title']), page).group(1)
        if town_next:
            game.send('0\r','이전 현장에서 정착지로');game.expect(r'12\. 다음 장으로 · 제'+str(number)+'장')
            game.send('12\r','정착지에서 다음 장으로 바로 이동')
        else:
            game.send(select+'\r','이전 장에서 다음 장으로 이동')
        field(game,book['start'],())
        snapshot(book['start'],())
        original_bytes = disk.read_bytes()
        game.send('98765\r','잘못된 현장 선택')
        game.expect('화면에 표시된 번호')
        assert disk.read_bytes()==original_bytes

        for position, (index, option, state) in enumerate(steps):
            current=steps[position-1][2] if position else graph.start
            if mistake:
                wrong=next(((i,c,s) for c,(i,s) in graph.options(current) if c['id']==mistake),None)
                if wrong is not None:
                    i,c,s=wrong
                    assert s==current,'실패 후 같은 선택으로 돌아오는 경우만 검사합니다.'
                    checkpoint=disk.read_bytes()
                    game.send(str(i)+'\r',c['label'])
                    field(game,current.node,current.flags)
                    assert disk.read_bytes()==checkpoint
                    checked_mistake=mistake
                    mistake=None
            game.send(str(index)+'\r',option['label'])
            field(game,state.node,state.flags)
            snapshot(state.node,state.flags)
            if position == (len(steps)-1)//2:
                game.finish(True)
                game=launch(2)
                field(game,state.node,state.flags)
                snapshot(state.node,state.flags)
                resumed_node=state.node
            if position+1 < len(steps):
                game.expect(re.escape(steps[position+1][1]['label'][:12]))

        next_path=books/f'ch{number+1:02}.ko.json'
        assert mistake is None,('경로에서 지정한 오답 선택을 찾지 못함',mistake)
        if next_path.exists():
            game.expect(r'\d+\. 다음 장 · '+re.escape(read(next_path)['title']))
        game.send('0\r','종결 후 정착지')
        game.expect('원하시는 행동')
        if number>=11:
            game.send('14\r','완료 직후 회고')
            listing=game.expect('0. 정착지로 돌아가기')
            assert f'{number}. '+book['title'] in listing and not re.search(rf'\b{number+1}\. ',listing)
            game.send(str(number)+'\r','이번 장 결정 회고')
            rendered=''.join(game.expect('0. 정착지로 돌아가기').split())
            recap=read(exe.parent/'Content/recap.ko.json')[number-1]
            assert ''.join(recap['body'].split()) in rendered
            written={**graph.context,**dict(steps[-1][2].flags)}
            for line in recap.get('details',[]):
                assert (''.join(line['text'].split()) in rendered)==graph.matches(line,written)
            game.send('0\r','회고에서 정착지로');game.expect('원하시는 행동')
        game.send('0\r','게임 종료')
        game.expect('정말로 게임을 종료');game.send('1\r','최종 저장')
        game.expect('게임을 종료합니다|게임이 종료되었습니다')
    finally:
        game.finish(True)

    final = snapshot(book['end'],steps[-1][2].flags)
    if not any(choice.get('battle') for _,choice,_ in steps):
        for key in ('player','inventory','weapon','armor','purchased'):
            assert previous[key]==final[key], key
    assert hashlib.sha256(source.read_bytes()).hexdigest()==digest
    result=dict(start=started, end=stamp(), chapter=number, title=book['title'], old_sha256=digest,
                original_path=str(source), old_facts_count=len(carry), revealed_to=world['guideConsent'],
                states_checked=len(graph.parent), shortest_decisions=len(direct), actual_decisions=len(steps),
                first_completion_decisions=next(i for i,(_,_,s) in enumerate(steps,1) if s.node==book['end']),
                rendered_lines_checked=lines_checked, mistake=checked_mistake,
                entered_from='정착지 12' if town_next else '이전 현장', reviewed=number>=11,
                invalid_input_unchanged=True,resumed_at=resumed_node, targets=targets,
                played=[choice['id'] for _,choice,_ in steps], saved_scene=book['end'])
    (output/'result.json').write_text(json.dumps(result, ensure_ascii=False, indent=2),encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False),flush=True)


if __name__ == '__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('exe',type=Path)
    cli.add_argument('source',type=Path)
    cli.add_argument('evidence',type=Path)
    cli.add_argument('chapter',type=int)
    cli.add_argument('--target',action='append',default=[],metavar='KEY=VALUE')
    cli.add_argument('--limit',type=int,default=3)
    cli.add_argument('--mistake',metavar='CHOICE_ID')
    cli.add_argument('--town-next',action='store_true')
    args=cli.parse_args()
    test_chapter(args.exe.resolve(),args.source,args.evidence,args.chapter,
                 dict(x.split('=',1) for x in args.target),args.limit,args.mistake,args.town_next)
