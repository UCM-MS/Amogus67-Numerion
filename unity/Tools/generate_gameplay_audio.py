"""Render the original Numerion interface and gameplay cues to mono PCM."""

from array import array
from math import exp, pi, sin
from pathlib import Path
from random import Random
import sys
import wave


RATE = 44100
DESTINATION = Path(__file__).resolve().parents[1] / 'Assets/Lumen/Resources/Audio'
TAU = 2 * pi


def blend(notes, duration):
    """A tuned mallet with an inharmonic, short-lived ceramic overtone."""
    sound = [0.0] * round(duration * RATE)
    for start, pitch, gain, decay in notes:
        frequency = 440 * 2 ** ((pitch - 69) / 12)
        offset = round(start * RATE)
        for i in range(offset, len(sound)):
            t = (i - offset) / RATE
            attack = 1 - exp(-t * 450)
            fundamental = sin(TAU * frequency * t) * exp(-t * decay)
            harmonic = .20 * sin(TAU * 2 * frequency * t) * exp(-t * decay * 1.8)
            ceramic = .12 * sin(TAU * 2.76 * frequency * t) * exp(-t * decay * 4.5)
            sound[i] += gain * attack * (fundamental + harmonic + ceramic)
    return sound


def brush(sound, gain, duration, seed):
    random = Random(seed)
    length = round(duration * RATE)
    filtered = 0.0
    for i in range(length):
        t = i / RATE
        filtered = .81 * filtered + .19 * random.uniform(-1, 1)
        sound[i] += gain * filtered * (1 - exp(-t * 800)) * exp(-t * 75)


def sweep(sound, gain, duration, start, end):
    slope = (end - start) / duration
    for i in range(round(duration * RATE)):
        t = i / RATE
        phase = TAU * (start * t + slope * t * t / 2)
        sound[i] += gain * sin(pi * t / duration) ** 2 * (sin(phase) + .18 * sin(2 * phase))


def write(name, sound, peak):
    # Each cue begins and ends quietly so it can enter the mix without a click.
    edge = round(.014 * RATE)
    for i in range(edge):
        sound[-i - 1] *= sin(pi * i / (2 * edge)) ** 2
    scale = peak / max(abs(sample) for sample in sound)
    pcm = array('h', (round(sample * scale * 32767) for sample in sound))
    if sys.byteorder != 'little':
        pcm.byteswap()
    with wave.open(str(DESTINATION / (name + '.wav')), 'wb') as output:
        output.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        output.writeframes(pcm.tobytes())


def main():
    tap = blend([(0, 74, 1, 65)], .085)
    brush(tap, .45, .048, 3201)
    write('gameplay-tap', tap, .25)

    insight = blend([(0, 74, .72, 15), (.08, 78, .7, 16), (.17, 81, .78, 14),
                     (.28, 86, .64, 11), (.29, 74, .24, 13)], .69)
    write('gameplay-insight', insight, .60)

    reflection = blend([(0, 64, .66, 16), (.11, 62, .75, 13)], .37)
    brush(reflection, .20, .065, 3202)
    write('gameplay-reflection', reflection, .37)

    pickup = blend([(0, 81, 1, 24), (.041, 86, .85, 21), (.092, 90, .42, 15)], .32)
    brush(pickup, .36, .05, 3203)
    write('gameplay-crystal', pickup, .54)

    portal = blend([(.11, 62, .58, 8), (.23, 69, .66, 9), (.37, 74, .70, 8),
                    (.48, 78, .36, 9), (.54, 81, .34, 9)], 1.0)
    sweep(portal, .53, .68, 104, 660)
    sweep(portal, .16, .88, 182, 875)
    write('gameplay-portal', portal, .60)

    greet = blend([(0, 69, .41, 26), (.15, 74, .64, 16)], .41)
    sweep(greet, .55, .13, 392, 532)
    write('gameplay-companion', greet, .43)

    play = blend([(0, 74, .80, 28), (.088, 78, .62, 26), (.165, 81, .85, 20)], .40)
    sweep(play, .22, .14, 587, 790)
    write('gameplay-companion-play', play, .50)

    hatch = blend([(0, 62, .74, 19), (.11, 69, .72, 16), (.21, 74, .72, 14),
                   (.34, 78, .52, 12), (.43, 81, .44, 10), (.48, 86, .57, 9)], .93)
    brush(hatch, .68, .065, 3204)
    write('gameplay-hatch', hatch, .61)


if __name__ == '__main__':
    main()
