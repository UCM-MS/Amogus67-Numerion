"""Render the original short, spatial wilderness cues used by Numerion."""

from array import array
from math import exp, pi, sin, tau
from pathlib import Path
from random import Random
from sys import byteorder
from uuid import NAMESPACE_URL, uuid5
import wave


RATE = 24000
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"


def envelope(time, length, attack, release):
    return sin(min(1, time / attack, max(0, (length - time) / release)) * pi / 2) ** 2


def band_noise(seed, low_cut, high_cut):
    """Difference of two damped low-pass signals from one seeded noise source."""
    random = Random(seed)
    low_mix = 1 - exp(-tau * low_cut / RATE)
    high_mix = 1 - exp(-tau * high_cut / RATE)
    low = high = 0.0
    while True:
        sample = random.uniform(-1, 1)
        low += low_mix * (sample - low)
        high += high_mix * (sample - high)
        yield high - low


def event(buffer, at, length, render):
    first = round(at * RATE)
    end = min(round(length * RATE), len(buffer) - first)
    for index in range(end):
        buffer[first + index] += render(index / RATE)


def gust(buffer, at, length, seed, low_cut, high_cut, gain, flutter):
    noise = band_noise(seed, low_cut, high_cut)

    def sample(time):
        bloom = envelope(time, length, length * .33, length * .46)
        sway = .78 + .22 * sin(tau * flutter * time + .4)
        return next(noise) * gain * bloom * sway

    event(buffer, at, length, sample)


def frog(buffer, at, length, pitch, gain, seed):
    rasp = band_noise(seed, 450, 1900)
    phase = 0.0

    def sample(time):
        nonlocal phase
        progress = time / length
        frequency = pitch * (1 + .14 * sin(pi * progress) - .20 * progress)
        phase += tau * frequency / RATE
        trill = .33 + .67 * sin(tau * (20.5 * time + 4 * time * time)) ** 2
        voice = .72 * sin(phase) + .27 * sin(2 * phase + .4) + .13 * sin(3.01 * phase)
        return gain * envelope(time, length, .032, .07) * trill * (voice + .42 * next(rasp))

    event(buffer, at, length, sample)


def drop(buffer, at, pitch, gain):
    length = .18

    def sample(time):
        phase = tau * pitch * (time - 1.7 * time * time)
        body = sin(phase) + .28 * sin(phase * 1.46) * exp(-time * 34)
        return gain * envelope(time, length, .004, .035) * exp(-time * 24) * body

    event(buffer, at, length, sample)


def reeds(buffer):
    gust(buffer, .02, 2.38, 83411, 640, 3800, .18, 1.8)
    gust(buffer, 1.21, 1.74, 83412, 1300, 5100, .10, 2.7)
    for index, (at, length, pitch, gain) in enumerate((
        (.37, .32, 315, .38), (.79, .36, 284, .31),
        (1.51, .26, 375, .23), (1.90, .33, 348, .27),
    )):
        frog(buffer, at, length, pitch, gain, 83420 + index)
    for at, pitch, gain in ((.17, 590, .12), (1.25, 530, .11), (2.22, 710, .11), (2.43, 475, .09)):
        drop(buffer, at, pitch, gain)


def wood_tap(buffer, at, gain, seed, pitch_variation):
    wood = band_noise(seed, 380, 4900)
    length = .15

    def sample(time):
        resonance = sum(
            amplitude * exp(-time * decay) * sin(tau * hz * pitch_variation * time)
            for hz, amplitude, decay in ((413, .40, 40), (761, .27, 60), (1311, .20, 86), (2140, .08, 112))
        )
        shock = next(wood) * exp(-time * 145) * 1.15
        return gain * envelope(time, length, .002, .028) * (resonance + shock)

    event(buffer, at, length, sample)


def woodland(buffer):
    gust(buffer, .02, 2.93, 92231, 780, 5100, .11, 2.4)
    gust(buffer, 1.22, 1.67, 92232, 210, 1350, .16, 1.4)
    calls = (
        (.29, (.00, .086, .162, .228, .288, .346, .409, .480), .68),
        (1.55, (.00, .099, .179, .250, .314, .382), .44),
    )
    for call, (start, offsets, gain) in enumerate(calls):
        for index, offset in enumerate(offsets):
            strength = gain * (.88 + .12 * sin(1.83 * index + .54))
            wood_tap(buffer, start + offset, strength, 92683 + call * 30 + index, .95 + index * .012)


