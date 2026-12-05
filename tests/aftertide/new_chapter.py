"""복사한 개발 빌드에 시험 장 파일 하나만 추가하고 기존 완료 슬롯에서 회고까지 진행한다."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import tempfile

from play import read, test_chapter

def verify(exe, source, output):
    state = read(source)['world']['season']
    chapter = state['chapter'] + 1
    prefix = f'c{chapter}.'
    with tempfile.TemporaryDirectory() as temp:
        build = Path(temp)/'build'
        shutil.copytree(exe.parent, build)
        game = build/exe.name
        content = build/'Content'
        books = content/'season'
        assert len(list(books.glob('ch*.ko.json'))) == chapter-4
        node = {'title':'도착 종','goal':'두 사람 중 누구에게 종을 건넬지 고른다.','lines':[{'text':'나룻배에서 종 하나가 돌아왔다.'}],'choices':[]}
        for owner,name in [('inn','여관 주인'),('porter','짐꾼')]:
            node['choices'].append({'id':owner,'label':name+'에게 맡긴다','to':'done','set':{prefix+'keeper':owner,prefix+'done':'yes'}})
        book=dict(number=chapter,title='시험 나루',start='start',end='done',completionFacts=[prefix+'keeper'],
                  facts={prefix+'keeper':['inn','porter'],prefix+'done':['yes']},
                  nodes={'start':node,'done':{'title':'종을 맡은 사람','goal':'정착지로 돌아간다.','lines':[{'text':'새 주인이 저녁 종을 울린다.'}],'choices':[]}},
                  review={'body':'돌아온 종을 맡겼다.','details':[{'text':'짐꾼이 종을 받았다.','when':{prefix+'keeper':'porter'}}]})
        (books/f'ch{chapter:02}.ko.json').write_text(json.dumps(book,ensure_ascii=False),encoding='utf-8')
        assert game.read_bytes()==exe.read_bytes() and (build/'TeamRpg.dll').read_bytes()==(exe.parent/'TeamRpg.dll').read_bytes()
        test_chapter(game,source,output,chapter,{prefix+'keeper':'porter'},1)
        assert read(output/'result.json')['reviewed']
        print('PASS 장 JSON 하나 추가 · 기존 실행 파일/중앙 회고 원고로 새 장과 회고 확인',
              hashlib.sha256((build/'TeamRpg.dll').read_bytes()).hexdigest())

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('exe',type=Path);p.add_argument('source',type=Path);p.add_argument('output',type=Path)
    a=p.parse_args();verify(a.exe,a.source,a.output)
