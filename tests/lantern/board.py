"""현장 R의 노출 조건과 수락·준비·전달을 실제 키 입력으로 검사한다."""
import argparse
import json
from pathlib import Path
import re
import shutil
import sys
from time import perf_counter

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'aftertide'))
from terminal import Terminal,has_text,stamp

NEW={17:{'token':'split-token','witness':'shift-witness','turn':'return-cradle'},
     18:'wash-edge',19:'shadow-seat',20:'fog-tail'}


def read(path):return json.loads(path.read_text(encoding='utf-8-sig'))


def act(t,content,disk,number,policy,method=0,save_parts=None,quest_id=None):
    before=read(disk);world=before['world'];s=world['season'];facts=s['facts']
    complete=s['chapter'] if facts.get(f"c{s['chapter']}.done")=='yes' else s['chapter']-1
    books=content;region=read(books/f"season/ch{s['chapter']:02}.ko.json")['nodes'][s['node']]['title']
    all_people={p['id']:p for f in sorted((books/'residents').glob('*.json')) for p in read(f)}
    quests=read(books/'requests.ko.json')+[q for f in sorted((books/'requests').glob('*.json')) for q in read(f)]
    wanted=quest_id or (NEW[number][policy] if number==17 else NEW[number])
    q=next(q for q in quests if q['id']==wanted);route=q['routes'][method];title=q['title']
    prior=world.get('requests',{}); assert q['id'] not in prior
    ctx={**facts,'guide':world['guideConsent'],'verdict':world['chapterTwoVerdict'],'first':'crown' if world['recipient']==0 else 'family'}

    def allowed(item):
        parties={item['issuer']}|{r['helper'] for r in item['routes']}
        return (item.get('afterChapter',0)<=complete and all(ctx.get(k)==v for k,v in item.get('when',{}).items())
                and all(all_people[id]['afterChapter']<=complete for id in parties))

    def board_menu():return t.expect('0. 원래 현장으로.*선택:')

    def select_by(view,label):
        choose=re.search(r'(\d+)\. [^\r\n]*'+re.escape(label),view);assert choose,(label,view)
        t.send(choose.group(1)+'\r',label)

    def back():t.expect('현장으로 · '+re.escape(region)+'.*선택:')

    def state(stage):
        now=read(disk);assert now['version']==4
        assert now['world']['requests']=={**prior,wanted:stage},now['world']['requests']
        assert {k:v for k,v in world.items() if k!='requests'}=={k:v for k,v in now['world'].items() if k!='requests'}
        for k in ('player','inventory','purchased','weapon','armor'): assert now[k]==before[k]
        if save_parts:shutil.copy2(disk,save_parts/(stage.replace(':','-')+'.json'))

    original=disk.read_bytes();start=stamp();old_count=len(t.events);tick=perf_counter()
    t.send('r\r','현장 주민 부탁으로 바로');menu=board_menu()
    ms=round((perf_counter()-tick)*1000);commands=len(t.events)-old_count
    assert commands==1 and '[현장 주민 부탁]' in menu
    assert disk.read_bytes()==original
    eligible=[];hidden=[]
    for item in quests:
        shown=allowed(item) and not prior.get(item['id'],'').startswith('done:')
        assert has_text(menu,item['title'])==shown,(item['title'],shown)
        (eligible if shown else hidden).append(item['id'])
    select_by(menu,title);offer=board_menu();assert has_text(offer,q['offer'])
    t.send('0\r','수락을 보류하고 원래 현장으로');back();assert disk.read_bytes()==original
    t.send('r\r','같은 현장에서 다시 열기');select_by(board_menu(),title)
    select_by(board_menu(),'부탁을 맡는다');methods=board_menu();state('accepted')
    assert has_text(methods,route['label']);select_by(methods,route['label'])
    action=board_menu();assert has_text(action,route['scene']);select_by(action,route['action'])
    ready=board_menu();state('ready:'+route['id']);assert has_text(ready,route['prepared'])
    select_by(ready,'에게 전하고 부탁을 마친다');end_menu=board_menu();state('done:'+route['id'])
    assert has_text(end_menu,route['delivered'])
    listing=end_menu[end_menu.rindex('[현장 주민 부탁]'):];assert not has_text(listing,title)
    t.send('0\r','전달 후 원래 현장으로');back()
    locked=disk.read_bytes();t.send('n\r','도움을 준 주민 후일담');t.expect('이름 또는 번호')
    for i,(id,line) in enumerate(route['echoes'].items()):
        if i:t.send('l\r','다른 주민');t.expect('이름 또는 번호')
        name=all_people[id]['name'];t.send(name+'\r',name)
        assert has_text(t.expect('다른 사람 찾기'),line),(id,line)
    t.send('0\r','후일담 후 현장으로');back();assert disk.read_bytes()==locked
    return dict(start=start,end=stamp(),entry_commands=commands,entry_ms=ms,quest=wanted,method=route['id'],
                eligible=eligible,hidden=hidden,echoes=list(route['echoes']),cancel_and_return_same=True,other_state_preserved=True)


def run(exe,source,out,number,method):
    from campaign import sha
    checksum=sha(source);out.mkdir(parents=True,exist_ok=False);slot=out/'slot';slot.mkdir();disk=slot/'save.json';shutil.copy2(source,disk)
    s=read(disk)['world']['season'];t=Terminal([exe,'--mute','--fast'],slot,out/'terminal.json',120,40)
    try:
        t.expect('1. 이어하기');t.send('1\r','실제 저장 불러오기');t.expect('0. 정착지로 돌아가기.*선택:')
        result=act(t,exe.parent/'Content',disk,number,s['facts']['c16.loan'],method,save_parts=out)
        t.send('0\r','정착지');t.expect('원하시는 행동');t.send('0\r','종료');t.expect('정말로 게임을 종료');t.send('1\r','저장 종료');t.expect('게임을 종료합니다')
    finally:t.finish(True)
    assert sha(source)==checksum;result.update(source=str(source),source_sha256=checksum)
    (out/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8');print(result['quest'],result['method'],result['end'])


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__);cli.add_argument('exe',type=Path);cli.add_argument('source',type=Path);cli.add_argument('out',type=Path)
    cli.add_argument('chapter',type=int,choices=NEW);cli.add_argument('method',type=int,choices=[0,1]);args=cli.parse_args()
    run(args.exe.resolve(),args.source,args.out,args.chapter,args.method)
