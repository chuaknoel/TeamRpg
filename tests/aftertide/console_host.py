"""Give the game the console attached to this host even when the parent has redirected handles."""
import subprocess
import sys
with open("CONIN$", "rb", buffering=0) as keys, open("CONOUT$", "wb", buffering=0) as screen:
    raise SystemExit(subprocess.call(sys.argv[1:], stdin=keys, stdout=screen, stderr=screen))
