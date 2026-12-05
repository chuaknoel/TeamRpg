"""Synthesize the early journey's six soundscapes using the game's existing PCM writer."""
import math
import random
from make_finale_ambience import OUT, RATE, strike, texture, write


def rustle(track, start, duration, volume, seed, softness):
    noise = random.Random(seed)
    filtered = 0.0
    for index in range(round(duration * RATE)):
        phase = index / (duration * RATE)
        filtered += softness * (noise.uniform(-1, 1) - filtered)
        track[round(start * RATE) + index] += volume * math.sin(math.pi * phase)**2 * filtered


def room(seed):
    return texture(seed, .004, .055, .26)


def make_hearth():
    track = texture(301, .008, .18, .47)
    rng = random.Random(310)
    for i in range(36):
        rustle(track, rng.uniform(.35, 11.4), rng.uniform(.02, .09), rng.uniform(.06, .28), i, .63)
    strike(track, 4.8, 469, .10, .10, [(1,.7),(2.12,.15)])
    write('inn-hearth.wav', track)


def make_archive():
    track = room(302)
    for i, start in enumerate((1.0, 3.95, 7.45, 9.8)):
        rustle(track, start, .53, .44, i+10, .52)
        rustle(track, start+.32, .39, .32, i+20, .72)
        strike(track, start+.76, 121, .07, .05, [(1,.9),(1.8,.12)])
    write('archive-pages.wav', track)


def make_canal():
    track = texture(303,.003,.115,.51)
    for start, pitch in ((.8,700),(2.7,593),(3.1,714),(6.0,625),(8.9,532),(10.7,640)):
        for delay, volume in ((0,.22),(.16,.062),(.37,.018)):
            strike(track, start+delay, pitch, volume, .077, [(1,.80),(2.71,.23)], -760)
    write('canal-drip.wav', track)


def make_oven():
    track = texture(304,.003,.12,.56)
    for i, start in enumerate((1.15, 5.25, 8.4)):
        rustle(track, start, .85, .44, i+40, .21)
        strike(track, start+.91, 106, .18, .12, [(1,.8),(2.42,.3)])
    write('bakery-oven.wav', track)


def make_bell():
    track = room(305)
    for start, volume in ((2.15,.19),(3.14,.14),(8.2,.16)):
        strike(track, start, 407, volume, .72, [(1,.75),(2.56,.25),(4.29,.11)])
    write('market-bell.wav', track)


def make_oars():
    track = texture(306,.012,.20,.55)
    for i,start in enumerate((1.0,3.65,6.30,8.95)):
        strike(track, start, 148, .17, .13, [(1,.65),(2.10,.19)], -28)
        rustle(track, start+.18, 1.16, .55, i+50, .32)
        rustle(track, start+1.22, .30, .20, i+60, .6)
    write('ferry-oars.wav', track)


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    for sound in (make_hearth, make_archive, make_canal, make_oven, make_bell, make_oars):
        sound()
