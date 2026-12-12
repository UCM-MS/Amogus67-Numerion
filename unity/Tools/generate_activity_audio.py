"""Render Numerion's arena, cooperative trail and canyon audio from original synthesis."""

from array import array
from math import exp, pi, sin, sqrt, tau
from pathlib import Path
from random import Random
import struct
import sys
from uuid import NAMESPACE_URL, uuid5
import wave


RATE = 24000
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"


def blank(seconds):
    return [0.0] * round(seconds * RATE)


def frequency(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def band_noise(length, seed, lower, upper, periodic=False):
    random = Random(seed)
    raw = [random.uniform(-1, 1) for _ in range(length)]
    low_rate = 1 - exp(-tau * lower / RATE)
    high_rate = 1 - exp(-tau * upper / RATE)
    low = high = 0.0
    if periodic:
        for value in raw:
            low += low_rate * (value - low)
            high += high_rate * (value - high)
    shaped = []
    for value in raw:
        low += low_rate * (value - low)
        high += high_rate * (value - high)
        shaped.append(high - low)
    scale = .16 / sqrt(sum(value * value for value in shaped) / length)
    return [value * scale for value in shaped]


def note(sound, at, midi, gain, decay=12, ceramic=False):
    start = round(at * RATE)
    hz = frequency(midi)
    for i in range(start, min(len(sound), start + round(RATE * 5 / decay))):
        t = (i - start) / RATE
        phase = tau * hz * t
        wave = sin(phase) + .24 * sin(phase * 2) * exp(-t * 6)
        if ceramic:
            wave += .18 * sin(phase * 2.77) * exp(-t * 31)
        sound[i] += gain * (1 - exp(-t * 470)) * wave * exp(-t * decay)


def notes(sound, phrase, ceramic=False):
    for at, midi, gain, decay in phrase:
        note(sound, at, midi, gain, decay, ceramic)


def sweep(sound, at, seconds, low, high, gain):
    offset = round(at * RATE)
    slope = (high - low) / seconds
    for i in range(min(len(sound) - offset, round(seconds * RATE))):
        t = i / RATE
        phase = tau * (low * t + slope * t * t / 2)
        sound[offset + i] += gain * sin(pi * t / seconds) ** 2 * (sin(phase) + .15 * sin(2 * phase))


def brush(sound, at, seconds, seed, lower, upper, gain):
    offset = round(at * RATE)
    length = min(len(sound) - offset, round(seconds * RATE))
    noise = band_noise(length, seed, lower, upper)
    for i, value in enumerate(noise):
        p = i / length
        sound[offset + i] += value * gain * sin(pi * p) ** .6 * exp(-p * 3.3)


def ambient_arena(kind):
    length = len(blank(7.2))
    floor = band_noise(length, 5423 + kind * 7, 37, 380, True)
    texture = band_noise(length, 5471 + kind * 7, 400, 3100, True)
    bright = band_noise(length, 5519 + kind * 7, 1200, 6500, True)
    frames = []
    for i, bass in enumerate(floor):
        p = i / length
        turn = tau * p
        if kind == 0:  # ventilation and broad, soft wooden hall resonance
            rise = .67 + .24 * sin(turn * 2) + .09 * sin(turn * 5 + 1)
            sound = bass * .49 + texture[i] * .21 * rise + .035 * sin(turn * 613) * rise
            sound += .021 * sin(turn * 915 + .26 * sin(turn * 5))
        elif kind == 1:  # tide comes and goes against the station, with a metal undertone
            tide = (.53 + .35 * sin(turn * 3 + .27) + .12 * sin(turn * 5)) ** 2
            sound = bass * .29 + tide * (texture[i] * .69 + bright[i] * .20)
            sound += .023 * sin(turn * 692 + .16 * sin(turn * 2))
        else:  # close air and slowly shifting mineral overtones below ground
            swell = (.52 + .37 * sin(turn * 2 + .9)) ** 2
            sound = bass * .38 + texture[i] * .17 + bright[i] * .034
            sound += (.046 * sin(turn * 1800) + .025 * sin(turn * 2430 + .11 * sin(turn))) * swell
        frames.append(sound)
    return frames


def canyon_landmark(kind):
    seconds = (1.65, 2.05, 2.35, 1.85)[kind]
    sound = blank(seconds)
    if kind == 0:
        brush(sound, 0, 1.58, 6110, 250, 2200, .59)
        for offset, seed, gain in ((.19, 6111, .75), (.44, 6112, .64), (.76, 6113, .69), (1.09, 6114, .61)):
            brush(sound, offset, .19, seed, 820, 5200, gain)
    elif kind == 1:
        brush(sound, .03, 1.94, 6121, 110, 1840, 1.05)
        brush(sound, .18, 1.48, 6122, 470, 3900, .51)
        sweep(sound, .20, 1.43, 128, 198, .074)
    elif kind == 2:
        air = band_noise(len(sound), 6131, 45, 860)
        for i, value in enumerate(air):
            t = i / RATE
            ramp = sin(pi * t / seconds) ** 1.45
            turn = (.50 + .50 * sin(tau * 4.3 * t + .53 * t * t)) ** 1.7
            sound[i] += ramp * (turn * value * .74 + .065 * sin(tau * 71 * t) * (.51 + .49 * turn))
        sweep(sound, .16, 1.96, 104, 88, .048)
    else:
        brush(sound, 0, 1.75, 6141, 150, 1450, .50)
        sweep(sound, .16, 1.35, 255, 209, .058)
        sweep(sound, .46, 1.09, 372, 326, .033)
    return sound


def remove_edge(sound, loop):
    width = min(round(RATE * (.018 if loop else .022)), len(sound) // 2)
    if loop:
        delta = (sound[0] - sound[-1]) / 2
        for i in range(width):
            weight = 1 - sin(pi * i / (2 * width)) ** 2
            sound[i] -= delta * weight
            sound[-i - 1] += delta * weight
    else:
        for i in range(width):
            sound[-i - 1] *= sin(pi * i / (2 * width)) ** 2
        for i in range(min(round(RATE * .004), len(sound))):
            sound[i] *= min(1, i / (RATE * .004))


def import_meta(path, load_type, compression, spatial, quality=.55):
    meta = path.with_suffix(".wav.meta")
    if meta.exists():
        return
    guid = uuid5(NAMESPACE_URL, "numerion-audio/" + path.stem).hex
    meta.write_text(
        f"fileFormatVersion: 2\nguid: {guid}\nAudioImporter:\n  externalObjects: {{}}\n  serializedVersion: 7\n"
        f"  defaultSettings:\n    serializedVersion: 2\n    loadType: {load_type}\n"
        f"    sampleRateSetting: 0\n    sampleRateOverride: {RATE}\n    compressionFormat: {compression}\n"
        f"    quality: {quality:.2f}\n    conversionMode: 0\n  platformSettingOverrides: {{}}\n  forceToMono: 0\n"
        f"  normalize: 0\n  preloadAudioData: 1\n  loadInBackground: 0\n  ambisonic: 0\n  3D: {int(spatial)}\n"
        "  userData:\n  assetBundleName:\n  assetBundleVariant:\n", encoding="utf-8"
    )


def write(name, sound, peak, loop=False, spatial=False):
    mean = sum(sound) / len(sound)
    sound = [sample - mean for sample in sound]
    remove_edge(sound, loop)
    scale = peak * 32767 / max(abs(sample) for sample in sound)
    pcm = array("h", (round(sample * scale) for sample in sound))
    if sys.byteorder != "little":
        pcm.byteswap()
    path = OUTPUT / (name + ".wav")
    with wave.open(str(path), "wb") as output:
        output.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        output.writeframes(pcm.tobytes())
    import_meta(path, int(loop or spatial), int(loop or spatial), spatial)
    print(f"{path.name}: {len(sound) / RATE:.2f} s, peak {peak:.2f}, seam {abs(sound[0] - sound[-1]):.5f}")


def write_canyon_theme():
    # Same tempo, harmony, frame count and sampler loop as the common adaptive stems.
    beat = .4
    frames = round(32 * beat * RATE)
    lead_in = 1024
    left, right = blank(32 * beat), blank(32 * beat)
    phrases = (
        (69, 72, 76, 71), (69, 65, 72, 76), (67, 72, 79, 76), (74, 71, 67, 71),
        (69, 76, 81, 79), (77, 76, 72, 69), (74, 77, 81, 84), (83, 80, 76, 71),
    )
    roots = (45, 41, 48, 43, 45, 41, 50, 40)

    def add(seconds, midi, gain, pan, decay):
        index = round(seconds * RATE)
        hz = frequency(midi)
        left_gain, right_gain = sqrt((1 - pan) / 2), sqrt((1 + pan) / 2)
        for i in range(round(RATE * min(.53, 5 / decay))):
            t = i / RATE
            phase = tau * hz * t
            body = sin(phase) + .21 * sin(phase * 2.01) * exp(-t * 15) + .08 * sin(phase * 3)
            value = body * gain * (1 - exp(-t * 370)) * exp(-t * decay)
            destination = (index + i) % frames
            left[destination] += value * left_gain
            right[destination] += value * right_gain

    for bar, phrase in enumerate(phrases):
        for strike, midi in enumerate(phrase):
            time = beat * (bar * 4 + (0, .75, 1.75, 3)[strike])
            pan = -.34 if strike % 2 == 0 else .31
            add(time, midi, .15 if strike == 0 else .116, pan, 8.5)
            add(time + beat * .75, midi, .034, -pan, 11)
        for downbeat in (0, 2):
            add(beat * (bar * 4 + downbeat), roots[bar], .095, 0, 14)
            add(beat * (bar * 4 + downbeat) + .005, roots[bar] - 12, .082, 0, 18)

    for channel in (left, right):
        mean = sum(channel) / frames
        for i in range(frames):
            channel[i] -= mean
        remove_edge(channel, True)
    scale = .34 * 32767 / max(max(map(abs, left)), max(map(abs, right)))
    samples = array("h", (round(value * scale) for pair in zip(left, right) for value in pair))
    if sys.byteorder != "little":
        samples.byteswap()

    def chunk(kind, data):
        return kind + struct.pack("<I", len(data)) + data

    fmt = struct.pack("<HHIIHH", 1, 2, RATE, RATE * 4, 4, 16)
    sampler = struct.pack("<15I", 0, 0, round(1e9 / RATE), 60, 0, 0, 0, 1, 0,
                          0, 0, lead_in, lead_in + frames - 1, 0, 0)
    payload = b"WAVE" + chunk(b"fmt ", fmt) + chunk(b"smpl", sampler)
    payload += chunk(b"data", b"\0" * (lead_in * 4) + samples.tobytes())
    path = OUTPUT / "numerion-race-canyon.wav"
    path.write_bytes(b"RIFF" + struct.pack("<I", len(payload)) + payload)
    import_meta(path, 0, 1, False, .56)
    print(f"{path.name}: {frames / RATE:.2f} s loop, peak .34, 32 aligned beats")


def write_arena_shield_break():
    shield = blank(.42)
    brush(shield, .001, .079, 6271, 820, 7800, .80)
    brush(shield, .042, .119, 6272, 310, 5100, .64)
    sweep(shield, .002, .111, 390, 124, .43)
    notes(shield, [(0, 69, .64, 20), (.053, 82, .42, 18), (.097, 89, .24, 19)], True)
    write("arena-shield-break", shield, .56)


def main():
    for kind, name in enumerate(("campus", "tide", "crystal")):
        write("arena-ambience-" + name, ambient_arena(kind), .37, loop=True)

    countdown = blank(.17)
    notes(countdown, [(0, 71, .91, 31), (.008, 83, .26, 51)], True)
    write("arena-countdown", countdown, .49)

    start = blank(.50)
    notes(start, [(0, 67, .91, 11), (.015, 74, .55, 13), (.11, 79, .78, 14)], True)
    sweep(start, .015, .19, 240, 550, .28)
    write("arena-round-start", start, .61)

    reload = blank(.27)
    brush(reload, .007, .075, 6201, 690, 5000, 1.03)
    brush(reload, .136, .074, 6202, 285, 3400, 1.19)
    notes(reload, [(.008, 45, .58, 29), (.153, 56, .64, 31), (.162, 68, .18, 39)], True)
    sweep(reload, .045, .098, 164, 224, .19)
    write("arena-reload", reload, .54)
    write_arena_shield_break()

    vector = blank(.19)
    sweep(vector, .001, .092, 680, 1430, .63)
    brush(vector, 0, .055, 6230, 760, 5900, .48)
    note(vector, .016, 79, .42, 31)
    write("arena-pulse-vector", vector, .51)

    quasar = blank(.35)
    sweep(quasar, .001, .172, 236, 74, .73)
    brush(quasar, 0, .124, 6240, 98, 4200, .91)
    notes(quasar, [(0, 44, .53, 20), (.036, 57, .32, 25), (.089, 40, .26, 22)])
    write("arena-pulse-quasar", quasar, .67)

    for name, phrase in (
        ("win", ((0, 62), (.115, 69), (.225, 74), (.34, 78))),
        ("draw", ((0, 64), (.14, 69), (.29, 72))),
        ("loss", ((0, 69), (.14, 65), (.29, 62))),
    ):
        result = blank(.86)
        notes(result, [(at, midi, .73, 8.2) for at, midi in phrase], True)
        write("arena-round-" + name, result, .56)

    step = blank(.38)
    notes(step, [(0, 74, .71, 23), (.07, 81, .79, 16), (.129, 86, .31, 16)])
    sweep(step, .03, .13, 365, 650, .17)
    write("wild-coop-progress", step, .49)

    complete = blank(.95)
    notes(complete, [(0, 62, .66, 12), (.108, 69, .73, 12), (.21, 74, .76, 11),
                     (.32, 78, .51, 8), (.40, 81, .52, 8), (.50, 86, .43, 10)])
    sweep(complete, .16, .34, 183, 600, .18)
    write("wild-coop-complete", complete, .61)

    for kind, name in enumerate(("canyon-pennant", "canyon-crosswind", "canyon-rotor", "canyon-lee")):
        write("race-ambience-" + name, canyon_landmark(kind), .47, spatial=True)
    write_canyon_theme()


if __name__ == "__main__":
    main()
