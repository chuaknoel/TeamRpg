"""주민 부탁의 방법 한 가지를 수락·준비·전달하고 두 번 재기동해 확인한다."""
import argparse
import json
from pathlib import Path
import re
import shutil

from terminal import Terminal, has_text, stamp


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def run(exe, source, out, request_id, method_id):
    out.mkdir(parents=True,exist_ok=False);slot=out/'slot';slot.mkdir()
    disk=slot/'save.json';shutil.copy2(source,disk);before=read(disk)
    quest=next(q for q in read(exe.parent/'Content/requests.ko.json') if q['id']==request_id)
    route=next(r for r in quest['routes'] if r['id']==method_id)
    people={p['id']:p['name'] for file in (exe.parent/'Content/residents').glob('*.json') for p in read(file)}
    original=before['world'].get('requests',{})
    assert request_id not in original
    start=stamp()

    def verify(stage):
        data=read(disk);assert data['version']==4
        assert data['world']['requests']=={**original,request_id:stage}
        assert {k:v for k,v in data['world'].items() if k!='requests'}=={k:v for k,v in before['world'].items() if k!='requests'}
        for k in ('player','inventory','purchased','weapon','armor'): assert data[k]==before[k]
        shutil.copy2(disk,out/(stage.replace(':','-')+'.json'))

    def launch(phase,person):
        t=Terminal([exe,'--mute','--fast'],slot,out/f'{phase}-terminal.json',140,40)
        t.expect('1. 이어하기');t.send('1\r','같은 기록으로 재개');t.expect('0. 정착지로 돌아가기')
        t.send('n\r','현장 주민 목록');t.expect('이름 또는 번호');t.send(people[person]+'\r',people[person]);t.expect('R. 주민 부탁')
        return t

    def select(t,text):
        screen=t.expect('선택:')
        number=re.search(r'(\d+)\. '+re.escape(text),screen)
        assert number,(text,screen)
        t.send(number.group(1)+'\r',text)

    def open_request(t):
        t.send('r\r','부탁과 후일담');select(t,quest['title'])

    t=launch('receive',quest['issuer'])
    try:
        open_request(t);t.expect('나중에 다시 온다');t.send('0\r','한 차례 수락을 보류')
        t.expect('다른 사람 찾기');assert read(disk)==before
        open_request(t);select(t,'부탁을 맡는다');t.expect('부탁을 맡았다');verify('accepted')
    finally:t.finish(True)
    t=launch('prepare',route['helper'])
    try:
        open_request(t);select(t,route['label']);select(t,route['action']);t.expect('에게 전하자');verify('ready:'+method_id)
    finally:t.finish(True)
    t=launch('deliver',quest['issuer'])
    try:
        open_request(t);select(t,'이대로 전하고 부탁을 마친다');text=t.expect('다른 사람 찾기')
        assert has_text(text,route['delivered']);verify('done:'+method_id)
        after=disk.read_bytes()
        for person,echo in route['echoes'].items():
            t.send('l\r','주민 목록');t.expect('이름 또는 번호');t.send(people[person]+'\r',people[person])
            assert has_text(t.expect('다른 사람 찾기'),echo),(person,echo)
        assert disk.read_bytes()==after
    finally:t.finish(True)
    result=dict(start=start,end=stamp(),task=request_id,method=method_id,source_version=before['version'],
                version=4,restarts=2,echoes=list(route['echoes']),wallet_and_story_unchanged=True)
    (out/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False))


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__);cli.add_argument('exe',type=Path);cli.add_argument('source',type=Path)
    cli.add_argument('output',type=Path);cli.add_argument('request');cli.add_argument('method');args=cli.parse_args()
    run(args.exe.resolve(),args.source,args.output,args.request,args.method)
