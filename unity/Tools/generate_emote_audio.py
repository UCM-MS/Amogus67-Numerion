"""Generate original deterministic gesture and chat cues."""
from pathlib import Path
import argparse
import math
import random
import struct
import uuid
import wave

RATE=44100
MONO_RATE = 24000
ROOT=Path(__file__).resolve().parents[1]/'Assets/Lumen/Resources/Audio'
NEW_GESTURES = {
    'shuffle': 4, 'moonwalk': 4.1, 'robot': 3.8, 'spin': 3.2, 'highfive': 2.4, 'bow': 2.65,
    'victory': 2.4, 'drumroll': 2.8, 'starlight': 3.1, 'orbit': 3.4,
}
MONO_GESTURES = {'copper-step': 4.0, 'portal-groove': 4.4, 'field-flute': 3.2, 'star-sketch': 3.6}
CHAT_CUES = {'chat-incoming': .32, 'chat-delivered': .20}


def render_mono(kind):
    seconds = MONO_GESTURES[kind]
    mix = [0.0] * round(seconds * MONO_RATE)
    rng = random.Random(kind)

    def place(at, length, attack, gain, voice):
        start = round(at * MONO_RATE)
        count = min(round(length * MONO_RATE), len(mix) - start)
        for i in range(count):
            t = i / MONO_RATE
            fade = min(1.0, t / attack, (count - 1 - i) / (MONO_RATE * .025))
            mix[start + i] += fade * gain * voice(t)

    def ring(at, pitch, gain, length, partials):
        # Each mode has independent frequency, gain, and ringing time.
        modes = [(math.tau * pitch * ratio, amplitude, decay)
                 for ratio, amplitude, decay in partials]
        place(at, length, .003, gain,
              lambda t: sum(a * math.sin(w * t) * math.exp(-d * t) for w, a, d in modes))

    def noise(at, length, gain, decay, smoothing, bright=False):
        air = 0.0

        def grain(t):
            nonlocal air
            white = rng.uniform(-1.0, 1.0)
            air += smoothing * (white - air)
            sample = white - air * .55 if bright else air
            return sample * math.exp(-decay * t)

        place(at, length, .004, gain, grain)

    if kind == 'copper-step':
        copper = ((1, 1, 15), (1.52, .24, 24), (2.41, .21, 17), (3.78, .09, 38))
        sole = ((1, 1, 50), (2.18, .35, 65))
        reed = ((1, 1, 9), (2, .18, 14), (3, .14, 26))
        for index, pitch in enumerate((392, 587.33, 523.25, 587.33, 659.26, 523.25, 440, 392)):
            beat = .36 + index * .45
            down = index % 2 == 0
            ring(beat, 124 if down else 181, .30 if down else .19, .12, sole)
            noise(beat, .13, .24 if down else .18, 32, .31)
            ring(beat + .015, pitch, .18 if down else .13, .40, copper)
            if index in (1, 3, 5):
                ring(beat + .235, pitch * .75, .14, .23, reed)
            if index in (3, 7):
                ring(beat + .12, pitch * 2, .08, .25, copper)
        ring(3.55, 196, .12, .43, reed)
    elif kind == 'portal-groove':
        def kick(t):
            phase = math.tau * (51 * t + 1.55 * (1 - math.exp(-55 * t)))
            return math.sin(phase) * math.exp(-19 * t)

        for index, pitch in enumerate((98, 116.54, 130.81, 155.56, 130.81, 116.54, 155.56, 196)):
            beat = .40 + index * .50
            place(beat, .25, .002, .40 if index % 2 == 0 else .32, kick)
            noise(beat + .004, .063, .16, 46, .72, bright=True)
            if index % 2:
                noise(beat + .021, .14, .30, 20, .76, bright=True)
            if index < 7:
                noise(beat + .26, .09, .14, 31, .72, bright=True)

            def synth(t, hz=pitch):
                carrier = math.tau * hz * t
                modulation = 1.9 * math.sin(carrier * 2.0) * math.exp(-11 * t)
                return math.sin(carrier + modulation) * math.exp(-10 * t)
            place(beat + .085, .32, .013, .34, synth)
        ring(3.973, 392, .12, .39, ((1, 1, 9), (2.01, .24, 15), (4.02, .06, 19)))
    elif kind == 'field-flute':
        for at, pitch, length in (
            (.38, 440, .34), (.80, 523.25, .31), (1.24, 587.33, .35),
            (1.62, 659.26, .35), (2.05, 783.99, .34), (2.52, 880, .60),
        ):
            def flute(t, hz=pitch, seconds=length):
                phase = math.tau * hz * t - 1.9 * (1 - math.exp(-19 * t))
                phase += .22 * math.sin(math.tau * 5.4 * t) * min(1, t * 7)
                breath = rng.uniform(-1.0, 1.0) * .075
                tone = math.sin(phase) + .29 * math.sin(phase * 2) + .08 * math.sin(phase * 3)
                return (tone + breath) * min(1, (seconds - t) / .095)
            place(at, length, .048, .30, flute)
            place(at + .103, length, .072, .055, flute)
    else:  # star-sketch
        glass = ((1, 1, 8), (2.01, .29, 11), (2.78, .38, 16), (4.08, .15, 22))
        for at, pitch in ((.58, 659.26), (1.25, 830.61), (1.93, 987.77)):
            noise(at - .10, .18, .13, 7, .065)
            ring(at, pitch, .27, .54, glass)
            ring(at + .048, pitch * 1.5, .083, .48, glass)
        for delay, pitch, gain in ((0, 659.26, .19), (.05, 987.77, .15), (.10, 1318.51, .10), (.17, 1975.53, .06)):
            ring(2.72 + delay, pitch, gain, .69, glass)

    # Keep sustained notes and sharp attacks at the same scale as the legacy cues.
    rms = math.sqrt(sum(sample * sample for sample in mix) / len(mix))
    peak = max(map(abs, mix))
    scale = min(1.0, .024 / rms, .25 / peak) * 32767
    return struct.pack(f'<{len(mix)}h', *(round(sample * scale) for sample in mix))


