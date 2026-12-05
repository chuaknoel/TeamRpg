"""Walk each combination of major closing-arc decisions from the three archived slots."""
import argparse
import json
from pathlib import Path
import sys

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parent / 'aftertide'))
from routes import Routes


def inspect(content):
    keys = ['c21.bowl', 'c22.portion', 'c23.reply', 'c24.return', 'c25.copy', 'c26.legacy']
    chapters = [json.loads((content / 'season' / f'ch{n}.ko.json').read_bytes()) for n in range(21, 27)]
    endings = {}
    depths = {}
    for source in sorted((here / 'fixtures').glob('*.json')):
        original = source.read_bytes()
        world = json.loads(original)['world']
        histories = [world['season']['facts']]
        for book, key in zip(chapters, keys):
            extended = []
            outcomes = book['facts'][key]
            for previous in histories:
                graph = Routes(book, {**world, 'season': {'facts': previous}})
                for outcome in outcomes:
                    steps = graph.steps({key: outcome})
                    assert len(steps) <= 3, (source.stem, key, outcome, len(steps))
                    depths.setdefault((key, outcome), set()).add(len(steps))
                    updated = dict(steps[-1][2].flags)
                    assert updated.keys().isdisjoint(previous), (source.stem, key)
                    extended.append({**previous, **updated})
            histories = extended
        assert len({tuple(h[k] for k in keys) for h in histories}) == 3**len(keys)
        endings[source.stem] = {outcome: sum(h[keys[-1]] == outcome for h in histories)
                                for outcome in chapters[-1]['facts'][keys[-1]]}
        assert source.read_bytes() == original
    return {'endings': endings, 'max_inputs_to_each_decision': {
        f'{k}={v}': max(counts) for (k,v),counts in depths.items()}}


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('content', type=Path)
    parser.add_argument('--report', type=Path)
    args = parser.parse_args()
    result = json.dumps(inspect(args.content), indent=2)
    if args.report:
        args.report.write_text(result, encoding='utf-8')
    print(result)
