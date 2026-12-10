"""Render the harbor bed and three spatial details for Numerion's Academy."""

from array import array
from math import cos, exp, log10, pi, sin, sqrt, tau
from pathlib import Path
from random import Random
from sys import byteorder
from uuid import NAMESPACE_URL, uuid5
import wave


RATE = 24_000
ROOT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"


def silence(seconds):
    return [0.0] * round(seconds * RATE)


def low_pass_alpha(cutoff):
    return 1 - exp(-tau * cutoff / RATE)


def band_noise(count, seed, low, high, cyclic=False):
    random = Random(seed)
    white = [random.uniform(-1, 1) for _ in range(count)]
    fast_alpha = low_pass_alpha(high)
    slow_alpha = low_pass_alpha(low)
    fast = slow = 0.0
    if cyclic:
        # A tail warm-up makes the filter state continuous across the loop seam.
        for value in white[-4096:]:
            fast += (value - fast) * fast_alpha
            slow += (value - slow) * slow_alpha
    band = []
    for value in white:
        fast += (value - fast) * fast_alpha
        slow += (value - slow) * slow_alpha
        band.append(fast - slow)
    return band


def place(mix, start, values, gain=1.0):
    offset = round(start * RATE)
    for i, value in enumerate(values):
        mix[(offset + i) % len(mix)] += gain * value


def take(start, seconds, sample):
    """Short no-click render with a eased first 7 ms and last 35 ms."""
    count = round(seconds * RATE)
    for index in range(count):
        t = index / RATE
        onset = sin(.5 * pi * min(1, t / .007)) ** 2
        tail = sin(.5 * pi * min(1, (count - 1 - index) / (RATE * .035))) ** 2
        yield onset * tail * sample(t, start + index)


def swell(t, seconds, attack=.21):
    shape = min(1.0, t / (seconds * attack), (seconds - t) / (seconds * (1 - attack)))
    return sin(.5 * pi * shape) ** 2


def harbor():
    bed = silence(18)
    count = len(bed)
    low_air = band_noise(count, 231023, 37, 315, cyclic=True)
    high_air = band_noise(count, 184004, 290, 1150, cyclic=True)
    surge = band_noise(count, 308391, 78, 690, cyclic=True)
    foam = band_noise(count, 9318, 650, 3300, cyclic=True)
    for index in range(count):
        phase = tau * index / count
        gust = .78 + .15 * sin(2 * phase + .12) + .07 * cos(5 * phase + .45)
        lap = .74 + .19 * sin(4 * phase - .24) + .07 * cos(7 * phase + 1.89)
        bed[index] = gust * (.31 * low_air[index] + .10 * high_air[index]) + .075 * lap * surge[index]

    for at, seconds, weight in ((.68, 1.65, .65), (3.41, 1.97, .9), (6.19, 1.63, .65), (8.61, 1.94, .86),
                                (11.52, 1.54, .53), (14.16, 2.18, .86), (17.31, 1.40, .68)):
        first = round(at * RATE)
        place(bed, at, take(first, seconds, lambda t, i: swell(t, seconds, .28)
              * (.27 * surge[i % count] + .16 * foam[i % count])), weight)

    # Wing calls are short fall-and-rise sweeps behind the wind and water.
    for at, seconds, pitch, fall, gain in ((4.14, .27, 1420, 350, .034), (4.49, .20, 1390, 245, .024),
                                          (11.89, .23, 1255, 315, .028), (12.31, .28, 1280, 370, .022),
                                          (12.68, .18, 1410, 390, .017), (15.68, .24, 1500, 325, .018)):
        def wing(t, _):
            phase = tau * (pitch * t - fall * t * t / seconds + 76 * t * t * t / (seconds * seconds))
            flutter = .82 + .18 * cos(tau * 47 * t)
            return swell(t, seconds, .32) * flutter * (sin(phase) + .19 * sin(2.06 * phase))

        place(bed, at, take(0, seconds, wing), gain)
    return bed


