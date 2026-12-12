"""Bake Numerion's original district, wilderness and discovery sounds with NumPy."""
from pathlib import Path
from uuid import NAMESPACE_URL, uuid5

import numpy as np

from generate_island_audio import DURATION, TAU, TIME, air, bird, event
from generate_soundscape import RATE, shaped_noise, write

ROOT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"


def tone(bed, at, freq, gain, length=.62, decay=6, partial=2.76):
    event(bed, at, length, lambda t: gain * np.exp(-decay * t)
          * (np.sin(TAU * freq * t) + .24 * np.sin(TAU * freq * partial * t) * np.exp(-6 * t)))


def bubbles(bed, start, gain=1):
    for delay, freq in ((0, 460), (.125, 640), (.31, 550), (.49, 810)):
        event(bed, start + delay, .13, lambda t, f=freq: gain * .13 * np.exp(-25 * t)
              * np.sin(TAU * f * (t - 1.7 * t * t)))


def relay(bed, start, gain=1):
    for delay, freq in ((0, 212), (.081, 377), (.36, 158)):
        tone(bed, start + delay, freq, gain * .17, .16, 34, 4.85)


def canopy_bird(bed, start, gain=1):
    bird(bed, start, .24, 1490, 820, gain * .10)
    bird(bed, start + .27, .30, 2130, -780, gain * .09)


def flutter(bed, start, seed, gain):
    span = .53
    noise = shaped_noise(span, seed, 2900, 630)
    event(bed, start, span, lambda t: gain * noise[:len(t)]
          * np.sin(np.pi * t / span) ** 2 * (.22 + .78 * np.sin(TAU * 14 * t) ** 2))


def limestone(bed, start, seed, gain):
    span = .36
    grit = shaped_noise(span, seed, 1380, 150)
    event(bed, start, span, lambda t: gain * np.exp(-t * 12)
          * (.38 * grit[:len(t)] + .55 * np.sin(TAU * (126 * t - 35 * t * t))))


def laboratory():
    bed = air(7101, 360, 75, .037) + air(7102, 1560, 340, .012)
    for start, gain in ((.61, .91), (3.05, .68), (6.19, 1), (9.83, .75)):
        bubbles(bed, start, gain)
    tone(bed, 2.52, 779, .074)
    tone(bed, 8.1, 653, .048)
    return bed


def machines():
    bed = air(7201, 460, 65, .026) + air(7202, 1600, 290, .014)
    bed += .035 * (.66 + .34 * np.sin(TAU * TIME / 4)) * np.sin(TAU * 52.5 * TIME)
    bed += .012 * np.sin(TAU * 105 * TIME + .45 * np.sin(TAU * TIME / 3))
    for start, gain in ((.77, .9), (2.91, .65), (6.15, .95), (8.12, .54), (10.63, .78)):
        relay(bed, start, gain)
    return bed


def greenhouse():
    bed = air(7301, 570, 115, .024)
    bed += air(7302, 2680, 1120, .044) * (.4 + .6 * np.sin(TAU * TIME / 4) ** 2)
    for start, seed in ((1.4, 7303), (4.05, 7304), (9.1, 7305)):
        flutter(bed, start, seed, .09)
    for start in (.68, 3.8, 8.52, 10.8):
        canopy_bird(bed, start)
    for start, freq in ((1.95, 1180), (6.4, 970), (6.6, 1360), (9.68, 710)):
        tone(bed, start, freq, .072, .19, 28, 1.64)
    return bed


def cartography():
    bed = air(7401, 410, 70, .045) + air(7402, 1380, 470, .023)
    for start, seed in ((.72, 7403), (2.92, 7404), (6.7, 7405), (9.61, 7406)):
        flutter(bed, start, seed, .085)
    for start, freq in ((1.56, 523.25), (4.29, 739.99), (6, 659.25), (10.58, 523.25)):
        tone(bed, start, freq, .089, .91, 3.5)
    bird(bed, 7.67, .55, 1460, -280, .067)
    return bed


def archive():
    bed = air(7501, 390, 100, .024) + air(7502, 890, 345, .012)
    for start, seed in ((1.1, 7503), (4.2, 7504), (7.22, 7505), (10.04, 7506)):
        flutter(bed, start, seed, .06)
        limestone(bed, start + .53, seed + 10, .073)
    tone(bed, 2.1, 216, .073, 1.45, 2.8, 2.31)
    tone(bed, 9.0, 144, .081, 1.46, 2.8, 2.31)
    return bed


def companions():
    bed = air(7601, 630, 170, .028) + air(7602, 2350, 880, .029)
    bed += air(7603, 3900, 2200, .018) * np.sin(TAU * TIME / 6) ** 2
    for i, start in enumerate((.9, 3.18, 5.7, 7.82, 10.5)):
        bird(bed, start, .28, (760, 1020, 910)[i % 3], 230, .092)
        bird(bed, start + .34, .30, (1170, 1460)[i % 2], -370, .069)
        flutter(bed, start + .61, 7604 + i, .053)
    return bed


def grove():
    bed = air(7701, 440, 91, .028) + air(7702, 3300, 780, .058)
    bed *= .87 + .13 * np.sin(TAU * TIME / 6)
    for start, gain in ((.5, .75), (2.88, .49), (4.95, .63), (7.64, .74), (9.6, .59)):
        bubbles(bed, start, gain)
    canopy_bird(bed, 3.69)
    canopy_bird(bed, 8.64, .75)
    return bed


