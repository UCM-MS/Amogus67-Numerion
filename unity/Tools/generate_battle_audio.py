"""Regenerate the original short duel cues used by AcademyAudio.Battle."""

from array import array
from math import exp, pi, sin
from pathlib import Path
from random import Random
import sys
import wave

RATE = 44100
AUDIO_DIR = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"


def tone(t, start, end, length):
    return sin(2 * pi * (start * t + (end - start) * t * t / (2 * length)))


def arch(t, length):
    return sin(pi * min(1, t / length)) ** 2


def note(t, frequency, length, decay=8):
    if not 0 <= t < length:
        return 0
    envelope = min(1, t * 180) * min(1, (length - t) * 22) * exp(-t * decay)
    phase = 2 * pi * frequency * t
    return envelope * (sin(phase) + .24 * sin(phase * 2.01) + .09 * sin(phase * 3.02))


def pulse(t, length, noise):
    envelope = arch(t, length) * (.72 + .28 * sin(2 * pi * 28 * t) ** 2)
    return envelope * (tone(t, 170, 590, length) + .31 * tone(t, 340, 1180, length) + noise * .23)


def orbit(t, length, noise):
    envelope = arch(t, length) * (.57 + .43 * sin(2 * pi * 9 * t) ** 2)
    phase = 2 * pi * (415 * t - 580 * t * t) + .9 * sin(2 * pi * 14 * t)
    return envelope * (.55 * sin(phase) + .28 * sin(phase * 1.5) + noise * .52)


def block(t, length, noise):
    return (.9 * note(t, 520, length, 16) + .45 * note(t, 1160, length, 15)
            + .22 * note(t, 1710, length, 21) + noise * exp(-t * 56) * min(1, t * 800))


def shield_break(t, length, noise):
    transient = min(1, t * 620) * exp(-t * 24)
    cracks = sum(exp(-(t - start) * 50) for start in (.035, .074, .115) if t > start)
    return (tone(t, 185, 68, length) * transient * .82
            + noise * (transient + .21 * cracks)
            + .35 * note(t, 1380, length, 20) + .2 * note(t, 1833, length, 22))


def focus(t, length, noise):
    return (.65 * note(t, 330, length, 5) + .56 * note(t - .085, 495, .42, 7)
            + .34 * note(t - .16, 660, .36, 9) + noise * arch(t, length) * .10)


def swap(t, length, noise):
    return arch(t, length) * (.78 * tone(t, 680, 345, length)
                               + .44 * tone(t, 325, 620, length) + noise * .38)


def defeat(t, length, noise):
    return (.75 * tone(t, 220, 92, length) * min(1, t * 90) * exp(-t * 6)
            + .5 * note(t - .11, 131, .40, 8) + noise * arch(t, length) * .08)


def finish(t, length, noise):
    return (.54 * note(t, 392, .63, 6) + .50 * note(t - .13, 523.25, .59, 5)
            + .52 * note(t - .25, 659.25, .57, 5) + .18 * note(t - .25, 783.99, .52, 8))


def write_clip(name, length, voice, seed, peak):
    random = Random(seed)
    data = []
    low = 0
    for sample in range(round(length * RATE)):
        t = sample / RATE
        white = random.uniform(-1, 1)
        low += (white - low) * .22
        data.append(voice(t, length, low * .8 + (white - low) * .32))
    mean = sum(data) / len(data)
    edge = round(.008 * RATE)
    data = [(value - mean) * min(1, i / edge, (len(data) - i - 1) / edge)
            for i, value in enumerate(data)]
    scale = 32767 * peak / max(abs(value) for value in data)
    pcm = array("h", (round(value * scale) for value in data))
    if sys.byteorder != "little":
        pcm.byteswap()
    with wave.open(str(AUDIO_DIR / f"battle-{name}.wav"), "wb") as wav:
        wav.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        wav.writeframes(pcm.tobytes())


if __name__ == "__main__":
    cues = (
        ("pulse", .30, pulse, .54), ("orbit", .34, orbit, .51),
        ("block", .30, block, .50), ("break", .36, shield_break, .57),
        ("focus", .54, focus, .43), ("switch", .35, swap, .45),
        ("defeat", .52, defeat, .49), ("finish", .88, finish, .49),
    )
    for seed, (name, length, voice, peak) in enumerate(cues, 72050):
        write_clip(name, length, voice, seed, peak)