def crystal_tone(buffer, at, pitch, length, gain):
    def sample(time):
        ring = sum(
            amplitude * exp(-time * decay) * sin(tau * frequency * pitch * time)
            for frequency, amplitude, decay in ((1, .67, 1.8), (1.427, .21, 2.7), (2.617, .12, 4.8), (4.09, .062, 8))
        )
        return gain * envelope(time, length, .033, .31) * ring

    event(buffer, at, length, sample)


def crystal_basin(buffer):
    gust(buffer, .01, 3.36, 95661, 178, 1250, .23, .73)
    gust(buffer, 1.01, 2.42, 95662, 1100, 4400, .10, 1.3)
    wood_tap(buffer, .32, .16, 95663, 1.7)
    drop(buffer, .79, 901, .10)
    crystal_tone(buffer, .48, 318.4, 2.84, .33)
    crystal_tone(buffer, .88, 481.8, 2.47, .25)
    crystal_tone(buffer, 1.63, 638.1, 1.79, .18)
    crystal_tone(buffer, 2.07, 467.6, 1.38, .13)


def gull(buffer, at, length, pitch, gain, seed):
    breath = band_noise(seed, 725, 3350)
    phase = 0.0

    def sample(time):
        nonlocal phase
        progress = time / length
        bend = 1 + .35 * sin(pi * progress) - .27 * progress * progress
        vibrato = 1 + .019 * sin(tau * 17.9 * time)
        phase += tau * pitch * bend * vibrato / RATE
        voice = .64 * sin(phase) + .29 * sin(2 * phase + .7) + .10 * sin(3 * phase + .4)
        grain = .84 + .16 * sin(tau * 28 * time + .2)
        return gain * envelope(time, length, .045, .16) * grain * (voice + .75 * next(breath))

    event(buffer, at, length, sample)


def cliffs(buffer):
    gust(buffer, .03, 2.11, 97227, 50, 470, .26, .48)
    gust(buffer, .23, 1.42, 97228, 460, 2850, .29, 2.0)
    gust(buffer, .54, 1.52, 97229, 1790, 6200, .15, 3.35)
    gust(buffer, 1.79, 1.72, 97230, 96, 692, .23, .59)
    gull(buffer, .48, .46, 842, .32, 97231)
    gull(buffer, 1.07, .43, 935, .27, 97232)
    gull(buffer, 1.69, .58, 751, .22, 97233)
    for at, pitch, gain in ((.83, 520, .08), (1.42, 449, .07), (2.61, 606, .091)):
        drop(buffer, at, pitch, gain)


def write_cue(name, duration, render, peak_level, reflections):
    signal = [0.0] * round(duration * RATE)
    render(signal)
    dry = signal.copy()
    for delay, volume in reflections:
        offset = round(delay * RATE)
        for index, sample in enumerate(dry[:-offset], offset):
            signal[index] += sample * volume

    for index, sample in enumerate(signal):
        signal[index] = sample * envelope(index / RATE, duration - 1 / RATE, .075, .25)
    gain = peak_level / max(abs(sample) for sample in signal)
    pcm = array("h", (round(sample * gain * 32767) for sample in signal))
    if byteorder != "little":
        pcm.byteswap()

    path = OUTPUT / f"ambience-frontier-{name}.wav"
    with wave.open(str(path), "wb") as destination:
        destination.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        destination.writeframes(pcm.tobytes())

    guid = uuid5(NAMESPACE_URL, f"numerion/frontier-ambience/{name}/v1").hex
    path.with_suffix(".wav.meta").write_text(f"""fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: {RATE}
    compressionFormat: 0
    quality: 0.45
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
""", encoding="utf8", newline="\n")


if __name__ == "__main__":
    write_cue("reeds", 3.12, reeds, .53, ((.086, .075), (.144, .032)))
    write_cue("woodpecker", 3.07, woodland, .52, ((.052, .14), (.124, .077), (.198, .031)))
    write_cue("crystal", 3.58, crystal_basin, .50, ((.13, .11), (.244, .087), (.343, .048)))
    write_cue("cliffs", 3.67, cliffs, .53, ((.116, .12), (.242, .066)))
