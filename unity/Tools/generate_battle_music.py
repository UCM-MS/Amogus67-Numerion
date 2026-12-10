"""Render the original Numerion duel theme as a seamless stereo loop."""

from pathlib import Path
import wave

import numpy as np


RATE = 32000
BEAT = 60 / 144
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio/numerion-battle-theme.wav"

# MIDI bass followed by an open inner voicing.
BM = (35, (54, 59, 62))
G = (43, (55, 59, 62))
D = (38, (57, 62, 66))
A = (45, (57, 61, 64))
EM = (40, (55, 59, 64))
FS = (42, (54, 58, 64))
RALLY = (BM, G, D, A, BM, G, EM, FS)
COUNTER = (EM, G, BM, A, EM, G, D, FS)
HARMONY = RALLY + COUNTER + RALLY

# The academy's F#–A–B–A figure opens the rally in its relative minor.
CALL = (
    ((.125, 78, .55), (.875, 81, .48), (1.5, 83, .44), (2, 81, .62), (3, 76, .43)),
    ((0, 79, .70), (1, 78, .40), (1.5, 74, .49), (2.25, 71, .90)),
    ((0, 74, .53), (.75, 78, .51), (1.5, 81, .57), (2.5, 86, .81)),
    ((0, 85, .73), (1, 81, .45), (1.75, 76, .62), (3, 81, .62)),
    ((0, 78, .53), (.75, 81, .51), (1.5, 83, .44), (2, 86, .76), (3, 85, .56)),
    ((0, 83, .63), (1, 79, .51), (1.75, 78, .38), (2.25, 74, 1.12)),
    ((0, 76, .49), (.75, 79, .39), (1.25, 83, .73), (2.25, 86, .65), (3.25, 88, .52)),
    ((0, 85, .54), (.75, 82, .51), (1.5, 78, .71), (2.75, 76, .48), (3.5, 78, .32)),
)
REPLY = (
    ((.5, 67, .60), (1.5, 71, .48), (2.25, 76, 1.12)),
    ((0, 74, .74), (1.5, 71, .64), (2.75, 67, .52)),
    ((.25, 66, .61), (1.25, 69, .43), (2, 71, .63), (3, 74, .58)),
    ((0, 73, .67), (1, 76, .47), (1.75, 81, 1.34)),
    ((.5, 79, .49), (1.25, 76, .46), (2, 74, .64), (3, 71, .55)),
    ((.25, 67, .54), (1, 71, .57), (2, 74, .80), (3.25, 79, .48)),
    ((0, 81, .57), (.75, 78, .55), (1.5, 76, .48), (2.25, 74, 1.14)),
    ((0, 73, .63), (.75, 76, .52), (1.5, 78, .56), (2.25, 82, .60), (3, 85, .69)),
)


