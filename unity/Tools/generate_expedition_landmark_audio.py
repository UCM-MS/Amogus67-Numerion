"""Render Numerion's original spatial expedition landmark cues as mono PCM WAVs."""

from array import array
from math import exp, pi, sin, tau
from pathlib import Path
from random import Random
from sys import byteorder
from wave import open as open_wave


RATE = 24_000
OUTPUT = Path(__file__).resolve().parent.parent / "Assets" / "Lumen" / "Resources" / "Audio"


def noise_bands(length, seed, low_hz, mid_hz, high_hz):
    """Return modulateable low, mid and high textures from a shared noise source."""
    random = Random(seed)
    low = mid = high = 0.0
    low_step = 1 - exp(-tau * low_hz / RATE)
    mid_step = 1 - exp(-tau * mid_hz / RATE)
    high_step = 1 - exp(-tau * high_hz / RATE)
    for _ in range(length):
        white = random.uniform(-1, 1)
        low += (white - low) * low_step
        mid += (white - mid) * mid_step
        high += (white - high) * high_step
        yield low, mid - low, high - mid


def pulse(time, center, width):
    return exp(-((time - center) / width) ** 2)


def struck(signal, start, frequency, level, modes, duration):
    """Add a struck material with its own resonant mode ratios and damping."""
    onset = round(start * RATE)
    length = min(len(signal) - onset, round(duration * RATE))
    for sample in range(length):
        time = sample / RATE
        tone = sum(gain * sin(tau * ratio * frequency * time) * exp(-decay * time)
                   for ratio, gain, decay in modes)
        attack = 1 - exp(-time * 290)
        tail = min(1, (length - sample - 1) / (RATE * 0.07)) ** 2
        signal[onset + sample] += level * tone * attack * tail


def sluice(length):
    signal = [0.0] * length
    for sample, (low, flow, fizz) in enumerate(noise_bands(length, 75301, 70, 670, 3800)):
        time = sample / RATE
        intake = 0.25 * pulse(time, 0.69, 0.19) + pulse(time, 1.63, 0.67)
        current = 0.80 + 0.15 * sin(tau * 1.4 * time) + 0.05 * sin(tau * 4.3 * time)
        signal[sample] = 0.10 * low + intake * current * (0.51 * flow + 0.18 * fizz + 0.10 * low)

    bronze = ((1.0, 1.0, 12), (2.19, 0.28, 22), (5.43, 0.18, 37))
    for start, note, gain in ((0.27, 214, 0.24), (0.47, 187, 0.19), (0.75, 148, 0.25)):
        struck(signal, start, note, gain, bronze, 0.39)

    droplet = ((1.0, 1.0, 46), (1.61, 0.20, 61))
    for start, note, gain in ((1.77, 520, 0.035), (2.10, 610, 0.05), (2.39, 470, 0.038), (2.65, 660, 0.028)):
        struck(signal, start, note, gain, droplet, 0.15)
    return signal


def masonry(length):
    signal = [0.0] * length
    for sample, (low, sand, grain) in enumerate(noise_bands(length, 75323, 94, 580, 4800)):
        time = sample / RATE
        gust = 0.78 * pulse(time, 0.65, 0.28) + pulse(time, 1.84, 0.52)
        scatter = pulse(time, 0.97, 0.14) + 0.71 * pulse(time, 2.34, 0.23)
        air = sin(tau * (118 * time - 2 * time * time) + 0.18 * sin(tau * 1.9 * time))
        signal[sample] = gust * (0.28 * low + 0.15 * sand + 0.027 * air) + scatter * (0.08 * sand + 0.20 * grain)

    limestone = ((1.0, 1.0, 20), (1.48, 0.30, 35), (3.33, 0.17, 67))
    for start, note, gain in ((0.57, 306, 0.10), (0.92, 256, 0.22), (1.14, 409, 0.078),
                              (1.98, 357, 0.12), (2.24, 211, 0.16), (2.40, 289, 0.087)):
        struck(signal, start, note, gain, limestone, 0.23)
    return signal


def orrery(length):
    signal = [0.0] * length
    for sample, (low, friction, sparkle) in enumerate(noise_bands(length, 75347, 85, 510, 2600)):
        time = sample / RATE
        turn = pulse(time, 1.47, 1.02)
        rotation = 0.59 + 0.25 * sin(tau * (1.9 * time + 0.23 * time * time))
        tension = sin(tau * (97 * time + 2.0 * time * time) + 0.23 * sin(tau * 2.07 * time))
        passage = pulse(time, 1.87, 0.24)
        signal[sample] = turn * (0.047 * tension + 0.16 * friction * rotation + 0.07 * low) + 0.10 * passage * sparkle

    ratchet = ((1.0, 0.78, 37), (3.05, 0.34, 70), (5.12, 0.18, 104))
    for start, note, gain in ((0.27, 167, 0.11), (0.61, 180, 0.12), (0.91, 194, 0.14),
                              (1.17, 207, 0.13), (1.41, 220, 0.15), (1.62, 229, 0.13)):
        struck(signal, start, note, gain, ratchet, 0.19)

    ring = ((1.0, 1.0, 3.2), (2.49, 0.34, 5.1), (3.74, 0.12, 8.5), (6.92, 0.06, 14))
    struck(signal, 1.83, 173, 0.25, ring, 1.33)
    struck(signal, 2.03, 286, 0.10, ring, 1.12)
    return signal


def bake(name, seconds, peak, render):
    length = round(seconds * RATE)
    signal = render(length)
    average = sum(signal) / length
    for index, sample in enumerate(signal):
        distance_from_edge = min(index, length - 1 - index) / RATE
        fade = sin(min(1, distance_from_edge / 0.14) * pi / 2) ** 2
        signal[index] = (sample - average) * fade
    scale = 32_767 * peak / max(abs(sample) for sample in signal)
    pcm = array("h", (round(sample * scale) for sample in signal))
    if byteorder != "little":
        pcm.byteswap()
    with open_wave(str(OUTPUT / ("ambience-expedition-" + name + ".wav")), "wb") as output:
        output.setparams((1, 2, RATE, length, "NONE", "not compressed"))
        output.writeframes(pcm.tobytes())


if __name__ == "__main__":
    bake("sluice", 2.97, 0.47, sluice)
    bake("masonry", 2.84, 0.38, masonry)
    bake("orrery", 3.21, 0.40, orrery)