def render(kind):
    if kind in MONO_GESTURES:
        write_cue(kind, MONO_GESTURES[kind], 1, MONO_RATE, render_mono(kind))
        return

    import numpy as np
    seconds=CHAT_CUES.get(kind, NEW_GESTURES.get(kind, 2.8 if kind in ('cheer','dance','clap') else 1.15 if kind in ('heart','gg','salute') else .75))
    t=np.arange(round(seconds*RATE))/RATE
    result=np.zeros((len(t),2),dtype=np.float64)
    rng=np.random.default_rng(17017+sum(map(ord,kind)))
    def note(at,freq,length,gain,pan=0):
        x=t-at; alive=(x>=0)&(x<length); u=np.maximum(0,x)
        envelope=(1-np.exp(-u*160))*np.exp(-u*6/length)*alive
        tone=(np.sin(2*np.pi*freq*u)+.24*np.sin(2*np.pi*freq*2.003*u)+.08*np.sin(2*np.pi*freq*3.99*u))*envelope*gain
        result[:,0][:]+=tone*np.sqrt((1-pan)/2);result[:,1][:]+=tone*np.sqrt((1+pan)/2)
    def tap(at,low,gain,pan=0):
        x=t-at;u=np.maximum(0,x);noise=rng.standard_normal(len(t)); filtered=np.convolve(noise,np.ones(9)/9,mode='same')
        env=(1-np.exp(-u*900))*np.exp(-u*48)*(x>=0)
        tone=(filtered*.5+np.sin(2*np.pi*low*u)*np.exp(-u*34))*env*gain
        result[:,0]+=tone*np.sqrt(1-pan);result[:,1]+=tone*np.sqrt(1+pan)
    # New cues place their audible accents on the matching choreography contacts.
    if kind == 'victory':
        for at, bass, lead, pan in ((.35, 130.813, 392, -.18), (.86, 146.832, 440, .18), (1.35, 130.813, 523.251, 0)):
            tap(at, 112, .16, pan)
            note(at, bass, .32, .09, -pan)
            note(at + .02, lead, .45, .15, pan)
        note(1.48, 659.255, .62, .10, .18)
        note(1.57, 783.991, .70, .11, -.18)
    elif kind == 'drumroll':
        for index in range(7):
            at = .38 + index * .30
            pan = -.42 if index % 2 == 0 else .42
            tap(at, 112 if index % 2 == 0 else 183, .19, pan)
            tap(at + .023, 440 if index % 2 == 0 else 660, .065, -pan * .3)
            if index > 3:
                tap(at + .15, 310, .054, pan * .5)
        note(2.22, 523.251, .45, .13, 0)
    elif kind == 'starlight':
        for index, frequency in enumerate((293.665, 440, 587.33, 739.989, 880)):
            note(.42 + index * .22, frequency, .48, .10, -.36 + index * .18)
        tap(1.55, 523.251, .065, 0)
        note(1.55, 1174.659, .51, .10, .23)
        note(1.63, 1468.324, .44, .053, -.24)
        note(2.08, 587.33, .79, .10, -.18)
        note(2.14, 880, .67, .091, .22)
        note(2.29, 1174.659, .64, .06, 0)
    elif kind == 'orbit':
        for index, frequency in enumerate((220, 293.665, 246.942, 329.628, 440)):
            at = .62 + index * .55
            pan = (-.38, -.19, .10, .34, 0)[index]
            tap(at, 82 if index % 2 == 0 else 148, .16, pan)
            note(at, frequency, .39, .13, pan)
            note(at + .17, frequency * 1.5, .29, .078, -pan)
        note(2.99, 587.33, .36, .082, 0)
    elif kind == 'chat-incoming':
        note(.010, 659.255, .19, .19, -.12)
        note(.106, 783.991, .18, .16, .12)
    elif kind == 'chat-delivered':
        tap(.010, 391.995, .11)
        note(.027, 523.251, .14, .16, 0)
    elif kind == 'shuffle':
        scale = (293.665, 369.994, 440, 369.994, 329.628, 440, 493.883, 587.33)
        for beat, frequency in enumerate(scale):
            at = .12 + beat * .45
            tap(at, 82 if beat % 2 == 0 else 152, .17 if beat % 2 == 0 else .11)
            note(at, frequency, .38, .13, -.22 if beat % 2 == 0 else .22)
            if beat >= 4:
                tap(at + .225, 280, .052)
    elif kind == 'moonwalk':
        scale = (220, 246.942, 293.665, 329.628, 369.994, 329.628, 440)
        for beat, frequency in enumerate(scale):
            at = .18 + beat * .50
            tap(at, 105 if beat % 2 == 0 else 192, .12)
            note(at, frequency, .45, .14, -.32 + beat * .10)
            note(at + .13, frequency * 1.5, .30, .056, .26 - beat * .08)
        note(3.34, 587.33, .61, .14, .15)
    elif kind == 'robot':
        for beat, frequency in enumerate((146.832, 293.665, 220, 277.183, 164.814, 329.628, 246.942, 440)):
            at = .12 + beat * .40
            tap(at, 160 + beat * 11, .13)
            note(at + .02, frequency, .25, .15, -.3 if beat % 2 else .3)
            note(at + .12, frequency * 2, .20, .08, .22 if beat % 2 else -.22)
    elif kind == 'spin':
        tap(.25, 130, .12)
        for at, frequency, pan in ((.63, 293.665, -.35), (.84, 369.994, -.22), (1.04, 440, .05), (1.24, 587.33, .25), (1.66, 739.99, .3)):
            note(at, frequency, .53, .15, pan)
        tap(1.66, 125, .19)
        note(1.79, 587.33, .78, .12, -.1)
    elif kind == 'highfive':
        note(.22, 440, .44, .07, -.20)
        tap(.75, 210, .30)
        tap(.765, 460, .13)
        note(.79, 587.33, .67, .18, .25)
        note(.96, 739.99, .61, .10, -.12)
    elif kind == 'bow':
        for at, frequency, pan in ((.32, 440, -.25), (.58, 369.994, .08), (.86, 293.665, .22), (1.65, 587.33, 0)):
            note(at, frequency, .73, .12, pan)
    elif kind=='cheer':
        # Original two-bar wooden percussion/pluck phrase at a restrained world volume.
        for beat in range(8):
            at=beat*.31;tap(at,88 if beat%2==0 else 147,.14 if beat%2==0 else .08)
            if beat%2:tap(at+.155,280,.035)
        for at,freq,pan in [(0,392,-.25),(.62,493.883,.2),(1.24,440,-.2),(1.86,587.33,.25),(2.32,392,0)]:note(at,freq,.43,.17,pan)
    elif kind=='clap':
        for i in range(5):
            tap(.15+i*.40,180,.24)
            tap(.17+i*.40,410,.10)
    elif kind=='salute':
        note(.04,392,.35,.17,-.15);note(.23,587.33,.67,.16,.15)
        tap(.02,116,.10)
    elif kind=='point':
        note(.03,440,.23,.14,-.25);note(.18,659.255,.40,.14,.25)
    elif kind=='dance':
        # A new heel-toe rhythm, synthesized from scratch rather than sampled music.
        for i in range(8):
            tap(.04+i*.32,73 if i%2==0 else 192,.18 if i%2==0 else .10)
            if i%2==0:note(.13+i*.32,293.665 if i%4==0 else 349.228,.27,.12,(-1)**i*.2)
        note(2.40,440,.30,.10,.2)
    elif kind=='wave':
        note(.03,523.25,.32,.20,-.3);note(.19,659.255,.42,.15,.3)
    elif kind=='heart':
        for i,f in enumerate((392,493.883,587.33)):note(.05+i*.12,f,.70,.14,(i-1)*.2)
    elif kind=='laugh':
        for i,f in enumerate((587.33,698.46,659.255,783.99)):note(.03+i*.12,f,.24,.12,(-1)**i*.2)
    elif kind=='think':
        tap(.03,220,.09);note(.16,440,.46,.10,-.1)
    else:
        for i,f in enumerate((392,523.25,659.255,783.99)):note(.04+i*.12,f,.55,.14,(i-1.5)*.16)
    result-=result.mean(axis=0);peak=np.max(np.abs(result));result*=min(1,.68/peak)
    fade=np.minimum(1,np.arange(len(t))/220)*np.minimum(1,np.arange(len(t))[::-1]/440)
    result*=fade[:,None];pcm=np.round(result*32767).astype('<i2')
    assert np.max(np.abs(pcm.astype(np.int32)))<32767 and np.isfinite(result).all()
    write_cue(kind, seconds, 2, RATE, pcm.tobytes())


def write_cue(kind, seconds, channels, rate, pcm):
    resource_name = kind if kind in CHAT_CUES else 'emote-' + kind
    path = ROOT / (resource_name + '.wav')
    metadata_path = path.with_suffix('.wav.meta')
    with path.open('xb') as stream, wave.open(stream, 'wb') as out:
        out.setparams((channels, 2, rate, 0, 'NONE', 'not compressed'))
        out.writeframes(pcm)

    if not metadata_path.exists():
        template = (ROOT / 'emote-wave.wav.meta').read_text(encoding='utf-8')
        metadata = ['guid: ' + uuid.uuid4().hex if line.startswith('guid: ') else line.rstrip()
                    for line in template.splitlines()]
        metadata_path.write_text('\n'.join(metadata) + '\n', encoding='utf-8')
    print(kind, seconds, 'seconds', path.stat().st_size, 'bytes')


if __name__=='__main__':
    names=('wave','cheer','heart','laugh','think','gg','clap','salute','point','dance',*NEW_GESTURES,*MONO_GESTURES,*CHAT_CUES)
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--only',nargs='+',choices=names,help='Generate only new cues; existing files are never overwritten.')
    args=parser.parse_args()
    for name in args.only or names:render(name)
