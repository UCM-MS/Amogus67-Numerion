"""Render the original, phase-aligned stems for Numerion's Cloud Circuit."""

import math
from pathlib import Path
import struct

import numpy as np


RATE = 24000
BEAT = RATE * 60 // 150
LOOP = BEAT * 32
LEAD_IN = 1024  # Prevent an AAC encoder's initial padding from eating the downbeat.
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"
STEMS = ("theme", "drive", "action", "final")

# A minor with a brighter C-major landing and a rising turnaround.
HARMONY = (
    (45, (57, 60, 64, 71)), (41, (57, 60, 64, 69)),
    (48, (55, 60, 64, 67)), (43, (55, 59, 62, 69)),
    (45, (57, 60, 64, 71)), (41, (57, 60, 65, 69)),
    (50, (57, 60, 65, 72)), (40, (56, 59, 62, 68)),
)
THEME = (
    ((.5, 76), (1, 79), (1.75, 81), (3, 76)),
    ((0, 77), (1.25, 76), (2.25, 72), (3.5, 69)),
    ((.5, 72), (1, 76), (1.75, 79), (3, 76)),
    ((0, 74), (1.25, 71), (2, 69), (3.5, 71)),
    ((.5, 76), (1, 79), (1.75, 81), (3, 83)),
    ((0, 84), (1.25, 81), (2.25, 77), (3.5, 76)),
    ((.5, 77), (1, 81), (2, 84), (3, 81)),
    ((0, 80), (1.25, 76), (2, 74), (3, 71)),
)


