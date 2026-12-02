"""Generate original deterministic stereo gesture cues; no downloaded melodies or samples."""
from pathlib import Path
import argparse
import uuid
import wave
import numpy as np

RATE=44100
ROOT=Path(__file__).resolve().parents[1]/'Assets/Lumen/Resources/Audio'


def render(kind):
    seconds=2.8 if kind in ('cheer','dance','clap') else 1.15 if kind in ('heart','gg','salute') else .75
    t=np.arange(round(seconds*RATE))/RATE
    result=np.zeros((len(t),2),dtype=np.float64)
    rng=np.random.default_rng(17017+sum(map(ord,kind)))
    def note(at,freq,length,gain,pan=0):
        x=t-at; alive=(x>=0)&(x<length); u=np.maximum(0,x)
        envelope=(1-np.exp(-u*160))*np.exp(-u*6/length)*alive
        tone=(np.sin(2*np.pi*freq*u)+.24*np.sin(2*np.pi*freq*2.003*u)+.08*np.sin(2*np.pi*freq*3.99*u))*envelope*gain
        result[:,0][:]+=tone*np.sqrt((1-pan)/2);result[:,1][:]+=tone*np.sqrt((1+pan)/2)
    def tap(at,low,gain):
        x=t-at;u=np.maximum(0,x);noise=rng.standard_normal(len(t)); filtered=np.convolve(noise,np.ones(9)/9,mode='same')
        env=(1-np.exp(-u*900))*np.exp(-u*48)*(x>=0)
        tone=(filtered*.5+np.sin(2*np.pi*low*u)*np.exp(-u*34))*env*gain
        result[:]+=tone[:,None]
    if kind=='cheer':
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
    path=ROOT/('emote-'+kind+'.wav')
    if path.exists():raise FileExistsError(path)
    with wave.open(str(path),'wb') as out:
        out.setnchannels(2);out.setsampwidth(2);out.setframerate(RATE);out.writeframes(pcm.tobytes())
    template=(ROOT/'emote-wave.wav.meta').read_text(encoding='utf-8')
    metadata='\n'.join(line.rstrip() for line in template.splitlines())+'\n'
    metadata=metadata.replace('guid: 840a86c31bbf42988a84dd3647455c2d','guid: '+uuid.uuid4().hex)
    path.with_suffix('.wav.meta').write_text(metadata,encoding='utf-8')
    print(kind,seconds,'seconds',path.stat().st_size,'bytes')


if __name__=='__main__':
    names=('wave','cheer','heart','laugh','think','gg','clap','salute','point','dance')
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--only',nargs='+',choices=names,help='Generate only new cues; existing files are never overwritten.')
    args=parser.parse_args()
    for name in args.only or names:render(name)
