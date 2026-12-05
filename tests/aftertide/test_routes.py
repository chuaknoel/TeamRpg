import unittest

from routes import Routes


class ReachabilityChecks(unittest.TestCase):
    def graph(self, exit_from_loop):
        finish={'id':'finish','to':'done','set':{'c11.done':'yes'}}
        loop=[{'id':'stay','to':'loop'}]
        if exit_from_loop:
            loop.append(finish)
        book={'number':11,'start':'start','end':'done','nodes':{
            'start':{'choices':[finish,{'id':'visit','to':'loop'}]},
            'loop':{'choices':loop},'done':{'choices':[]}}}
        world={'recipient':0,'guideConsent':'public','chapterTwoVerdict':'public','season':{'facts':{'c10.done':'yes'}}}
        return Routes(book,world)

    def test_optional_revisit_with_exit(self):
        graph=self.graph(exit_from_loop=True)
        self.assertEqual([c['id'] for _,c,_ in graph.steps()],['finish'])

    def test_can_catch_a_locked_side_path_even_if_main_path_finishes(self):
        with self.assertRaisesRegex(AssertionError,'종결 불가'):
            self.graph(exit_from_loop=False)


if __name__=='__main__':
    unittest.main()