def render():
    buses = np.zeros((4, LOOP, 2), dtype=np.float64)
    rng = np.random.default_rng(17031)

    def add(stem, beat, signal, gain, pan=0):
        start = round(beat * BEAT) % LOOP
        stereo = signal[:, None] * gain * np.sqrt((1 + np.array([-pan, pan])) / 2)
        first = min(len(stereo), LOOP - start)
        buses[stem, start:start + first] += stereo[:first]
        buses[stem, :len(stereo) - first] += stereo[first:]

    def note(stem, beat, midi, beats, gain, pan, instrument):
        attack, release = {"lead": (.008, .12), "pad": (.095, .29), "pluck": (.006, .08),
                           "bass": (.009, .09), "brass": (.028, .16)}[instrument]
        duration = beats * BEAT / RATE
        t = np.arange(round((duration + release) * RATE)) / RATE
        phase = math.tau * (440 * 2 ** ((midi - 69) / 12)) * t
        if instrument == "pad":
            voice = .43 * np.sin(phase * .997) + .42 * np.sin(phase * 1.003 + .5) + .17 * np.sin(phase * 2)
        elif instrument == "bass":
            voice = np.sin(phase) + (.32 * np.sin(phase * 2) + .13 * np.sin(phase * 3)) * np.exp(-t * 8)
        elif instrument == "pluck":
            voice = (np.sin(phase) + .46 * np.sin(2 * phase) * np.exp(-t * 15)) * np.exp(-t * 9)
        elif instrument == "brass":
            vibrato = .09 * np.sin(math.tau * 5.7 * t) * np.minimum(1, t * 7)
            voice = np.sin(phase + vibrato) + (.27 * np.sin(2 * phase) + .18 * np.sin(3 * phase)) * np.exp(-t * 4)
        else:
            voice = .74 * np.sin(phase) + .23 * np.sin(2 * phase) + .11 * np.sin(phase * 2.996) * np.exp(-t * 13)
        envelope = np.sin(np.minimum(1, t / attack) * np.pi / 2) ** 2
        envelope *= np.cos(np.clip((t - duration) / release, 0, 1) * np.pi / 2) ** 2
        signal = voice * envelope
        add(stem, beat, signal, gain, pan)
        if instrument in ("brass", "lead"):
            add(stem, beat + .75, signal, gain * .13, -.38 if pan >= 0 else .38)
            add(stem, beat + 1.5, signal, gain * .07, .40 if pan >= 0 else -.40)

    def drum(stem, beat, instrument, gain, pan=0):
        duration = {"kick": .25, "clap": .17, "hat": .10, "tom": .23}[instrument]
        t = np.arange(round(duration * RATE)) / RATE
        noise = rng.uniform(-1, 1, len(t))
        low = np.convolve(noise, np.ones(11) / 11, mode="same")
        if instrument == "kick":
            wave = np.sin(math.tau * (49 * t + 1.7 * (1 - np.exp(-t * 43))))
            wave = wave * np.exp(-t * 19) + (noise - low) * .15 * np.exp(-t * 105)
        elif instrument == "clap":
            snap = sum(np.exp(-np.abs(t - offset) * 280) for offset in (.006, .017, .027))
            wave = (noise - low) * (.39 * snap + .56 * np.exp(-t * 27))
        elif instrument == "tom":
            phase = math.tau * (117 * t + .86 * (1 - np.exp(-t * 30)))
            wave = (.79 * np.sin(phase) + .21 * low) * np.exp(-t * 19)
        else:
            wave = (noise - low) * np.exp(-t * 43)
        fade = np.minimum(1, t * 900) * np.minimum(1, (duration - t) * 240)
        add(stem, beat, wave * fade, gain, pan)

    for bar, (root, chord) in enumerate(HARMONY):
        beat = bar * 4
        for index, pitch in enumerate(chord):
            note(0, beat - .20, pitch, 3.96, .034, (index - 1.5) * .32, "pad")
        for index, (offset, pitch) in enumerate(THEME[bar]):
            length = .42 if index in (0, 1) else .62
            note(0, beat + offset, pitch, length, .145, .10, "lead")
        for offset in (0, 2):
            drum(0, beat + offset, "kick", .18)
        for offset in (1, 3):
            drum(0, beat + offset, "clap", .105, .11)
        for offset, octave, length in ((0, 0, .60), (.75, 0, .26), (1.5, 12, .39), (2.25, 0, .59), (3.5, 12, .30)):
            note(1, beat + offset, root + octave, length, .168 if octave == 0 else .105, 0, "bass")
        for step in range(8):
            offset = .5 * step + .25
            drum(1, beat + offset, "hat", .065 if step % 2 else .045, -.33 if step % 2 else .33)
            note(1, beat + offset, chord[(step + bar) % 4] + (12 if step % 4 == 3 else 0), .22, .069,
                 .37 if step % 2 else -.37, "pluck")
        for step in (0, 1, 3, 5, 6, 7, 9, 11, 12, 13, 15):
            note(2, beat + .25 * step, chord[(step + 1) % 4] + 12, .17, .092, -.58 if step % 2 else .58, "pluck")
        for offset in (0, 1.5, 2.75, 3.5):
            drum(2, beat + offset, "tom", .09 if offset == 0 else .06, -.27 if offset % 2 else .24)
        for offset, pitch in ((0, chord[1] + 12), (.75, chord[2] + 12), (1.5, chord[3] + 12), (2.75, chord[2] + 12)):
            note(3, beat + offset, pitch, .62 if offset == 2.75 else .44, .127, -.12, "brass")
        for offset in (1, 3):
            drum(3, beat + offset, "kick", .097)

    buses -= buses.mean(axis=1, keepdims=True)
    # The mix stays below the limit even with all stems fully open together.
    # Each stem keeps its relative level and its aligned, circulating tails.
    total = np.sum(np.abs(buses), axis=0).max()
    buses *= .72 / total
    edge = round(.004 * RATE)
    taper = (np.cos(np.linspace(0, np.pi, edge)) + 1) / 2
    correction = (buses[:, 0] - buses[:, -1])[:, None, :] * taper[None, :, None] / 2
    buses[:, :edge] -= correction
    buses[:, -edge:] += correction[:, ::-1]
    return np.round(buses * 32767).astype("<i2")


def chunk(name, payload):
    return name + struct.pack("<I", len(payload)) + payload + b"\0" * (len(payload) % 2)


def write(path, samples):
    fmt = struct.pack("<HHIIHH", 1, 2, RATE, RATE * 4, 4, 16)
    sampler = struct.pack("<15I", 0, 0, round(1e9 / RATE), 60, 0, 0, 0, 1, 0,
                          0, 0, LEAD_IN, LEAD_IN + LOOP - 1, 0, 0)
    payload = b"WAVE" + chunk(b"fmt ", fmt) + chunk(b"smpl", sampler)
    payload += chunk(b"data", b"\0" * (LEAD_IN * 4) + samples.tobytes())
    path.write_bytes(b"RIFF" + struct.pack("<I", len(payload)) + payload)


if __name__ == "__main__":
    stems = render()
    for name, pcm in zip(STEMS, stems):
        path = OUTPUT / f"numerion-race-{name}.wav"
        write(path, pcm)
        samples = pcm.astype(np.float64) / 32767
        print(f"{path.name}: {len(samples) / RATE:.2f}s, peak {abs(samples).max():.3f}, "
              f"RMS {np.sqrt(np.mean(samples ** 2)):.3f}, seam {abs(samples[0] - samples[-1]).max():.5f}")
