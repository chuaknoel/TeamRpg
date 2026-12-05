"""Run the shipped game in a Windows pseudoconsole and retain the actual terminal stream."""
import codecs
import ctypes as C
from ctypes import wintypes as W
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import threading
import time
from datetime import datetime

kernel = C.WinDLL("kernel32", use_last_error=True)

def api(name, result, *args):
    fn = getattr(kernel, name)
    fn.restype = result
    fn.argtypes = args
    return fn

H = W.HANDLE
P = C.c_void_p
ULONG = C.c_size_t
class COORD(C.Structure):
    _fields_ = [("X", C.c_short), ("Y", C.c_short)]

class Startup(C.Structure):
    _fields_ = [("cb", W.DWORD), ("reserved", W.LPWSTR), ("desktop", W.LPWSTR),
                ("title", W.LPWSTR), ("x", W.DWORD), ("y", W.DWORD),
                ("width", W.DWORD), ("height", W.DWORD), ("columns", W.DWORD),
                ("rows", W.DWORD), ("fill", W.DWORD), ("flags", W.DWORD),
                ("show", W.WORD), ("size", W.WORD), ("reserved2", P),
                ("stdin", H), ("stdout", H), ("stderr", H), ("attributes", P)]
class Process(C.Structure):
    _fields_ = [("process", H), ("thread", H), ("pid", W.DWORD), ("tid", W.DWORD)]

pipe = api("CreatePipe", W.BOOL, C.POINTER(H), C.POINTER(H), P, W.DWORD)
open_pty = api("CreatePseudoConsole", C.c_long, COORD, H, H, W.DWORD, C.POINTER(H))
init_attrs = api("InitializeProcThreadAttributeList", W.BOOL, P, W.DWORD, W.DWORD, C.POINTER(ULONG))
update_attrs = api("UpdateProcThreadAttribute", W.BOOL, P, W.DWORD, ULONG, P, ULONG, P, P)
spawn = api("CreateProcessW", W.BOOL, W.LPCWSTR, W.LPWSTR, P, P, W.BOOL, W.DWORD, P,
            W.LPCWSTR, C.POINTER(Startup), C.POINTER(Process))
read = api("ReadFile", W.BOOL, H, P, W.DWORD, C.POINTER(W.DWORD), P)
write = api("WriteFile", W.BOOL, H, P, W.DWORD, C.POINTER(W.DWORD), P)
close = api("CloseHandle", W.BOOL, H)
close_pty = api("ClosePseudoConsole", None, H)
del_attrs = api("DeleteProcThreadAttributeList", None, P)
wait = api("WaitForSingleObject", W.DWORD, H, W.DWORD)
terminate = api("TerminateProcess", W.BOOL, H, W.DWORD)
escapes = re.compile(r"\x1b(?:\[[0-?]*[ -/]*[@-~]|\][^\x07]*(?:\x07|\x1b\\))")

def check(result):
    if not result:
        raise C.WinError(C.get_last_error())

def stamp():
    return datetime.now().astimezone().isoformat(timespec="milliseconds")

def has_text(screen, expected):
    expected = ''.join(expected.split())
    if expected in ''.join(screen.split()):
        return True
    # ConPTY can repaint the final double-cell glyph at a physical row boundary.
    visible = ''
    for row in screen.splitlines():
        if visible and row and ord(row[0]) > 127 and visible[-1] == row[0]:
            row = row[1:]
        visible += row
    return expected in ''.join(visible.split())

class Terminal:
    def __init__(self, args, slot, logfile, columns=100, rows=36):
        a, self.input, self.output, b, self.pty = H(), H(), H(), H(), H()
        check(pipe(C.byref(a), C.byref(self.input), None, 0))
        check(pipe(C.byref(self.output), C.byref(b), None, 0))
        hr = open_pty(COORD(columns, rows), a, b, 0, C.byref(self.pty))
        if hr: raise OSError(hex(hr & 0xffffffff))
        close(a); close(b)
        size = ULONG()
        init_attrs(None, 1, 0, C.byref(size))
        attrs = C.create_string_buffer(size.value)
        check(init_attrs(attrs, 1, 0, C.byref(size)))
        check(update_attrs(attrs, 0, 0x20016, self.pty, C.sizeof(H), None, None))
        startup, self.proc = Startup(), Process()
        startup.cb, startup.attributes = C.sizeof(startup), C.cast(attrs, P)
        cmd = C.create_unicode_buffer(subprocess.list2cmdline([sys.executable, str(Path(__file__).with_name("console_host.py")), *map(str,args)]))
        env = dict(os.environ, TEAMRPG_SAVE_DIR=str(Path(slot).resolve()))
        block = C.create_unicode_buffer("\0".join(f"{k}={v}" for k,v in sorted(env.items())) + "\0")
        check(spawn(None, cmd, None, None, False, 0x80400, block, None, C.byref(startup), C.byref(self.proc)))
        del_attrs(attrs); close(self.proc.thread)
        self.raw = ""
        self.events = []
        self.start = stamp()
        self.logfile = Path(logfile)
        self.cursor = 0
        self.thread = threading.Thread(target=self._read, daemon=True)
        self.thread.start()

    def _read(self):
        buf, n = C.create_string_buffer(65536), W.DWORD()
        dec = codecs.getincrementaldecoder("utf-8")("replace")
        while read(self.output, buf, len(buf), C.byref(n), None) and n.value:
            self.raw += dec.decode(buf.raw[:n.value])

    def expect(self, pattern, timeout=12):
        deadline = time.monotonic() + timeout
        while time.monotonic() < deadline:
            exited = wait(self.proc.process, 0) == 0
            if exited:
                self._drain_output()
            current = escapes.sub("", self.raw[self.cursor:])
            if re.search(pattern, current, re.S):
                return current
            if exited: break
            time.sleep(.025)
        raise AssertionError(f"터미널 대기 실패 {pattern!r}\n" + escapes.sub("",self.raw)[-750:])

    def send(self, keys, note=""):
        self.cursor = len(self.raw)
        self.events.append([stamp(),note,keys])
        data, n = keys.encode(), W.DWORD()
        check(write(self.input, data, len(data), C.byref(n), None))

    def _drain_output(self):
        # The console can still have a final frame queued after its child exits.
        if self.pty:
            close_pty(self.pty)
            self.pty = None
        self.thread.join(2)

    def finish(self, force=False):
        if wait(self.proc.process, 0 if force else 3000) != 0:
            terminate(self.proc.process, 1)
        close(self.input)
        self._drain_output()
        close(self.output); close(self.proc.process)
        self.logfile.parent.mkdir(parents=True,exist_ok=True)
        self.logfile.write_text(json.dumps(dict(start=self.start,end=stamp(),events=self.events,
            terminal=escapes.sub("", self.raw)), ensure_ascii=False,indent=2),encoding="utf-8")
