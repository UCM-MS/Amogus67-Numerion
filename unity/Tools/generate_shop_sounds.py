"""Render original Numerion shop feedback and material sounds."""

from array import array
from math import cos, exp, pi, sin, tau
from pathlib import Path
from random import Random
from sys import byteorder
import wave


RATE = 22050
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"


def bell(t, start, frequency, gain, decay):
    age = t - start
    if age < 0:
        return 0
    phase = tau * frequency * age
    return gain * min(1, age / .006) * (
        sin(phase) * exp(-decay * age)
        + .22 * sin(phase * 2.009) * exp(-2.4 * decay * age)
        + .13 * sin(phase * 2.86) * exp(-4.1 * decay * age)
    )


def render(name, length):
    random = Random(180029)
    low = 0.0
    mono = array("h")
    for index in range(round(length * RATE)):
        t = index / RATE
        white = random.uniform(-1, 1)
        low += .23 * (white - low)
        if name == "leaf":
            # A paper-card shuffle with a tiny soft wooden index tap.
            leaf = sin(pi * min(1, t / .105)) ** 2
            sample = leaf * (.22 * (white - low) + .11 * low)
            sample += bell(t, .063, 410, .09, 63)
        elif name == "fitting":
            # Two cloth creases lead into a quiet buckle click.
            crest = sin(pi * min(1, t / .164)) ** 2
            sample = crest * (.14 * low + .08 * (white - low)) * (.82 + .18 * cos(tau * 12 * t))
            sample += bell(t, .082, 323, .14, 26) + bell(t, .101, 508, .067, 42)
        else:
            # Three tuned bronze coins settle in a short rising chord.
            sample = bell(t, 0, 523.25, .25, 11)
            sample += bell(t, .070, 659.25, .16, 9.8)
            sample += bell(t, .139, 783.99, .21, 8.5)
            sample += bell(t, .139, 1046.50, .09, 11.8)
        sample *= min(1, t / .005, (length - t) / .029)
        mono.append(round(sample * 32767))
    if byteorder != "little":
        mono.byteswap()
    with wave.open(str(OUTPUT / f"shop-{name}.wav"), "wb") as target:
        target.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        target.writeframes(mono.tobytes())


if __name__ == "__main__":
    render("leaf", .18)
    render("fitting", .25)
    render("commission", .64)