def render():
    frame_count = round(len(HARMONY) * 4 * BEAT * RATE)
    mix = np.zeros((frame_count, 2))
    space = np.zeros_like(mix)
    random = np.random.default_rng(310702)

    def place(bus, at, mono, gain, pan):
        start = round(at * BEAT * RATE) % frame_count
        signal = mono[:, None] * gain * np.sqrt((1 + np.array([-pan, pan])) / 2)
        first = min(len(signal), frame_count - start)
        bus[start:start + first] += signal[:first]
        bus[:len(signal) - first] += signal[first:]

    def note(voice, at, pitch, length, gain, pan):
        attack, release = {
            "horn": (.036, .17), "mallet": (.005, .25), "pulse": (.009, .09),
            "bass": (.019, .13), "strings": (.14, .35),
        }[voice]
        duration = length * BEAT
        t = np.arange(round((duration + release) * RATE)) / RATE
        onset = np.sin(np.minimum(1, t / attack) * np.pi / 2) ** 2
        tail = np.cos(np.clip((t - duration) / release, 0, 1) * np.pi / 2) ** 2
        phase = 2 * np.pi * (440 * 2 ** ((pitch - 69) / 12)) * t

        if voice == "horn":
            phase += .045 * np.sin(2 * np.pi * 4.7 * t) * np.minimum(1, t * 6)
            brass = .32 * np.sin(2 * phase) + .22 * np.sin(3 * phase)
            body = np.sin(phase) + brass * (.64 + .36 * np.exp(-t * 3))
            body += .10 * np.sin(4 * phase) * np.exp(-t * 7)
        elif voice == "mallet":
            body = (np.sin(phase) + .27 * np.sin(phase * 2.01) * np.exp(-t * 11)) * np.exp(-t * 5)
            body += .12 * np.sin(phase * 3.97) * np.exp(-t * 19)
        elif voice == "pulse":
            body = (.72 * np.sin(phase) + .30 * np.sin(phase * 2.001)) * np.exp(-t * 9)
            body += .19 * np.sin(phase * 3.003) * np.exp(-t * 13)
        elif voice == "bass":
            body = np.sin(phase) + .20 * np.sin(phase * 2) + .11 * np.sin(phase * 3) * np.exp(-t * 10)
        else:
            body = .48 * np.sin(phase * .997) + .52 * np.sin(phase * 1.003 + .37)
            body += .24 * np.sin(phase * 1.999) + .10 * np.sin(phase * 3.002)

        sound = body * onset * tail
        place(mix, at, sound, gain, pan)
        if voice in ("horn", "mallet", "strings"):
            place(space, at, sound, gain * .5, pan)

    def drum(voice, at, gain, pan=0):
        t = np.arange(round({"kick": .28, "rim": .16, "brush": .09, "tom": .22}[voice] * RATE)) / RATE
        noise = random.normal(0, 1, len(t))
        smooth = np.convolve(noise, np.ones(12) / 12, mode="same")
        if voice == "kick":
            phase = 2 * np.pi * (51 * t + 1.55 * (1 - np.exp(-t * 35)))
            tone = np.sin(phase) * np.exp(-t * 19) + .10 * smooth * np.exp(-t * 47)
        elif voice == "rim":
            tone = (.58 * smooth + .25 * (noise - smooth)) * np.exp(-t * 32)
            tone += .18 * np.sin(2 * np.pi * 174 * t) * np.exp(-t * 28)
        elif voice == "tom":
            phase = 2 * np.pi * (102 * t + 1.2 * (1 - np.exp(-t * 17)))
            tone = (.75 * np.sin(phase) + .18 * smooth) * np.exp(-t * 23)
        else:
            tone = .43 * (noise - smooth) * np.exp(-t * 63)
        envelope = (1 - np.exp(-t * 600)) * np.minimum(1, (t[-1] - t) * 130)
        place(mix, at, tone * envelope, gain, pan)

    for bar, (bass, chord) in enumerate(HARMONY):
        start = bar * 4
        middle = 8 <= bar < 16
        final = bar >= 16
        for index, pitch in enumerate(chord):
            note("strings", start - .14, pitch, 3.72, .022 if middle else .017, (index - 1) * .48)
        for offset, pitch, length in ((0, bass, .71), (1, bass, .41), (1.75, bass + 12, .33),
                                      (2.5, bass, .68), (3.5, bass + 12, .33)):
            note("bass", start + offset, pitch, length, .112 if offset == 0 else .084, 0)
        for step, chord_index in enumerate((0, 1, 2, 1, 0, 2, 1, 2)):
            if middle and step in (2, 6):
                continue
            note("pulse", start + step * .5, chord[chord_index] + (12 if step % 3 == 2 else 0),
                 .31, .068 if step % 2 == 0 else .045, -.44 if step % 2 == 0 else .44)
        phrase = (REPLY if middle else CALL)[bar % 8]
        for index, (offset, pitch, length) in enumerate(phrase):
            note("mallet" if middle else "horn", start + offset, pitch, length, .105 if middle else .126, .11)
            if final or index == 0:
                note("mallet", start + offset, pitch + (12 if final and index == 0 else 0),
                     length * .6, .033, -.30)
        drum("kick", start, .172 if not middle else .136)
        drum("kick", start + (2.5 if bar % 2 else 2), .128)
        if final and bar % 2 == 0:
            drum("kick", start + 1.75, .088)
        for offset in (1, 3):
            drum("rim", start + offset, .108 if not middle else .078, -.18 if offset == 1 else .24)
        for offset in (.5, 1.5, 2.5, 3.5):
            drum("brush", start + offset, .043 if final else .035, .34)
        if bar % 8 == 7:
            drum("tom", start + 3.25, .110, -.26)
            drum("tom", start + 3.75, .103, .30)

    # The loop carries its room reflections into the next pass.
    for delay, gain, swap in ((.041, .19, True), (.063, .20, False), (.096, .16, True),
                              (.153, .12, False), (.214, .09, True), (.304, .05, False)):
        reflection = space[:, ::-1] if swap else space
        mix += np.roll(reflection, round(delay * RATE), axis=0) * gain
    mix -= mix.mean(axis=0)
    mix = np.tanh(mix * 1.68)
    mix *= .66 / np.max(np.abs(mix))
    # Match the PCM boundary without silencing the room tone or the downbeat.
    edge_frames = round(.008 * RATE)
    taper = (np.cos(np.linspace(0, np.pi, edge_frames)) + 1) / 2
    correction = taper[:, None] * (mix[0] - mix[-1]) / 2
    mix[:edge_frames] -= correction
    mix[-edge_frames:] += correction[::-1]
    return np.round(mix * 32767).astype("<i2")


if __name__ == "__main__":
    pcm = render()
    with wave.open(str(OUTPUT), "wb") as wav:
        wav.setnchannels(2)
        wav.setsampwidth(2)
        wav.setframerate(RATE)
        wav.writeframes(pcm.tobytes())
    samples = pcm.astype(np.float64) / 32767
    print(f"{OUTPUT.name}: {len(samples) / RATE:.2f} s, peak {np.max(np.abs(samples)):.3f}, "
          f"RMS {np.sqrt(np.mean(samples ** 2)):.3f}, seam {np.max(np.abs(samples[0] - samples[-1])):.4f}")
