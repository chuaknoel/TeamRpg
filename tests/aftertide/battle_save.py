"""선택 조우에서 승리한 직후 저장이 실패해도 재저장하면 전투 직전 상태여야 한다."""
import argparse
import ctypes
from ctypes import wintypes
import hashlib
import json
from pathlib import Path
import re
import shutil

from terminal import Terminal, stamp

kernel = ctypes.WinDLL('kernel32', use_last_error=True)
kernel.CreateFileW.argtypes = [wintypes.LPCWSTR, wintypes.DWORD, wintypes.DWORD, ctypes.c_void_p,
                               wintypes.DWORD, wintypes.DWORD, wintypes.HANDLE]
kernel.CreateFileW.restype = wintypes.HANDLE
kernel.CloseHandle.argtypes = [wintypes.HANDLE]

def verify(exe, source, out):
    out.mkdir(parents=True, exist_ok=False)
    slot = out/'slot'
    slot.mkdir()
    disk = slot/'save.json'
    original = source.read_bytes()
    shutil.copy2(source, disk)
    game = Terminal([exe.resolve(),'--fast','--mute'],slot,out/'terminal.json',120,40)
    lock = None
    success = False
    try:
        game.expect('1. 이어하기')
        game.send('1\r','이어하기')
        choice = game.expect(r'\d+\. 반납 나루의 물자국을 살핀다')
        game.send(re.search(r'(\d+)\. 반납 나루의 물자국',choice)[1]+'\r','나루로')
        menu = game.expect(r'\d+\. 반납함에서 물비늘등을 몰아낸다')
        before = json.loads(disk.read_bytes())
        assert before['world']['season']['node']=='pier' and 'c16.pier' not in before['world']['season']['facts']
        game.send(re.search(r'(\d+)\. 반납함에서 물비늘등',menu)[1]+'\r','선택 조우')
        game.expect('공격할 몬스터를 선택|3. 특수행동')
        lock = kernel.CreateFileW(str(slot/'.save.lock'),0x80000000,0,None,3,0,None)
        if lock == ctypes.c_void_p(-1).value:
            lock=None
            raise ctypes.WinError(ctypes.get_last_error())
        for _ in range(100):
            page = game.expect('공격할 몬스터를 선택|특수행동|계속하려면 아무 키|전투 전 물품과 능력치|패배했습니다')
            if '전투 전 물품과 능력치' in page: break
            assert '패배했습니다' not in page
            if '공격할 몬스터를 선택' in page: game.send('\r','표적')
            elif '특수행동' in page: game.send('1\r','기본 공격')
            else: game.send('x','전투 경과')
        else: raise AssertionError('저장 실패 복구 누락')
        assert '축하합니다! 전투에서 승리' in game.raw
        kernel.CloseHandle(lock);lock=None
        game.expect('원하시는 행동')
        game.send('0\r','종료')
        game.expect('정말로 게임을 종료')
        game.send('1\r','복원된 메모리 상태 저장')
        game.expect('게임을 종료합니다|게임이 종료되었습니다')
        assert json.loads(disk.read_bytes())==before and source.read_bytes()==original
        success=True
    finally:
        if lock is not None:kernel.CloseHandle(lock)
        game.finish(not success)
    result=dict(start=game.start,end=stamp(),source_sha256=hashlib.sha256(original).hexdigest(),
                before=before['player'],all_saved_values_restored=True)
    (out/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print('PASS 승리 직후 저장 충돌 · 자원 및 조사 기록 전체 복구')

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('exe',type=Path);p.add_argument('source',type=Path);p.add_argument('output',type=Path)
    a=p.parse_args();verify(a.exe,a.source,a.output)
