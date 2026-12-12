"""Render the two synchronized stems of the original Numerion Chronicle score."""

from array import array
from functools import lru_cache
from math import cos, exp, pi, sin, sqrt, tau
from pathlib import Path
from random import Random
from sys import byteorder
import wave


RATE = 24000
BEAT = 0.5
BAR = 4
SCORE = (
    (38, (57, 60, 64)), (34, (53, 57, 60)), (41, (57, 60, 67)), (36, (55, 62, 64)),
    (38, (57, 62, 65)), (34, (57, 60, 65)), (43, (55, 62, 65)), (33, (57, 61, 64)),
    (34, (58, 62, 65)), (36, (55, 60, 64)), (38, (57, 64, 65)), (41, (57, 60, 67)),
    (43, (58, 62, 67)), (34, (57, 62, 65)), (33, (55, 61, 64)), (33, (57, 61, 67)),
)
MOTIF = (
    ((.5, 74, .80), (1.5, 77, .48), (2.25, 76, .62), (3.25, 72, .52)),
    ((0, 69, .76), (1.25, 72, .72), (2.5, 77, .93)),
    ((.25, 79, .67), (1.25, 77, .58), (2, 72, 1.35)),
    ((0, 74, .62), (1.0, 76, .86), (2.25, 79, .48), (3, 76, .65)),
    ((0, 74, .80), (1.0, 77, .48), (1.75, 81, .91), (3, 76, .68)),
    ((0, 77, 1.08), (1.5, 72, .72), (2.5, 69, 1.05)),
    ((0, 67, .6), (.75, 70, .48), (1.5, 74, .62), (2.5, 77, .95)),
    ((.25, 76, .76), (1.25, 73, .75), (2.75, 69, .87)),
)
FRAMES = round(len(SCORE) * BAR * BEAT * RATE)
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"


@lru_cache(maxsize=96)
def instrument(voice, pitch, length):
    duration = length * BEAT
    attack, release = {"glass": (.008, .27), "bow": (.11, .32), "pulse": (.018, .11), "lead": (.031, .19)}[voice]
    hz = 440 * 2 ** ((pitch - 69) / 12)
    samples = array("f")
    for frame in range(round((duration + release) * RATE)):
        t = frame / RATE
        onset = sin(min(1, t / attack) * pi / 2) ** 2
        tail = cos(min(1, max(0, (t - duration) / release)) * pi / 2) ** 2
        phase = tau * hz * t
        if voice == "glass":
            tone = sin(phase) * exp(-t * 3.8) + .26 * sin(phase * 2.008) * exp(-t * 9)
            tone += .10 * sin(phase * 3.986) * exp(-t * 17)
        elif voice == "bow":
            tone = .48 * sin(phase * .997) + .52 * sin(phase * 1.004 + .43) + .16 * sin(phase * 2.004)
        elif voice == "pulse":
            tone = (sin(phase) + .28 * sin(phase * 2) + .13 * sin(phase * 3)) * exp(-t * 4.6)
        else:
            phase += .09 * sin(tau * 4.9 * t) * min(1, 4 * t)
            tone = sin(phase) + .32 * sin(phase * 2) + .19 * sin(phase * 3) * exp(-t * 5)
        samples.append(tone * onset * tail)
    return samples


def percussion(kind):
    noise = Random(81351 + kind)
    smooth = 0.0
    samples = array("f")
    duration = (.30, .18, .09)[kind]
    for frame in range(round(duration * RATE)):
        t = frame / RATE
        white = noise.uniform(-1, 1)
        smooth += .22 * (white - smooth)
        tone = (
            sin(tau * (52 * t + 1.7 * (1 - exp(-t * 35)))) * exp(-t * 16) + .13 * smooth * exp(-t * 32)
            if kind == 0 else
            (sin(tau * 151 * t) * .30 + .57 * smooth + .22 * (white - smooth)) * exp(-t * 25)
            if kind == 1 else
            (white - smooth) * exp(-t * 59)
        )
        samples.append(tone * (1 - exp(-t * 700)) * min(1, (duration - t) * 140))
    return samples


def place(stem, at, samples, gain, pan=0):
    left = gain * sqrt((1 - pan) / 2)
    right = gain * sqrt((1 + pan) / 2)
    start = round(at * BEAT * RATE)
    for index, sample in enumerate(samples, start):
        cursor = index % FRAMES * 2
        stem[cursor] += sample * left
        stem[cursor + 1] += sample * right


def note(stem, voice, at, pitch, length, gain, pan=0):
    samples = instrument(voice, pitch, length)
    place(stem, at, samples, gain, pan)
    if voice in ("glass", "lead"):
        place(stem, at + .375, samples, gain * .17, -pan)
        place(stem, at + .75, samples, gain * .08, -pan * .65)


def write(stem, name):
    assert max(abs(value) for value in stem) < .95
    data = array("h", (round(value * 32767) for value in stem))
    if byteorder != "little":
        data.byteswap()
    with wave.open(str(OUTPUT / f"numerion-chronicle-{name}.wav"), "wb") as output:
        output.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
        output.writeframes(data.tobytes())


def render():
    score = array("f", [0]) * (FRAMES * 2)
    tension = array("f", [0]) * (FRAMES * 2)
    drums = [percussion(kind) for kind in range(3)]
    for bar, (root, chord) in enumerate(SCORE):
        start = bar * BAR
        for index, pitch in enumerate(chord):
            note(score, "bow", start - .24, pitch, 3.94, .047, (index - 1) * .52)
        for beat, octave, length in ((0, 0, 1.25), (1.5, 12, .64), (2.5, 0, .84), (3.5, 12, .4)):
            note(score, "pulse", start + beat, root + octave, length, .18 if octave == 0 else .089)
        for offset, pitch, length in MOTIF[bar % 8]:
            note(score, "glass" if bar < 8 else "lead", start + offset, pitch, length, .14, -.20 if bar < 8 else .19)
            note(tension, "glass", start + offset + .25, pitch - 12, length, .057, .44)
        for step, index in enumerate((0, 1, 2, 1, 2, 0, 1, 2)):
            note(tension, "glass", start + step * .5, chord[index] + 12, .49, .05, -.56 + (.16 * step))
        for beat, kind, gain in ((0, 0, .37), (1, 1, .16), (1.75, 0, .21), (2.5, 0, .29), (3, 1, .19)):
            place(tension, start + beat, drums[kind], gain)
        for step in range(1, 8, 2):
            place(tension, start + step * .5, drums[2], .085, .32 if step % 4 == 1 else -.39)
    write(score, "meridian")
    write(tension, "fracture")


if __name__ == "__main__":
    render()
