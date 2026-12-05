"""실제로 수락한 저장에서 R 재개, 준비를 저장하고 다시 열어 전달한다."""
import argparse
import json
from pathlib import Path
import re
import shutil

from board import read
from campaign import sha
from terminal import Terminal,has_text,stamp


def run(exe,source,out,qid,method):
    out.mkdir(parents=True,exist_ok=False);slot=out/'slot';slot.mkdir();disk=slot/'save.json';shutil.copy2(source,disk)
    digest=sha(source);original=read(disk);prior=original['world']['requests'];assert prior[qid]=='accepted'
    chapters=exe.parent/'Content/requests'
    q=next(item for f in chapters.glob('*.json') for item in read(f) if item['id']==qid)
    route=next(r for r in q['routes'] if r['id']==method);start=stamp();counts=[]
    def open_phase(label):
        t=Terminal([exe,'--mute','--fast'],slot,out/(label+'.json'),120,40)
        t.expect('1. 이어하기');t.send('1\r','저장 재개');t.expect('0. 정착지로 돌아가기.*선택:')
        count=len(t.events);t.send('r\r','진행한 부탁 직접 열기');view=t.expect('0. 원래 현장으로.*선택:');counts.append(len(t.events)-count)
        assert re.search(r'1\. \[(도움 구하기|전달할 일)\] '+re.escape(q['title']),view),view
        t.send('1\r',q['title']);return t
    t=open_phase('accepted-reopen')
    try:
        view=t.expect('0. 원래 현장으로.*선택:');m=re.search(r'(\d+)\. [^\r\n]*'+re.escape(route['label']),view)
        assert m;t.send(m.group(1)+'\r',route['label']);t.expect('0. 원래 현장으로.*선택:');t.send('1\r',route['action'])
        assert has_text(t.expect('0. 원래 현장으로.*선택:'),route['prepared'])
        stage=read(disk);assert stage['world']['requests']=={**prior,qid:'ready:'+method}
        t.send('0\r','전달 보류');t.expect('현장으로 · ');assert read(disk)==stage
    finally:t.finish(True)
    t=open_phase('ready-reopen')
    try:
        assert has_text(t.expect('0. 원래 현장으로.*선택:'),route['prepared']);t.send('1\r','전달')
        assert has_text(t.expect('0. 원래 현장으로.*선택:'),route['delivered'])
        t.send('0\r','현장 복귀');t.expect('현장으로 · ')
    finally:t.finish(True)
    final=read(disk);assert final['world']['requests']=={**prior,qid:'done:'+method}
    final['world']['requests']=prior;assert final==original and sha(source)==digest and counts==[1,1]
    result=dict(start=start,end=stamp(),quest=qid,method=method,resume_commands=counts,source_sha256=digest,
                active_first=True,other_state_preserved=True)
    (out/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8');print(result)


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__);cli.add_argument('exe',type=Path);cli.add_argument('source',type=Path);cli.add_argument('out',type=Path)
    cli.add_argument('quest');cli.add_argument('method');args=cli.parse_args();run(args.exe.resolve(),args.source,args.out,args.quest,args.method)
