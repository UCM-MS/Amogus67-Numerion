"""Render the original instrumental Numerion title and exploration theme."""

from pathlib import Path
import wave

import numpy as np


RATE = 32000
BPM = 104
BEAT = 60 / BPM
ROOT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"

# The notes are MIDI numbers. Each chord begins with its bass, followed by the voicing.
HOME = (
    (38, (57, 62, 64, 66)),  # Dadd9
    (37, (57, 59, 64, 69)),  # Aadd9/C#
    (35, (57, 59, 62, 66)),  # Bm7
    (43, (55, 59, 62, 66)),  # Gmaj7
    (42, (57, 62, 64, 69)),  # Dadd9/F#
    (40, (55, 59, 62, 64)),  # Em7
    (43, (57, 59, 62, 67)),  # Gadd9
    (45, (57, 61, 64, 69)),  # A
)
BRIDGE = (
    (35, (57, 59, 62, 66)),
    (42, (54, 57, 61, 66)),
    (43, (55, 59, 62, 66)),
    (38, (57, 62, 64, 66)),
    (40, (55, 59, 62, 64)),
    (38, (57, 59, 62, 66)),
    (43, (55, 59, 62, 67)),
    (45, (57, 62, 64, 69)),
)

# Beat, note, duration. An up-three, down-two hook returns with different voicings.
HOOK = (
    ((0, 78, .68), (.75, 81, .65), (1.5, 83, .41), (2, 81, .75), (3.25, 76, .57)),
    ((.25, 76, .59), (1, 73, .61), (1.75, 76, .4), (2.5, 81, 1.18)),
    ((0, 78, .70), (.75, 81, .65), (1.5, 83, .38), (2.25, 86, .83), (3.5, 81, .43)),
    ((.25, 78, .65), (1, 74, .71), (2, 71, .66), (3, 74, .85)),
    ((0, 78, .71), (.75, 81, .66), (1.5, 83, .4), (2, 81, .79), (3.25, 85, .53)),
    ((.25, 83, .58), (1, 79, .61), (1.75, 78, .43), (2.5, 76, 1.08)),
    ((0, 74, .68), (.75, 78, .63), (1.5, 79, .42), (2.25, 83, 1.25)),
    ((0, 81, .68), (1, 76, .64), (1.75, 73, .42), (2.5, 76, .62), (3.5, 69, .45)),
)
RESPONSE = (
    ((0, 71, .95), (1.5, 74, .37), (2, 78, 1.3)),
    ((.5, 76, .65), (1.5, 73, .49), (2.25, 69, 1.34)),
    ((0, 71, .7), (.75, 74, .62), (1.5, 78, .42), (2.25, 79, 1.19)),
    ((.5, 78, .59), (1.25, 76, .49), (2, 74, 1.47)),
    ((0, 76, .8), (1, 79, .54), (2, 83, .65), (3, 81, .59)),
    ((0, 78, .9), (1.5, 74, .65), (2.5, 71, 1.12)),
    ((.5, 74, .68), (1.5, 79, .67), (2.5, 83, 1.14)),
    ((0, 81, .77), (1, 78, .68), (2, 76, 1.21), (3.5, 81, .44)),
)


