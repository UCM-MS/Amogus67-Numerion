"""Bake the original landmark cues heard around Numerion's racing islands."""
import numpy as np

from generate_soundscape import RATE, shaped_noise, write

TAU = 2 * np.pi


def time(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def fade(samples, t):
    """Keep the source quiet at both clip boundaries."""
    envelope = np.clip(t / .045, 0, 1) * np.clip((t[-1] - t) / .16, 0, 1)
    return samples * envelope


def arch_gust():
    t = time(1.6)
    air = shaped_noise(1.6, 4120, 490, 65)
    whistle = shaped_noise(1.6, 4121, 1350, 720)
    swell = np.exp(-((t - .65) / .33) ** 2)
    pipe = np.sin(TAU * (147 * t + 14 * t ** 2)) + .3 * np.sin(TAU * 244 * t)
    return fade(swell * (.44 * air + .13 * whistle + .045 * pipe), t)


def flag_cloth():
    t = time(1.35)
    cloth = shaped_noise(1.35, 4150, 6700, 540)
    body = shaped_noise(1.35, 4151, 1650, 180)
    flutter = np.zeros_like(t)
    for center, width, gain in ((.18, .065, .8), (.37, .084, 1), (.62, .055, .68), (.82, .097, .9), (1.07, .06, .75)):
        flutter += gain * np.exp(-((t - center) / width) ** 2)
    return fade((.26 * cloth + .19 * body) * flutter, t)


def ridge_birds():
    t = time(1.55)
    voice = np.zeros_like(t)
    for start, duration, pitch, sweep, gain in ((.08, .21, 2100, -500, .29), (.37, .18, 1910, 440, .27),
                                                (.67, .31, 1690, -530, .23), (1.04, .32, 2240, -660, .21)):
        u = t - start
        p = np.clip(u / duration, 0, 1)
        phase = TAU * (pitch * u + sweep * u ** 2 / (2 * duration)) + .6 * np.sin(TAU * 22 * u)
        voice += gain * np.sin(np.pi * p) ** 1.5 * (np.sin(phase) + .15 * np.sin(2 * phase))
    return fade(voice + .017 * shaped_noise(1.55, 4191, 2300, 440), t)


def cliff_cascade():
    t = time(2.2)
    rush = shaped_noise(2.2, 4230, 860, 93)
    spray = shaped_noise(2.2, 4231, 4810, 1100)
    swell = (.5 + .5 * np.sin(np.pi * t / 2.2)) * (.8 + .2 * np.sin(TAU * .81 * t + .25))
    ripple = .66 + .22 * np.sin(TAU * 5.4 * t) + .12 * np.sin(TAU * 9.8 * t + .5)
    return fade(swell * (.44 * rush + .21 * spray * ripple), t)


def tide_bell():
    t = time(1.9)
    water = .24 * shaped_noise(1.9, 4322, 870, 220) * np.exp(-((t - .9) / .42) ** 2)
    bell = (.25 * np.sin(TAU * 378 * t) + .10 * np.sin(TAU * 816 * t)) * np.exp(-3.4 * t)
    return fade(water + bell, t)


def crystal_ringing():
    t = time(1.7)
    tones = np.zeros_like(t)
    for start, hz, gain in ((.04, 678, .24), (.17, 905, .19), (.31, 1138, .14)):
        note = np.maximum(0, t - start)
        tones += gain * np.minimum(note * 120, 1) * np.exp(-note * 5) * np.sin(TAU * hz * note)
    return fade(tones + .06 * shaped_noise(1.7, 4375, 1700, 640), t)


if __name__ == "__main__":
    for name, render in (("arch-gust", arch_gust), ("flag-cloth", flag_cloth),
                         ("ridge-birds", ridge_birds), ("cliff-cascade", cliff_cascade),
                         ("tide-bell", tide_bell), ("crystal-ringing", crystal_ringing)):
        write("race-ambience-" + name, render())
