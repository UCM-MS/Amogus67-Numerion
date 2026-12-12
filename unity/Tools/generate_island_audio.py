"""Bake the six original Numerion island soundscapes. Run with NumPy installed."""
from generate_soundscape import RATE, shaped_noise, write
import numpy as np


DURATION = 12
TIME = np.arange(DURATION * RATE) / RATE
TAU = 2 * np.pi


def air(seed, cutoff, lowcut, level):
    breeze = .75 + .20 * np.sin(TAU * TIME / DURATION + .4)
    breeze += .05 * np.sin(TAU * TIME / 3)
    return shaped_noise(DURATION, seed, cutoff, lowcut) * breeze * level


def event(bed, at, length, render):
    first = round(at * RATE)
    size = min(round(length * RATE), len(bed) - first)
    local = np.arange(size) / RATE
    # Short equal-ended envelopes let the island mix change even mid-event without clicks.
    edge = min(.018, length / 4)
    envelope = np.clip(local / edge, 0, 1) * np.clip((length - local) / edge, 0, 1)
    bed[first:first + size] += render(local) * envelope


def chime(bed, at, frequency, level, length=.72):
    def ring(t):
        fundamental = np.sin(TAU * frequency * t) * np.exp(-t * 5.8)
        shimmer = np.sin(TAU * frequency * 2.76 * t) * np.exp(-t * 12)
        return level * (fundamental + .20 * shimmer)
    event(bed, at, length, ring)


def bird(bed, at, length, frequency, glide, level):
    def call(t):
        phase = TAU * (frequency * t + glide * t ** 2 / (2 * length))
        voice = np.sin(phase + .8 * np.sin(TAU * 31 * t)) + .12 * np.sin(2 * phase)
        return level * np.sin(np.pi * t / length) ** 2 * voice
    event(bed, at, length, call)


def fractions():
    bed = air(5101, 820, 225, .034) + air(5102, 2350, 700, .043)
    bed *= .86 + .14 * np.sin(TAU * TIME / 4)
    # Water travels past the segmented wheel in small uneven clusters.
    for at, frequency in ((.8, 680), (1.11, 880), (1.47, 460), (3.9, 1100), (4.12, 810),
                          (6.7, 550), (7.01, 990), (7.35, 730), (10.2, 760), (10.64, 910)):
        event(bed, at, .23, lambda t, f=frequency:
              .12 * np.sin(TAU * f * (t - 2.1 * t * t)) * np.exp(-20 * t))
    return bed


def ratio():
    bed = air(5201, 410, 80, .035) + air(5202, 3200, 1250, .027)
    reeds = shaped_noise(DURATION, 5203, 4100, 2200)
    bed += reeds * .029 * np.maximum(0, np.sin(TAU * TIME / 4 + .9)) ** 3
    for at, length in ((.65, 1.22), (3.7, 1.1), (7.1, 1.54), (10.1, .95)):
        event(bed, at, length, lambda t, span=length: .041 * np.sin(TAU * 2470 * t)
              * (.28 + .72 * np.sin(TAU * 14 * t) ** 2) * np.sin(np.pi * t / span) ** 2)
    for at, frequency in ((2.4, 587.33), (2.95, 880), (5.5, 659.25), (9.3, 587.33)):
        chime(bed, at, frequency, .065, .46)
    return bed


def equations():
    bed = air(5301, 270, 44, .049) + air(5302, 1020, 285, .018)
    # The two sides of the mobile answer each other with glass and softer overtones.
    for at, frequency, level in ((.55, 440, .17), (1.06, 659.25, .10), (3.56, 587.33, .15),
                                 (4.23, 440, .08), (6.27, 659.25, .14), (7.3, 880, .10),
                                 (9.1, 587.33, .15), (10.16, 440, .09)):
        chime(bed, at, frequency, level, 1.1)
    return bed


def geometry():
    bed = air(5401, 580, 102, .047) + air(5402, 2180, 640, .022)
    # A dry terrace is marked by irregular taps and the creak of light timber braces.
    for at, frequency, level in ((.8, 225, .22), (1.05, 320, .14), (3.4, 171, .17), (3.72, 265, .19),
                                 (6.1, 260, .13), (6.48, 208, .16), (6.86, 343, .11), (9.8, 217, .19),
                                 (10.08, 310, .15)):
        event(bed, at, .2, lambda t, f=frequency, v=level: v * np.exp(-27 * t)
              * (np.sin(TAU * f * t) + .38 * np.sin(TAU * f * 3.19 * t)))
    for at in (2.25, 5.0, 8.35, 11.0):
        event(bed, at, .58, lambda t: .037 * np.exp(-5 * t) * np.sin(TAU * (160 * t - 55 * t * t))
              * (.55 + .45 * np.sin(TAU * 36 * t) ** 2))
    return bed


def data():
    bed = air(5501, 750, 140, .044) + air(5502, 3720, 1320, .029)
    for at, length, frequency, glide, level in ((.65, .42, 1840, 420, .14), (1.2, .27, 2310, -520, .09),
                                                (3.46, .3, 2500, 270, .12), (4.9, .38, 1560, 900, .15),
                                                (5.39, .25, 2170, -470, .11), (8.0, .41, 1850, 490, .12),
                                                (9.16, .29, 2400, 130, .08), (10.8, .38, 1940, -490, .12)):
        bird(bed, at, length, frequency, glide, level)
    return bed


def workshop():
    bed = air(5601, 590, 90, .037) + air(5602, 1480, 490, .024)
    # A low, soft wheel rumble and ratchet sounds for the moving compass machinery.
    bed += .028 * (.70 + .30 * np.sin(TAU * TIME / 4)) * np.sin(TAU * 82.5 * TIME)
    for index, at in enumerate((.50, .78, 1.11, 2.65, 2.94, 3.15, 4.67, 4.91, 5.18, 7.02,
                                7.36, 7.65, 9.6, 9.88, 10.11, 11.2)):
        frequency = (412, 510, 588)[index % 3]
        event(bed, at, .22, lambda t, f=frequency: .135 * np.exp(-29 * t)
              * (np.sin(TAU * f * t) + .31 * np.sin(TAU * f * 2.55 * t)))
    return bed


if __name__ == '__main__':
    for name, render in (("fractions", fractions), ("ratio", ratio), ("equations", equations),
                         ("geometry", geometry), ("data", data), ("workshop", workshop)):
        write("island-" + name, render())
