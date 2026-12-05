"""실제 저장을 기준으로 조건을 적용해 모든 선택 상태의 종결 가능성을 확인한다."""
from collections import defaultdict, deque
from dataclasses import dataclass


@dataclass(frozen=True)
class State:
    node: str
    flags: tuple


class Routes:
    def __init__(self, book, world):
        self.book = book
        self.number = book['number']
        self.prefix = f'c{self.number}.'
        self.context = dict(world['season']['facts'], first='crown' if world['recipient']==0 else 'family',
                            guide=world['guideConsent'], verdict=world['chapterTwoVerdict'])
        self.start = State(book['start'], ())
        self.parent = {self.start: None}
        self.finished = []
        back = defaultdict(set)
        queue = deque([self.start])
        while queue:
            state = queue.popleft()
            if state.node == book['end']:
                flags = dict(state.flags)
                assert flags.get(self.prefix+'done')=='yes', (state, '완료 값 누락')
                assert all(k in flags for k in book.get('completionFacts', [])), (state, '필수 기록 누락')
                self.finished.append(state)
            for option, (index, next_state) in self.options(state):
                back[next_state].add(state)
                if next_state not in self.parent:
                    self.parent[next_state] = (state, index, option['id'])
                    queue.append(next_state)
        # 각 선택 상태에서 종결까지 돌아올 수 있어야 한다. 자유 왕복은 허용한다.
        reaches_end = set(self.finished)
        queue = deque(self.finished)
        while queue:
            for previous in back[queue.popleft()] - reaches_end:
                reaches_end.add(previous)
                queue.append(previous)
        stuck = set(self.parent) - reaches_end
        assert not stuck, f'{self.number}장 종결 불가 상태 · {next(iter(stuck), None)}'

    def options(self, state):
        flags = dict(state.flags)
        context = {**self.context, **flags}
        index = 0
        for option in self.book['nodes'][state.node]['choices']:
            if not self.matches(option,context):
                continue
            index += 1
            changes = option.get('set', {})
            assert all(k.startswith(self.prefix) for k in changes), (self.number, changes)
            next_flags = tuple(sorted({**flags, **changes}.items()))
            yield option, (index, State(option['to'], next_flags))

    @staticmethod
    def matches(item, context):
        return (all(context.get(k) == v for k,v in item.get('when', {}).items()) and
                not any(k in context and (v=='*' or context[k]==v) for k,v in item.get('unless', {}).items()))

    def steps(self, targets=None):
        targets = targets or {}
        end = next((s for s in self.finished if all(dict(s.flags).get(k)==v for k,v in targets.items())), None)
        assert end is not None, (self.number, '도달할 수 없는 결말', targets)
        steps = []
        state = end
        while self.parent[state] is not None:
            previous, index, key = self.parent[state]
            option = next(c for c in self.book['nodes'][previous.node]['choices'] if c['id']==key)
            steps.append((index,option,state))
            state = previous
        return list(reversed(steps))
