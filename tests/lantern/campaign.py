"""세 가지 실제 M16 결말을 계승해 연속 플레이하고 현장·회고·원본을 대조한다."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import sys

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'aftertide'))
from routes import Routes
from terminal import Terminal,has_text,stamp

POLICIES={
    'token':('3b01884b2b49ed658d5171f54672a045a025e3c8d5ac8369dea162c42a61f7b4','peg',('low','dye','screen','pier')),
    'witness':('2b4f099497651950909db414f549501a838114246a348d84d37ab24045e0c837','note',('heel','seam','rail','raft')),
    'turn':('d725daf5e52a215cc467d95bd27b35b78503ae561b007dac8683342e2aaa0f3a','ferry',('flip','both','echo','pass')),
}
OUTCOMES=('c17.treadle','c18.pattern','c19.signal','c20.light')


def read(path): return json.loads(path.read_text(encoding='utf-8-sig'))


def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()


def loan_source(policy):
    path=HERE/'fixtures'/(policy+'.json')
    assert sha(path)==POLICIES[policy][0],str(path)
    state=read(path)['world']['season']
    assert state['node']=='done' and state['facts']['c16.loan']==policy
    return path


def check_lines(rendered, lines, context):
    witnessed=[]
    visible={l['text'] for l in lines if Routes.matches(l,context)}
    for text in {l['text'] for l in lines}:
        assert has_text(rendered,text)==(text in visible),text
    for line in lines:
        if line['text'] in visible and (line.get('when') or line.get('unless')):
            witnessed.append(line['text'])
    return witnessed


def current_scene(game,book,state,graph,presentation):
    node=book['nodes'][state.node]
    heading=f"[제{book['number']}장 · {book['title']}] {node['title']}"
    view=game.expect(re.escape(heading)+'.*선택:')
    view=view[view.rindex(heading):]
    context={**graph.context,**dict(state.flags)}
    seen=check_lines(view,node['lines'],context)
    if presentation:
        signals=check_lines(view,presentation.get('signals',[]),context)
        seen.extend(signals)
        prefix = '이곳에서더할일·' if re.search(r'\d+\. 다음 장 ·',view) else '지금할일·'
        normalized=''.join(view.split());goal=prefix+''.join(node['goal'].split())
        assert goal in normalized,goal
        visible=[l for l in node['lines'] if Routes.matches(l,context)]
        if visible:
            first=''.join(visible[0]['text'].split())[:12]; assert normalized.index(prefix)<normalized.index(first)
    options={c['label']:i for c,(i,_) in graph.options(state)}
    for label,index in options.items(): assert has_text(view,f'{index}. {label}'),(state.node,label)
    for c in node['choices']:
        if c['label'] not in options: assert not has_text(view,c['label']),(state.node,c['label'])
        elif presentation:
            assert has_text(view,c['label']+' [장 마침]')==(f"c{book['number']}.done" in c.get('set',{})),c['id']
    return seen


def residents(game,content,book,state,context,direct):
    # 새 결정 또는 16장의 실제 선택을 언급하는 질문을 해당 주민에게 묻는다.
    number=book['number'];prefix=f'c{number}.'
    relevant=[];locked_names=[]
    for source in sorted((content/'residents').glob('*.json')):
        for p in read(source):
            if p['afterChapter']>number:
                locked_names.append(p['name']);continue
            for i,q in enumerate(p['questions'],1):
                keys=set(k for l in q['reply'] for f in ('when','unless') for k in l.get(f,{}))
                if any(k.startswith(prefix) for k in keys) or number==17 and 'c16.loan' in keys:
                    relevant.append((p,i,q))
    if not relevant:return [],None
    access=None
    if direct:
        # 해당 장의 결말을 실제로 언급하는 주민을 우선해 지정한다.
        first=next(((p,i,q) for p,i,q in relevant if any(any(k.startswith(prefix) for k in l.get('when',{}))
                   and Routes.matches(l,context) for l in q['reply'])),relevant[-1])
        p,i,q=first;before=len(game.events)
        game.send('n '+p['name']+'\r','이름으로 현장에서 직접 대화');entered=game.expect('다른 사람 찾기')
        assert has_text(entered,p['greeting']) and '[정착지 사람들]' not in entered
        actions=len(game.events)-before;assert actions==1
        game.send(str(i)+'\r',q['label']);direct_lines=check_lines(game.expect('다른 사람 찾기'),q['reply'],context)
        game.send('0\r','같은 현장으로 직접 복귀');game.expect('현장으로 · '+re.escape(book['nodes'][state.node]['title'])+'.*선택:')
        name=locked_names[0] if locked_names else '없는주민'
        game.send('n '+name+'\r','잠겼거나 없는 주민 이름 입력');unavailable=game.expect('현장으로 · '+re.escape(book['nodes'][state.node]['title'])+'.*선택:')
        assert '지금 만날 수 있는 이름이' in unavailable
        access=dict(name=p['name'],input_count=actions,return_count=1,blocked=name,known_locked=bool(locked_names),lines=direct_lines)
    game.send('n\r','현장에서 주민에게');game.expect('이름 또는 번호')
    witnessed=[]
    for count,(p,index,q) in enumerate(relevant):
        if count: game.send('l\r','사람 목록');game.expect('이름 또는 번호')
        game.send(p['name']+'\r',p['name']);game.expect('다른 사람 찾기')
        game.send(str(index)+'\r',q['label']);text=game.expect('다른 사람 찾기')
        lines=check_lines(text,q['reply'],context)
        witnessed.append(dict(person=p['name'],question=q['id'],lines=lines))
    game.send('0\r','같은 현장으로');game.expect('현장으로 · '+re.escape(book['nodes'][state.node]['title'])+'.*선택:')
    return witnessed,access


def run(exe,output,policy,last,source=None,with_board=False,extras=False):
    archive=loan_source(policy);source=source or archive
    initial=read(source);season=initial['world']['season'];first=season['chapter']+1
    assert first>=17 and first<=last<=20 and season['facts']['c16.loan']==policy
    assert season['facts'][f'c{first-1}.done']=='yes'
    start_hash=sha(source);output.mkdir(parents=True,exist_ok=False);slot=output/'slot';slot.mkdir()
    disk=slot/'save.json';shutil.copy2(source,disk);books=exe.parent/'Content/season'
    prior=initial;history=[];t=Terminal([exe,'--mute','--fast'],slot,output/'terminal.json',138,43)
    try:
        t.expect(r'1\. 이어하기');t.send('1\r','직전 장의 실제 기록으로 이어하기')
        for n in range(first,last+1):
            book=read(books/f'ch{n:02}.ko.json');before=prior;start=stamp()
            layout=exe.parent/f'Content/presentation/ch{n:02}.json';presentation=read(layout) if layout.exists() else None
            next_prompt=t.expect(r'\d+\. 다음 장 · '+re.escape(book['title']))
            select=re.search(r'(\d+)\. 다음 장 · '+re.escape(book['title']),next_prompt).group(1)
            t.send(select+'\r',f'{n}장 진입')
            graph=Routes(book,before['world']);direct=graph.steps()
            targets={OUTCOMES[n-17]:POLICIES[policy][2][n-17]}
            if n==17:
                targets['c17.arrival']=POLICIES[policy][1]
                targets['c17.measure']='shoe' if policy=='witness' else 'foot'
            if n==18:targets['c18.test']='block' if policy=='witness' else 'wash'
            if n==19:targets['c19.view']='bank' if policy=='token' else 'deck'
            if n==20:targets['c20.station']='float' if policy=='witness' else 'bank'
            if extras:
                key,value=(('c17.sample','edge'),('c18.stamp','wave'),('c19.bow','bird'),('c20.kept','thread'))[n-17]
                targets[key]=value
            steps=graph.steps(targets);assert len(direct)<=3,(n,len(direct))
            def checkpoint(state):
                data=read(disk);old=before['world'];world=data['world']
                assert world['season']=={'chapter':n,'node':state.node,'facts':{**old['season']['facts'],**dict(state.flags)}}
                assert {k:v for k,v in world.items() if k!='season'}=={k:v for k,v in old.items() if k!='season'}
                for key in ('player','inventory','purchased','weapon','armor'):assert data[key]==before[key],key
                return data
            scenes=current_scene(t,book,graph.start,graph,presentation);checkpoint(graph.start)
            task=None
            if with_board:
                from board import act
                task=act(t,exe.parent/'Content',disk,n,policy,1 if policy=='witness' else 0)
                # 장 진행은 그대로 유지되고 허용된 부탁 진행만 새 대조 기준에 합친다.
                before={**before,'world':{**before['world'],'requests':read(disk)['world']['requests']}}
            original=disk.read_bytes();t.send('98765\r','잘못된 번호');t.expect('화면에 표시된 번호');assert disk.read_bytes()==original
            decisions=[];retries=[];previous=graph.start
            for i,opt,state in steps:
                if extras:
                    for other,(index,to) in graph.options(previous):
                        if to==previous and other['id'] not in retries:
                            saved_before=disk.read_bytes();t.send(str(index)+'\r',other['label'])
                            current_scene(t,book,previous,graph,presentation)
                            assert disk.read_bytes()==saved_before;retries.append(other['id'])
                if opt.get('set',{}).get(f'c{n}.done')=='yes':
                    old_bytes=disk.read_bytes();t.send('v '+str(i)+'\r','결정 전 미리보기');t.expect(r'\[미리보기\]');assert disk.read_bytes()==old_bytes
                assert not opt.get('battle'),opt
                t.send(str(i)+'\r',opt['label']);scenes+=current_scene(t,book,state,graph,presentation)
                prior=checkpoint(state);decisions.append(opt['id']);previous=state
            assert state.node==book['end']
            locked=disk.read_bytes();context={**graph.context,**dict(state.flags)}
            voices,access=residents(t,exe.parent/'Content',book,state,context,presentation is not None);assert disk.read_bytes()==locked
            t.send('0\r','정착지');t.expect('원하시는 행동');t.send('14\r','진행 기록 회고')
            menu=t.expect('0. 정착지로 돌아가기');assert f"{n}. {book['title']}" in menu
            assert not re.search(rf'\b{n+1}\. ',menu)
            t.send(str(n)+'\r',f'{n}장 회고 본문');view=t.expect('0. 정착지로 돌아가기')
            review=book['review'];assert has_text(view,review['body']); recap=check_lines(view,review.get('details',[]),context)
            t.send('0\r','회고 닫기');t.expect('원하시는 행동');assert disk.read_bytes()==locked
            shutil.copy2(disk,output/f'chapter{n}.json')
            history.append(dict(chapter=n,start=start,end=stamp(),nodes=len(graph.parent),shortest=len(direct),
                decisions=decisions,first_completion_decisions=next(i for i,(_,_,s) in enumerate(steps,1) if s.node==book['end']),
                safe_wrong_choices=retries,targets=targets,prior_facts=len(before['world']['season']['facts']),
                conditional_scene=scenes,resident_questions=voices,direct_resident=access,conditional_recap=recap,task=task,save_sha256=sha(disk)))
            if n<last:t.send('10\r','같은 슬롯의 현재 현장으로 돌아간다')
        t.send('0\r','게임 종료');t.expect('정말로 게임을 종료');t.send('1\r','정상 저장 종료');t.expect('게임을 종료합니다')
        assert read(disk)==prior
    finally:t.finish(True)
    assert sha(source)==start_hash and sha(archive)==POLICIES[policy][0]
    result=dict(start=t.start,end=stamp(),exe=str(exe),policy=policy,source_sha256=start_hash,
                m16_original_sha256=sha(archive),source=str(source),unmodified_archive=True,single_process=True,chapters=history)
    (output/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(f"{policy}: {first}~{last}장 · {result['start']}~{result['end']}")


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__);cli.add_argument('exe',type=Path);cli.add_argument('output',type=Path)
    cli.add_argument('policy',choices=POLICIES);cli.add_argument('--last',type=int,default=20);cli.add_argument('--source',type=Path)
    cli.add_argument('--with-board',action='store_true');cli.add_argument('--extras',action='store_true');args=cli.parse_args()
    run(args.exe.resolve(),args.output,args.policy,args.last,args.source,args.with_board,args.extras)
