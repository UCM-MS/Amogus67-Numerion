"""Render five original paired boss themes and three cinematic handoffs for Numerion."""

from array import array
from dataclasses import dataclass
from functools import lru_cache
from math import cos, exp, pi, sin, sqrt, tau
from pathlib import Path
from sys import byteorder
import wave

from generate_chronicle_music import percussion


RATE = 24000
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"


@dataclass(frozen=True)
class Score:
    name: str
    bpm: int
    beats_per_bar: int
    voice: str
    bass: tuple
    chords: tuple
    melody: tuple
    drum_pattern: tuple


SCORES = (
    Score("cupola", 128, 3, "cello",
          (38, 45, 41, 43, 46, 45, 38, 45),
          ((53, 57, 62), (55, 61, 64), (53, 57, 60), (55, 58, 62),
           (58, 62, 65), (57, 61, 64), (53, 57, 62), (55, 61, 64)),
          ((74, 72, 69, 65), (69, 73, 76, 81), (77, 72, 69, 72), (74, 77, 79, 82),
           (81, 77, 74, 70), (76, 73, 69, 67), (74, 77, 81, 84), (82, 81, 76, 73)),
          ((0, 0, .29), (1.5, 1, .17), (2.5, 2, .07))),
    Score("threshold", 140, 4, "horn",
          (35, 43, 38, 42, 40, 43, 35, 42),
          ((54, 59, 62), (55, 59, 62), (54, 57, 62), (54, 58, 64),
           (55, 59, 64), (55, 62, 67), (54, 59, 66), (54, 58, 64)),
          ((78, 81, 83, 81), (79, 78, 74, 71), (74, 78, 81, 86), (85, 82, 78, 76),
           (76, 79, 83, 86), (86, 83, 79, 74), (83, 86, 90, 86), (85, 82, 78, 81)),
          ((0, 0, .31), (1.5, 1, .19), (2.5, 0, .21), (3.25, 1, .15))),
    Score("tidal", 121, 4, "reed",
          (45, 41, 48, 43, 45, 38, 41, 43),
          ((57, 60, 64), (53, 57, 60), (52, 55, 60), (55, 59, 62),
           (57, 60, 64), (53, 57, 62), (53, 60, 64), (55, 59, 62)),
          ((76, 79, 81, 84), (81, 77, 76, 72), (76, 79, 84, 83), (79, 74, 71, 74),
           (76, 81, 84, 88), (86, 81, 77, 74), (76, 77, 81, 84), (83, 81, 79, 74)),
          ((0, 0, .25), (1, 2, .085), (2, 1, .17), (3, 2, .12))),
    Score("mirror", 116, 3, "glass",
          (42, 38, 45, 40, 42, 38, 47, 44),
          ((54, 57, 61), (54, 57, 62), (57, 61, 64), (56, 59, 64),
           (54, 57, 61), (54, 57, 62), (54, 59, 62), (56, 60, 63)),
          ((78, 81, 85, 88), (86, 81, 78, 74), (76, 81, 85, 88), (88, 83, 80, 76),
           (85, 81, 78, 73), (74, 78, 81, 86), (86, 83, 78, 74), (75, 80, 84, 87)),
          ((0, 0, .24), (1.0, 2, .13), (2, 1, .16))),
    Score("signal", 153, 4, "signal",
          (40, 40, 43, 38, 36, 38, 40, 35),
          ((55, 59, 64), (55, 58, 62), (55, 59, 62), (54, 57, 62),
           (55, 60, 64), (54, 57, 62), (55, 59, 64), (54, 59, 63)),
          ((76, 79, 83, 88), (86, 82, 79, 76), (79, 83, 86, 91), (90, 86, 81, 74),
           (84, 79, 76, 72), (74, 78, 81, 86), (88, 86, 83, 79), (78, 75, 71, 78)),
          ((0, 0, .31), (.75, 2, .12), (1.5, 1, .18), (2, 0, .22), (3, 1, .20), (3.75, 2, .09))),
)


@lru_cache(maxsize=160)
def voice_samples(voice, pitch, frames):
    frequency = 440 * 2 ** ((pitch - 69) / 12)
    attack, release = {"cello": (.065, .23), "horn": (.036, .18), "reed": (.044, .24),
                       "glass": (.006, .31), "signal": (.009, .15), "pad": (.16, .31),
                       "bass": (.020, .13)}[voice]
    samples = array("f")
    duration = frames / RATE
    for i in range(frames + int(release * RATE)):
        t = i / RATE
        phase = tau * frequency * t
        fade = sin(min(1, t / attack) * pi / 2) ** 2 * cos(min(1, max(0, t - duration) / release) * pi / 2) ** 2
        if voice == "glass":
            tone = sin(phase) * exp(-3.2 * t) + .27 * sin(phase * 2.014) * exp(-7 * t)
            tone += .14 * sin(phase * 3.95) * exp(-18 * t)
        elif voice == "signal":
            tone = (sin(phase) + .21 * sin(phase * 2.002) + .17 * sin(phase * 3.009)) * exp(-2.5 * t)
        elif voice == "reed":
            phase += .12 * sin(tau * 5.15 * t) * min(1, t * 7)
            tone = sin(phase) + .21 * sin(3 * phase) + .06 * sin(5 * phase)
        elif voice == "pad":
            tone = .55 * sin(phase * .996) + .45 * sin(phase * 1.004 + .41) + .13 * sin(2 * phase)
        elif voice == "cello":
            phase += .17 * sin(tau * 4.35 * t) * min(1, t * 5)
            tone = .82 * sin(phase) + .26 * sin(phase * 2.001) + .13 * sin(phase * 3.007)
        else:
            grit = .27 if voice == "horn" else .17
            tone = sin(phase) + grit * sin(2 * phase) + grit * .55 * sin(3 * phase) * exp(-5 * t)
        samples.append(tone * fade)
    return samples