def glass():
    hit = silence(2.36)
    for at, pitch, gain, length in ((.095, 724, .34, 1.47), (.328, 974, .26, 1.47), (.761, 1122, .24, 1.51)):
        def strike(t, _):
            phase = tau * pitch * t
            return (.66 * sin(phase) * exp(-3.9 * t) + .26 * sin(phase * 2.329) * exp(-7.8 * t)
                    + .15 * sin(phase * 3.825) * exp(-15 * t) + .075 * sin(phase * 5.487) * exp(-25 * t))

        place(hit, at, take(0, length, strike), gain)
        place(hit, at + .047, take(0, length, strike), gain * .12)
    air = band_noise(len(hit), 16891, 175, 1850)
    place(hit, .03, take(0, 1.8, lambda t, i: air[i] * swell(t, 1.8, .46)), .062)
    return hit


def market():
    awning = silence(2.18)
    cloth = band_noise(len(awning), 11398, 72, 830)
    fibers = band_noise(len(awning), 91423, 480, 2600)
    for at, length, gain, flutter_hz in ((.11, .44, .77, 19), (.51, .40, .59, 24), (.82, .56, 1, 16),
                                         (1.29, .37, .62, 21), (1.6, .43, .52, 14)):
        first = round(at * RATE)

        def canvas(t, i):
            flutter = .81 + .19 * sin(tau * flutter_hz * t + sin(tau * 4.2 * t))
            return flutter * swell(t, length, .27) * (.68 * cloth[i] + .21 * fibers[i])

        place(awning, at, take(first, length, canvas), gain)

    for at, body, gain in ((.455, 1790, .18), (.968, 2100, .17), (1.379, 1930, .12)):
        def buckle(t, i):
            phase = tau * body * t
            return exp(-27 * t) * (.68 * sin(phase) + .24 * sin(2.371 * phase) + .34 * fibers[i])

        place(awning, at, take(round(at * RATE), .135, buckle), gain)
    return awning


def garden():
    pool = silence(2.6)
    ripple = band_noise(len(pool), 64258, 382, 3700)
    wash = band_noise(len(pool), 28559, 125, 1080)
    place(pool, .055, take(0, 2.45, lambda t, i: swell(t, 2.45, .26)
          * (.24 * wash[i] + .15 * ripple[i])), 1)
    for at, pitch, gain, curve in ((.36, 467, .24, 1070), (.622, 628, .19, 1450),
                                    (1.126, 446, .40, 1100), (1.506, 711, .26, 1720),
                                    (1.773, 769, .16, 1840), (2.019, 571, .12, 950)):
        def plop(t, i):
            phase = tau * (pitch * t + curve * t * t)
            liquid = .78 * sin(phase) + .25 * sin(1.91 * phase + .41)
            return exp(-19 * t) * liquid + .53 * exp(-42 * t) * ripple[i]

        place(pool, at, take(round(at * RATE), .36, plop), gain)
    return pool


def bake(name, render, loop):
    samples = render()
    peak = max(abs(value) for value in samples)
    rms = sqrt(sum(value * value for value in samples) / len(samples))
    if not .025 < peak < .62 or rms < .009:
        raise ValueError(f"{name} has unexpected peak {peak:.4f} or RMS {rms:.4f}")

    resource = "ambience-campus-" + name
    path = ROOT / (resource + ".wav")
    pcm = array("h", (round(value * 32767) for value in samples))
    if byteorder != "little":
        pcm.byteswap()
    with wave.open(str(path), "wb") as output:
        output.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        output.writeframes(pcm.tobytes())
    guid = uuid5(NAMESPACE_URL, "numerion://audio/" + resource).hex
    path.with_suffix(".wav.meta").write_text(f"""fileFormatVersion: 2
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
    quality: 0.48
    conversionMode: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  preloadAudioData: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData:
  assetBundleName:
  assetBundleVariant:
""", encoding="utf-8", newline="\n")
    print(f"{resource} {len(samples) / RATE:.2f}s, peak {20 * log10(peak):.1f} dBFS, RMS {20 * log10(rms):.1f} dBFS")


if __name__ == "__main__":
    bake("harbor", harbor, loop=True)
    bake("glass", glass, loop=False)
    bake("market", market, loop=False)
    bake("garden", garden, loop=False)