def terraces():
    bed = air(7801, 470, 90, .044) + air(7802, 1750, 510, .019)
    for i, start in enumerate((.83, 2.3, 2.64, 5.9, 6.22, 7.74, 10.01)):
        limestone(bed, start, 7803 + i, (.16, .12, .095)[i % 3])
    tone(bed, 3.67, 174, .044, .67, 5.1, 3.57)
    tone(bed, 8.96, 246, .060, .82, 4.8, 2.76)
    return bed


def ridge():
    bed = air(7901, 580, 100, .042) + air(7902, 2290, 460, .031)
    for start, freq in ((.72, 640), (2.1, 1120), (2.41, 1470), (5.22, 740),
                        (6.91, 940), (9.14, 690), (10.22, 1280)):
        tone(bed, start, freq, .075, .95, 4.2, 2.48)
    for start, freq in ((3.93, 1590), (8.13, 1900)):
        bird(bed, start, .66, freq, -620, .078)
    return bed


def short(seconds, render):
    bed = np.zeros(round(seconds * RATE))
    render(bed)
    return bed


def district_chime(bed):
    tone(bed, .09, 523.25, .21, .9, 3.8)
    tone(bed, .29, 783.99, .14, .94, 3.6)


def laboratory_glass(bed):
    bubbles(bed, .1, .93)
    tone(bed, .76, 986, .19, .60, 7.5, 2.59)


def machine_relay(bed):
    relay(bed, .14, 1.1)
    relay(bed, .74, .77)


def greenhouse_wings(bed):
    flutter(bed, .06, 8221, .14)
    canopy_bird(bed, .53, 1.26)


def atlas_compass(bed):
    for delay, freq, level in ((.1, 352, .14), (.26, 408, .13), (.58, 739.99, .17)):
        tone(bed, delay, freq, level, .62, 7.2)
    flutter(bed, .69, 8222, .07)


def archive_latch(bed):
    flutter(bed, .10, 8223, .13)
    limestone(bed, .52, 8224, .23)
    tone(bed, .66, 328, .13, .36, 14, 3.7)


def wild_water(bed):
    bubbles(bed, .12, 1)
    bubbles(bed, .86, .82)


def wild_stone(bed):
    limestone(bed, .13, 8225, .24)
    limestone(bed, .36, 8226, .18)
    limestone(bed, .65, 8227, .11)


def wild_crystal(bed):
    tone(bed, .07, 699, .20, 1.11, 3.4, 2.24)
    tone(bed, .37, 1036, .14, 1.15, 3.9, 2.24)


def discovery(bed, index):
    # Each phrase borrows the herald's opening interval and has its own resolution.
    start = 391.995
    for i, semitone in enumerate(((0, 7, 9, 14), (0, 7, 12, 16), (0, 7, 12, 19))[index]):
        tone(bed, .055 + i * .145, start * 2 ** (semitone / 12), .20 + i * .017,
             1 if i == 3 else .68, 3.6 if i == 3 else 5.8, 2.58 - .20 * index)
    if index == 2:
        tone(bed, .49, start, .14, 1.21, 3.4, 2.18)
        tone(bed, .62, start * 2 ** (16 / 12), .11, 1, 4.8, 2.52)


def bake(name, samples, loop=False, spatial=True):
    write(name, samples)
    meta = ROOT / (name + ".wav.meta")
    guid = uuid5(NAMESPACE_URL, "numerion://audio/" + name).hex
    # Runtime voices play one-shots without a decode wait; the longer beds are compressed.
    meta.write_text(f"""fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: {int(loop)}
    sampleRateSetting: 0
    sampleRateOverride: {RATE}
    compressionFormat: {int(loop)}
    quality: 0.45
    conversionMode: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  preloadAudioData: 1
  loadInBackground: 0
  ambisonic: 0
  3D: {int(spatial)}
  userData:
  assetBundleName:
  assetBundleVariant:
""", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    for name, render in (
        ("laboratory", laboratory), ("machines", machines), ("greenhouse", greenhouse),
        ("cartography", cartography), ("archive", archive), ("companions", companions),
        ("wild-grove", grove), ("wild-terraces", terraces), ("wild-ridge", ridge),
    ):
        samples = render()
        assert len(samples) == DURATION * RATE
        bake("world-" + name, samples, loop=True)

    for name, seconds, render in (
        ("directory-chime", 1.29, district_chime), ("laboratory-glass", 1.41, laboratory_glass),
        ("machine-relay", 1.30, machine_relay), ("greenhouse-wings", 1.23, greenhouse_wings),
        ("atlas-compass", 1.27, atlas_compass), ("archive-latch", 1.02, archive_latch),
        ("wild-water", 1.53, wild_water), ("wild-stone", 1.03, wild_stone),
        ("wild-crystal", 1.58, wild_crystal),
    ):
        bake("world-" + name, short(seconds, render))

    for i, suffix in enumerate(("grove", "terraces", "ridge")):
        bake("world-discovery-" + suffix, short(1.73, lambda bed: discovery(bed, i)), spatial=False)