def mix(stem, at, samples, gain, pan=0, loop=True):
    frames = len(stem) // 2
    left = gain * sqrt((1 - pan) / 2)
    right = gain * sqrt((1 + pan) / 2)
    for frame, sample in enumerate(samples, at):
        if not loop and frame >= frames:
            break
        cursor = frame % frames * 2
        stem[cursor] += sample * left
        stem[cursor + 1] += sample * right


def note(stem, beat, at, voice, pitch, duration, gain, pan=0, echo=False):
    sound = voice_samples(voice, pitch, round(duration * beat * RATE))
    mix(stem, round(at * beat * RATE), sound, gain, pan)
    if echo:
        mix(stem, round((at + .375) * beat * RATE), sound, gain * .22, -pan)
        mix(stem, round((at + .75) * beat * RATE), sound, gain * .1, -pan * .6)


def write(name, stem):
    assert max(abs(value) for value in stem) < .90
    pcm = array("h", (round(value * 32767) for value in stem))
    if byteorder != "little":
        pcm.byteswap()
    with wave.open(str(OUTPUT / f"numerion-{name}.wav"), "wb") as stream:
        stream.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(pcm.tobytes())


def render_score(score):
    beat = 60 / score.bpm
    bar_length = score.beats_per_bar
    phrase = tuple(range(8)) + (4, 5, 6, 7)
    size = 2 * round(RATE * beat * bar_length * len(phrase))
    bed = array("f", [0]) * size
    pressure = array("f", [0]) * size
    drums = [percussion(kind) for kind in range(3)]
    for bar, phrase_index in enumerate(phrase):
        at = bar * bar_length
        chord = score.chords[phrase_index]
        root = score.bass[phrase_index]
        for lane, pitch in enumerate(chord):
            note(bed, beat, at - .27, "pad", pitch, bar_length - .04, .049, (lane - 1) * .56)
        note(bed, beat, at, "bass", root, .99, .16)
        note(bed, beat, at + bar_length * .59, "bass", root + 12, .65, .10)

        phrase_notes = score.melody[phrase_index]
        if score.name == "mirror" and bar >= 8 and bar % 2 == 0:
            phrase_notes = tuple(reversed(phrase_notes))
        for idx, pitch in enumerate(phrase_notes):
            note(bed, beat, at + bar_length * (.08 + .23 * idx), score.voice, pitch,
                 (.69, .56, .73, .64)[idx], .12 + .013 * (idx % 2), (-1 if idx % 2 == 0 else 1) * .22, True)
        for idx in range(bar_length * 2):
            pitch = chord[(idx + phrase_index) % 3] + 12
            accent = .064 if idx % 2 == 0 else .037
            note(pressure, beat, at + .5 * idx, "glass" if score.voice != "glass" else "signal",
                 pitch, .42, accent, -.45 + .90 * idx / (bar_length * 2), idx == 0)
        for offset, kind, gain in score.drum_pattern:
            mix(pressure, round((at + offset) * beat * RATE), drums[kind], gain, -.23 if kind == 2 else 0)
    write("saga-" + score.name, bed)
    write("saga-" + score.name + "-drive", pressure)


def render_cues():
    cues = (
        ("echo", 1.05, ((0, "horn", 47, .34), (.14, "glass", 66, .34), (.30, "glass", 71, .27))),
        ("reveal", 1.04, ((0, "bass", 38, .42), (.12, "cello", 57, .44), (.28, "horn", 62, .37), (.39, "glass", 74, .25))),
        ("arrival", 1.2, ((0, "reed", 67, .28), (.16, "glass", 72, .35), (.31, "glass", 76, .36), (.47, "pad", 79, .44))),
    )
    for name, duration, cuescore in cues:
        buffer = array("f", [0]) * (2 * round(duration * RATE))
        for index, (start, voice, pitch, length) in enumerate(cuescore):
            mix(buffer, round(start * RATE), voice_samples(voice, pitch, round(length * RATE)),
                .20, -.28 + index * .17, loop=False)
        for frame in range(int(.055 * RATE)):
            end = len(buffer) - 2 * frame
            gain = frame / (.055 * RATE)
            buffer[end - 2] *= gain
            buffer[end - 1] *= gain
        write("saga-cue-" + name, buffer)


if __name__ == "__main__":
    for theme in SCORES:
        render_score(theme)
    render_cues()
