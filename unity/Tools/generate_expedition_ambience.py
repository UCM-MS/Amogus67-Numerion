"""Bake Numerion's original expedition beds and localized ambience cues."""
import numpy as np

from generate_island_audio import DURATION, RATE, TAU, TIME, air, bird, chime, event
from generate_soundscape import shaped_noise, write


def tide():
    swell = .60 + .30 * np.sin(TAU * TIME / 6 - .3) + .10 * np.sin(TAU * TIME / 4)
    bed = air(7001, 470, 62, .070) * swell
    bed += air(7002, 2670, 530, .050) * swell ** 2
    for start in (1.2, 5.5, 9.8):
        bird(bed, start, .66, 1260, 690, .09)
        bird(bed, start + .47, .34, 1700, -810, .05)
    return bed


def ruins():
    bed = air(7101, 340, 80, .048) + air(7102, 5700, 2100, .025)
    cricket = np.sin(TAU * 3320 * TIME) + .14 * np.sin(TAU * 6640 * TIME)
    bed += cricket * .027 * np.sin(TAU * TIME * 18) ** 6 * np.maximum(0, np.sin(TAU * TIME / 4)) ** 3
    for start, note in ((1.1, 257), (4.8, 304), (7.6, 221), (9.9, 291)):
        event(bed, start, .5, lambda t, f=note: .13 * np.sin(TAU * f * t) * np.exp(-t * 16)
              + .03 * np.sin(TAU * f * 2.92 * t) * np.exp(-t * 28))
    return bed


def observatory():
    bed = air(7201, 560, 115, .044) + air(7202, 170, 42, .026)
    bed += .027 * np.sin(TAU * 110 * TIME) * (.56 + .44 * np.sin(TAU * TIME / 6) ** 2)
    for start, frequency, level in ((1.2, 220, .085), (2.05, 329.63, .11), (4.82, 440, .066),
                                    (6.2, 261.63, .10), (7.4, 392, .085), (10.15, 220, .070)):
        chime(bed, start, frequency, level, 1.25)
    return bed


def cue(seconds, seed, cutoff, lowcut, render):
    t = np.arange(round(seconds * RATE)) / RATE
    noise = shaped_noise(seconds, seed, cutoff, lowcut)
    return render(t, noise) * np.sin(np.pi * t / seconds) ** 2


def page(t, noise):
    rustle = sum(np.exp(-((t - center) / width) ** 2) for center, width in ((.26, .06), (.43, .09), (.80, .045)))
    return .19 * noise * rustle


def grove(t, noise):
    pulse = np.maximum(0, np.sin(TAU * t * 13)) ** 3
    phrase = np.sin(TAU * t * 2.15) ** 4
    return .017 * noise + (.09 * np.sin(TAU * 2790 * t + .32 * np.sin(TAU * 21 * t))) * pulse * phrase


def tools(t, noise):
    output = np.zeros(len(t))
    for center, f in ((.28, 442), (.60, 566), (.88, 385)):
        u = np.maximum(0, t - center)
        hit = (1 - np.exp(-u * 250)) * np.exp(-u * 20)
        output += hit * (.21 * np.sin(TAU * f * u) + .10 * np.sin(TAU * 2.72 * f * u) + .05 * noise)
    return output


def tide_bell(t, noise):
    phase = TAU * (514 * t + .9 * np.sin(TAU * t * .9))
    return .21 * np.sin(phase) * np.exp(-t * 1.8) + .056 * np.sin(2.71 * phase) * np.exp(-t * 3.2) + noise * .035


def hinge(t, noise):
    f = 228 - 62 * t + 13 * np.sin(TAU * 3.2 * t)
    return .060 * noise * np.sin(TAU * 4 * t) ** 2 + .12 * np.sin(TAU * np.cumsum(f) / RATE) * np.exp(-t * 1.5)


def stars(t, noise):
    primary = np.sin(TAU * 392 * t) + .22 * np.sin(TAU * 1108.2 * t)
    answer = np.sin(TAU * 587.33 * t + .38 * np.sin(TAU * 6 * t))
    return .16 * primary * np.exp(-t * 1.5) + .09 * answer * np.sin(np.pi * t / 1.6) ** 4 + noise * .008


if __name__ == '__main__':
    for name, render in (("tide", tide), ("ruins", ruins), ("observatory", observatory)):
        write("expedition-" + name, render())
    for name, duration, seed, cutoff, lowcut, render in (
        ("library-pages", 1.05, 7301, 2900, 330, page),
        ("grove-crickets", 1.8, 7302, 3910, 960, grove),
        ("workshop-tools", 1.28, 7303, 3910, 520, tools),
        ("tide-bell", 1.6, 7304, 2620, 290, tide_bell),
        ("ruin-hinge", 1.3, 7305, 3600, 420, hinge),
        ("star-chimes", 1.6, 7306, 1700, 520, stars),
    ):
        write("ambience-" + name, cue(duration, seed, cutoff, lowcut, render))