def render():
    frame_count = round(32 * 4 * BEAT * RATE)
    mix = np.zeros((frame_count, 2), dtype=np.float64)
    room = np.zeros_like(mix)
    rng = np.random.default_rng(911047)

    def place(bus, at, samples, gain, pan):
        start = round(at * BEAT * RATE) % frame_count
        samples = samples[:, None] * np.sqrt((1 + np.array([-pan, pan])) * .5) * gain
        first = min(len(samples), frame_count - start)
        bus[start:start + first] += samples[:first]
        bus[:len(samples) - first] += samples[first:]

    def note(voice, at, pitch, beats, gain, pan):
        duration = beats * BEAT
        attack = .34 if voice == "strings" else .018 if voice == "lead" else .009
        release = {"strings": .76, "lead": .34, "keys": .26, "bass": .15}[voice]
        time = np.arange(round((duration + release) * RATE)) / RATE
        envelope = np.sin(np.minimum(1, time / attack) * np.pi / 2) ** 2
        envelope *= np.cos(np.minimum(1, np.maximum(0, time - duration) / release) * np.pi / 2) ** 2
        phase = 2 * np.pi * (440 * 2 ** ((pitch - 69) / 12)) * time
        if voice == "lead":
            phase += .077 * np.sin(2 * np.pi * 4.5 * time) * np.minimum(1, time * 3)
            tone = np.sin(phase + np.sin(phase * 2) * (.12 + .42 * np.exp(-time * 9)))
            tone += .16 * np.sin(2.004 * phase) * np.exp(-time * 4)
            tone += .075 * np.sin(3.998 * phase) * np.exp(-time * 12)
            envelope *= .28 + .72 * np.exp(-time * 1.8)
        elif voice == "strings":
            tone = .5 * np.sin(phase * .997) + .5 * np.sin(phase * 1.003 + .4)
            tone += .18 * np.sin(phase * 2.002) + .085 * np.sin(phase * 3.006 + .3)
        elif voice == "bass":
            tone = np.sin(phase) + .23 * np.sin(phase * 2) * np.exp(-time * 3)
            envelope *= .54 + .46 * np.exp(-time * 2.5)
        else:
            tone = np.sin(phase) + .32 * np.sin(phase * 2.001) * np.exp(-time * 7)
            tone += .14 * np.sin(phase * 3.004) * np.exp(-time * 10)
            tone += .063 * np.sin(phase * 5.021) * np.exp(-time * 17)
            envelope *= .30 + .70 * np.exp(-time * 3.5)
        samples = tone * envelope
        place(mix, at, samples, gain, pan)
        if voice in {"lead", "keys"}:
            place(room, at, samples, gain * (.37 if voice == "lead" else .22), pan)

    def percussion(kind, at, gain, pan):
        time = np.arange(round((.21 if kind == "drum" else .10) * RATE)) / RATE
        noise = rng.normal(0, 1, len(time))
        filtered = np.convolve(noise, np.ones(11) / 11, mode="same")
        attack = 1 - np.exp(-time * 510)
        if kind == "drum":
            phase = 2 * np.pi * (61 * time + .46 * (1 - np.exp(-time * 28)))
            tone = (np.sin(phase) + .14 * filtered) * np.exp(-time * 28)
        elif kind == "wood":
            tone = (.65 * np.sin(2 * np.pi * 317 * time) + .35 * filtered) * np.exp(-time * 52)
        else:
            tone = (noise - filtered) * np.exp(-time * 68) * .32
        place(mix, at, attack * tone * np.minimum(1, (time[-1] - time) * 180), gain, pan)

    for bar, (bass, chord) in enumerate(HOME + BRIDGE + HOME + HOME):
        start = bar * 4
        bridge = 8 <= bar < 16
        finale = bar >= 24
        for index, pitch in enumerate(chord):
            note("strings", start - .16, pitch - 12, 3.72, .017 if bridge else .013, (index - 1.5) * .39)
        note("bass", start, bass, 1.61, .100, -.04)
        note("bass", start + 2.5, bass if bridge else bass + 12, .67, .060, -.04)
        pattern = ((0, 0), (.75, 2), (1.5, 1), (2, 3), (2.75, 2), (3.5, 1))
        if bridge:
            pattern = ((0, 1), (.5, 3), (2, 0), (3.25, 2))
        for index, (offset, chord_index) in enumerate(pattern):
            note("keys", start + offset, chord[chord_index], .57, .070 if index == 0 else .047,
                 -.28 if index % 2 == 0 else .32)
        phrase = (RESPONSE if bridge else HOOK)[bar % 8]
        for index, (offset, pitch, length) in enumerate(phrase):
            if finale and bar % 8 in (3, 5, 7) and index == 1:
                continue
            if finale and bar % 8 in (1, 3, 5, 7):
                pitch -= 12
            note("lead", start + offset + .024, pitch, length, (.150 if index == 0 else .118) * (.84 if finale else 1), .10)
        if 16 <= bar < 24 and bar % 2 == 0:
            note("keys", start + 2.5, chord[3] + 12, .53, .043, -.43)
            note("keys", start + 3.25, chord[2] + 12, .52, .035, -.43)
        if not bridge or bar >= 12:
            percussion("drum", start, .068 if finale else .094, 0)
            if bar % 2 == 0:
                percussion("drum", start + 2.5, .048, .07)
            percussion("wood", start + 1.025, .058, -.37)
            percussion("wood", start + 3.021, .051, .32)
            for offset in (.50, 1.55, 2.50, 3.56):
                percussion("brush", start + offset, .043, .20)

    # Circular taps keep the reverb tail and sustained chords continuous at the loop seam.
    for delay, gain, swap in ((.043, .19, True), (.073, .22, False), (.108, .16, True),
                              (.166, .12, False), (.224, .10, True), (.315, .075, False),
                              (.402, .05, True), (.523, .038, False)):
        mix += np.roll(room[:, ::-1] if swap else room, round(delay * RATE), axis=0) * gain
    mix -= mix.mean(axis=0)
    mix = np.tanh(mix * 1.7)
    mix *= .66 / np.max(np.abs(mix))
    return np.round(mix * 32767).astype("<i2")


if __name__ == "__main__":
    output = ROOT / "numerion-academy-theme.wav"
    pcm = render()
    with wave.open(str(output), "wb") as wav:
        wav.setnchannels(2)
        wav.setsampwidth(2)
        wav.setframerate(RATE)
        wav.writeframes(pcm.tobytes())
    samples = pcm.astype(np.float64) / 32767
    print(f"{output.name}: {len(samples) / RATE:.2f} s, peak {np.max(np.abs(samples)):.3f}, "
          f"RMS {np.sqrt(np.mean(samples ** 2)):.3f}, seam {np.max(np.abs(samples[0] - samples[-1])):.4f}")
