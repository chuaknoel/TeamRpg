"""Rebuild the original river ambiences from deterministic synthesis; no sampled recordings."""
import math
from pathlib import Path
import random
import struct
import wave


RATE = 22050
SECONDS = 12
OUT = Path(__file__).resolve().parents[1] / 'Content' / 'media' / 'ambience'


def texture(seed, low, high, gain):
    """Filtered noise in a slowly moving band represents water rubbing along the bank."""
    randoms = random.Random(seed)
    smooth = broad = 0.0
    result = []
    for index in range(RATE * SECONDS):
        t = index / RATE
        noise = randoms.uniform(-1, 1)
        smooth += low * (noise - smooth)
        broad += high * (noise - broad)
        swell = .65 + .21 * math.sin(2 * math.pi * t / 4.2) + .11 * math.sin(2 * math.pi * t / 1.83)
        result.append(gain * swell * (broad - smooth))
    return result


def strike(track, start, frequency, gain, decay, partials, glide=0.0):
    """Short resonances supply the sound of a timber joint or a small landing bell."""
    offset = round(start * RATE)
    length = min(len(track)-offset, int(decay*7*RATE))
    for index in range(length):
        t = index / RATE
        env = (1-math.exp(-t/.009)) * math.exp(-t/decay)
        phase = 2*math.pi*(frequency*t+glide*t*t/2)
        track[offset+index] += gain * env * sum(a*math.sin(r*phase) for r,a in partials)


def write(name, track):
    envelope = lambda t: min(1.0, t/.35, (SECONDS-t)/.6)
    pcm = bytearray()
    for index, value in enumerate(track):
        level = max(-.65, min(.65, value)) * envelope(index/RATE)
        pcm.extend(struct.pack('<h', round(level*32767)))
    with wave.open(str(OUT / name), 'wb') as sound:
        sound.setparams((1,2,RATE,0,'NONE','not compressed'))
        sound.writeframes(pcm)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    shore = texture(2101,.009,.26,.72)
    for t,pitch in [(1.8,420),(4.6,368),(8.1,451),(9.8,395)]:
        strike(shore,t,pitch,.081,.105,[(1,.8),(1.46,.16)],-170)
    write('landing-water.wav',shore)
    raft = texture(2102,.012,.16,.65)
    for t,pitch in [(1.3,163),(1.68,203),(4.7,149),(7.35,180),(7.72,140),(10.25,155)]:
        strike(raft,t,pitch,.22,.18,[(1,.72),(1.91,.32),(3.15,.11)],-32)
    write('raft-timber.wav',raft)
    relay = texture(2103,.011,.19,.52)
    for t,pitch,level in [(1.7,554,.14),(4.2,415,.10),(7.6,554,.14),(10.0,415,.10)]:
        strike(relay,t,pitch,level,.56,[(1,.80),(2.37,.17),(3.94,.045)])
    write('relay-bell.wav',relay)


if __name__ == '__main__':
    main()
