"""같은 기본 수렵꾼 완주 두 건에서 고정 입력, 첫 전투, 처음 보는 글의 대기를 분리한다."""
import argparse
from collections import Counter
from pathlib import Path

from first_run import read, write


def metrics(folder):
    result=read(folder/'result.json')
    assert result['profile_was_empty'] and not result['profile_injected'] and result['arguments']==[]
    actions=read(folder/'actions.json'); groups={}
    for start,end in ((1,3),(4,10),(11,16),(17,26)):
        samples=[a for a in actions if start<=a['chapter']<=end]
        groups[f'{start}–{end}']=dict(commands=len(samples),kinds=dict(Counter(a['kind'] for a in samples)))
    battle_kinds=('target','battle','battle-page')
    battle=sum(a['kind'] in battle_kinds for a in actions)
    chapters={}
    for n in range(4,27):
        completion=read(folder / f'progress-{n:02}.json')
        chapters[n]=completion['shortest_route']
    opening=result['opening']
    return dict(start=result['start'],end=result['end'],total=result['inputs'],combat=battle,
                outside_combat=result['inputs']-battle,runtime_ms=result['runtime_ms'],
                opening=opening['start'],launch_to_town_ms=opening['title_to_town_ms'],opening_inputs=opening['commands'],
                first_page_ms=opening['full_first_page_ms'],opening_page_turns=opening['page_turns'],
                known_route=chapters,by_segment=groups,legacy=result['legacy'])


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('before',type=Path); p.add_argument('after',type=Path); p.add_argument('report',type=Path)
    a=p.parse_args()
    before,after=metrics(a.before),metrics(a.after)
    assert before['opening']==after['opening'], '같은 서막 선택으로 비교하세요.'
    assert before['legacy']==after['legacy'], '같은 결말의 플레이를 비교하세요.'
    write(a.report, dict(before=before,after=after,notes=[
          '입력은 화면 프롬프트를 감지하면 즉시 보냈다. 전체 시간에는 사람의 읽기·숙고 시간이 포함되지 않는다.',
          '첫 전투의 대상·공격·전투경과 입력은 무작위 출현 구성에 따라 달라져 별도로 센다.',
          '검증자는 원고의 경로를 알고 진행했다. 4~26장 숫자는 선택 결과를 읽은 뒤 고른 완주 가능한 최단 경로다.',
          '무음·속도 옵션을 전달하지 않았다. 시스템 장치에서 실제로 들린 음질은 이 검사로 측정하지 않는다.']))
