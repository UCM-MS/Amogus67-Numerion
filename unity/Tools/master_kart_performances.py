"""Master Numerion racing music and item Foley from three original ComfyUI performances.

Inputs are num066-sfx-{grid,foley,ridge}_*.flac. Requires scipy, numpy and ffmpeg.
"""
import argparse
import json
import math
from pathlib import Path
import subprocess
import uuid
import numpy as np
from scipy import ndimage, signal
from scipy.io import wavfile

GAME = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Audio"
RATE = 32000


def decode(source, ffmpeg, rate=RATE):
    raw = subprocess.check_output([ffmpeg, "-v", "error", "-i", str(source), "-ac", "2",
                                   "-ar", str(rate), "-f", "f32le", "pipe:1"])
    return np.frombuffer(raw, dtype="<f4").reshape(-1, 2)


def peak(x):
    return max(1e-8, float(np.abs(x).max()))


def balance(x, rms, ceiling):
    return x * min(rms / np.sqrt(np.mean(x*x) + 1e-12), ceiling / peak(x))


def eq(x, rate, freq, kind, order=3):
    return signal.sosfilt(signal.butter(order, freq, kind, fs=rate, output="sos"), x, axis=0)


def save(name, pcm, rate, template):
    if peak(pcm) > .98 or not np.isfinite(pcm).all():
        raise ValueError(name + " has invalid samples")
    path = GAME/(name + ".wav")
    wavfile.write(path, rate, np.round(pcm * 32767).astype("<i2"))
    meta = path.with_suffix(".wav.meta")
    if not meta.exists():
        lines = (GAME/(template+".wav.meta")).read_text(encoding="utf-8-sig").splitlines()
        guid = uuid.uuid5(uuid.NAMESPACE_URL, "numerion.audio/"+name).hex
        meta.write_text("\n".join("guid: "+guid if row.startswith("guid:") else row for row in lines)+"\n")


def pick_loop(x, expected_bpm, beats):
    # Search the performance for a stable complete phrase and related downbeats.
    mono = signal.resample_poly(x.mean(axis=1), 1, 4)
    _, ts, z = signal.stft(mono, RATE//4, nperseg=512, noverlap=432)
    freq = np.arange(z.shape[0])*(RATE/4/512)
    bands = [35,90,190,360,630,1100,1900,3200,3999]
    b = np.array([abs(z[(freq>=lo)&(freq<hi)]).sum(axis=0) for lo,hi in zip(bands,bands[1:])])
    b = np.log1p(b / np.maximum(.0003, np.median(b,axis=1,keepdims=True)))
    flux = np.maximum(0, np.diff(b, axis=1, prepend=b[:,:1])).mean(axis=0)
    central = flux[(ts>1.5)&(ts<ts[-1]-1.5)]
    ac = signal.correlate(central-central.mean(),central-central.mean(),"full")[len(central)-1:]
    nominal = 6000/expected_bpm
    coarse = max(range(round(nominal*.82),round(nominal*1.20)+1),
                 key=lambda i:ac[i]+.65*ac[2*i]+.30*ac[4*i])
    # Derive the pulse from several repeats, reducing drift from rounding to 10 ms frames.
    grid = np.arange(len(ac))
    def pulse_energy(t):
        return sum(np.interp(k*t,grid,ac)/(1+.28*k) for k in (1,2,3,4,6,8))
    pulse=max(np.arange(coarse-1.9,coarse+1.91,.05),key=pulse_energy)
    span=beats*pulse
    best=None
    for first in range(80, len(ts)-round(span)-70, 2):
        last=first+round(span)
        seam=np.abs(b[:,first-8:first+8]-b[:,last-8:last+8]).mean()
        beat_frames=np.rint(first+np.arange(beats)*pulse).astype(int)
        strength=flux[beat_frames].mean()+.65*flux[beat_frames[::4]].mean()
        score=seam-.44*strength
        if best is None or score<best[0]:best=(score,first,last)
    if best is None: raise ValueError("Performance is too short for the requested loop")
    _,first,last=best
    a,b=round(ts[first]*RATE),round(ts[last]*RATE)
    loop=x[a:b].copy()
    n=round(.09*RATE)
    ramp=(.5-.5*np.cos(np.linspace(0,np.pi,n)))[:,None]
    loop[-n:]=loop[-n:]*(1-ramp)+x[a-n:a]*ramp
    return balance(loop,.118,.72),{"takeStart":a/RATE,"takeEnd":b/RATE,"bpm":60*beats*RATE/len(loop)}


def make_drive(x):
    # Give the bed most of the melody. Move percussion/timing information into its own live fader.
    mono=x.mean(axis=1)
    attack=eq(mono,RATE,[500,7700],"bandpass")
    energy=ndimage.uniform_filter1d(abs(attack),round(.004*RATE))
    body=ndimage.uniform_filter1d(abs(attack),round(.090*RATE))
    transients=attack*np.clip((energy/(body+1e-4)-.83)*1.40,0,1)
    drive=balance(transients,.061,.55)
    return x-.42*drive[:,None],drive


def get_grains(foley,rate):
    x=eq(foley.mean(axis=1),rate,48,"highpass")
    _,t,s=signal.stft(x,rate,nperseg=1024,noverlap=768)
    bins=abs(s)
    flux=np.maximum(0,np.diff(np.log1p(2800*bins),axis=1,prepend=np.zeros_like(bins[:,:1]))).mean(axis=0)
    hits,_=signal.find_peaks(flux,distance=round(.17*rate/256),prominence=np.ptp(flux)*.035)
    hits=[i for i in hits if .04<t[i]<t[-1]-.45]
    if len(hits)<6:raise ValueError("Too few distinct Foley transients")
    # Sort dry gestures from dark and woody to bright and metallic.
    freq=np.fft.rfftfreq(1024,1/rate)
    hit_info=[]
    for i in hits:
        spec=bins[:,i:i+7].mean(axis=1)**1.5
        centroid=sum(spec*freq)/max(sum(spec),1e-9)
        hit_info.append((centroid,max(0,round((t[i]-.012)*rate))))
    hit_info.sort()
    return [x[at:at+round(.42*rate)].copy() for _,at in hit_info]


def grain(grains, shade, speed, length, rate, decay):
    src=grains[round((len(grains)-1)*shade)]
    n=round(rate*length)
    y=np.interp(np.arange(n)*speed,np.arange(len(src)),src,right=0)
    y=y-np.mean(y)
    t=np.arange(n)/rate
    y*=np.exp(-t*decay)
    fade=min(round(.015*rate),n//3)
    y[-fade:]*=np.linspace(1,0,fade)**2
    y[:max(2,rate//1500)]*=np.linspace(0,1,max(2,rate//1500))
    return y/peak(y)


def sprinkle(target,sample,at,gain):
    # Wrap music tails through the start of the source, keeping every layer the exact same length.
    at%=len(target)
    n=min(len(sample),len(target)-at)
    target[at:at+n]+=gain*sample[:n]
    if n<len(sample):target[:len(sample)-n]+=gain*sample[n:]


def sprint(x,rate,grains,index,beats,lead=0):
    body=x[lead:].mean(axis=1) if x.ndim==2 else x[lead:]
    beat=len(body)/beats
    voices=signal.resample_poly(np.asarray(grains),rate,44100,axis=1)
    crowd=np.zeros(len(body))
    kick=grain(voices,.04+.06*index,.76+.06*index,.24,rate,9)
    rim=grain(voices,.43+.032*index,1+.07*index,.16,rate,12)
    hi=grain(voices,.80+.036*index,1.32+.05*index,.095,rate,14)
    for i in range(beats):
        sprinkle(crowd,kick,round((i+.006)*beat),.22 if i%4==0 else .14)
        if i%2: sprinkle(crowd,rim,round((i+.018)*beat),.24)
        sprinkle(crowd,hi,round((i+.5)*beat),.16)
        if i%4==3 or index==2 and i%2: sprinkle(crowd,hi,round((i+.75)*beat),.11)
        if i%8==7: sprinkle(crowd,rim,round((i+.75)*beat),.15)
    # Echo the original phrase on the offbeat through the source itself, preserving the track's harmony.
    lifted=eq(body,rate,[720,min(7400,rate*.42)],"bandpass")
    u=np.arange(len(body))/beat
    off=np.maximum(0,-np.cos(np.pi*2*u))*.5+.5
    top=balance(lifted,.045,.31)*off
    return np.pad(balance(crowd+top,.109,.66),(lead,0))


# Each signature is a short orchestration of gestures from the independent Foley performance.
# Entry: duration, peak, gestures (time, darkness-to-brightness, pitch ratio, length, gain).
ITEMS={
 "box":(.40,.54,[(0,.31,1.3,.11,.65),(.055,.77,1.22,.16,.64),(.137,.90,1.72,.23,.78)]),
 "turbo":(.59,.60,[(0,.15,.78,.20,.72),(.048,.45,.82,.28,.58),(.13,.97,.70,.40,.88)]),
 "shield":(.49,.55,[(0,.59,1.06,.14,.65),(.070,.87,1.30,.25,.52),(.14,.91,1.54,.30,.73)]),
 "double-shield":(.54,.57,[(0,.66,1.08,.20,.68),(.11,.71,1.4,.20,.76),(.23,.94,1.64,.29,.66)]),
 "deflect":(.42,.59,[(0,.87,1.35,.14,.86),(.035,.38,.85,.15,.68),(.087,.92,1.8,.24,.37)]),
 "trap":(.38,.52,[(0,.28,.69,.17,.92),(.085,.52,.75,.12,.72),(.172,.16,.71,.14,.46)]),
 "snare":(.48,.60,[(0,.13,.6,.23,.82),(.057,.40,.76,.19,.65),(.16,.56,.65,.26,.55)]),
 "pulse":(.43,.58,[(0,.61,1.37,.17,.9),(.043,.42,.96,.20,.72),(.122,.53,.76,.24,.45)]),
 "pulse-hit":(.43,.60,[(0,.09,.70,.22,.89),(.052,.37,.87,.19,.80),(.120,.65,1.10,.22,.47)]),
 "magnet":(.49,.54,[(0,.28,.81,.15,.55),(.072,.42,1.06,.17,.58),(.145,.75,1.38,.21,.72),(.239,.91,1.82,.18,.59)]),
 "stolen":(.40,.51,[(0,.91,1.42,.19,.73),(.085,.68,1.05,.16,.60),(.18,.42,.67,.18,.68)]),
 "spring":(.54,.55,[(0,.15,.72,.17,.68),(.046,.69,1.54,.26,.80),(.205,.67,.98,.22,.49),(.351,.75,1.25,.16,.34)]),
 "grip":(.41,.50,[(0,.19,.9,.19,.87),(.073,.48,.69,.21,.60),(.164,.55,.73,.20,.50)]),
 "land":(.34,.58,[(0,.03,.61,.21,.80),(.033,.24,.79,.19,.67),(.103,.70,.86,.20,.35)]),
 "ramp":(.43,.52,[(0,.25,.95,.13,.72),(.056,.58,1.35,.23,.61),(.152,.89,1.45,.21,.57)]),
 "ramp-boost":(.62,.59,[(0,.21,.75,.16,.75),(.052,.52,1.09,.21,.68),(.12,.78,1.48,.27,.66),(.22,.92,.89,.37,.53)]),
 "obstacle":(.39,.59,[(0,.11,.78,.15,.83),(.039,.57,.8,.20,.70),(.14,.71,1.10,.20,.42)])
}


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("takes",type=Path)
    parser.add_argument("--ffmpeg",default="ffmpeg")
    args=parser.parse_args()
    get=lambda label:next(args.takes.glob("num066-sfx-"+label+"_*.flac"))
    foley=decode(get("foley"),args.ffmpeg,44100)
    grains=get_grains(foley,44100)
    report={}
    for name,(duration,level,pattern) in ITEMS.items():
        item=np.zeros(round(duration*44100))
        for at,shade,speed,length,gain in pattern:
            piece=grain(grains,shade,speed,length,44100,6)
            n=round(at*44100);item[n:n+len(piece)]+=gain*piece
        item=eq(item,44100,58,"highpass")
        window=round(.014*44100)
        item[-window:]*=np.linspace(1,0,window)**2
        item[:36]*=np.linspace(0,1,36)
        save("circuit-item-"+name,item*(level/peak(item)),44100,"circuit-drift-ready")
    for index,(name,tempo,beats) in enumerate([("grid",150,64),("horizon",0,32),("ridge",138,48),("canyon",0,32)]):
        lead=1024 if name=="canyon" else 0
        if tempo:
            src=decode(get(name),args.ffmpeg)
            loop,info=pick_loop(src,tempo,beats)
            base,drive=make_drive(loop)
            save("numerion-race-"+name,base,RATE,"numerion-race-horizon")
            save("numerion-race-"+name+"-drive",drive,RATE,"numerion-race-horizon-drive")
            rate=RATE
        else:
            rate,pcm=wavfile.read(GAME/("numerion-race-"+name+".wav"))
            loop=pcm.astype(np.float32)/32768
            info={"existingPerformance":True}
        last=sprint(loop,rate,grains,index,beats,lead)
        save("numerion-race-"+name+"-sprint",last,rate,"numerion-race-horizon-drive")
        report[name]={**info,"rate":rate,"frames":len(loop),"sprintPeak":float(peak(last)),
                      "sprintRms":float(np.sqrt(np.mean(last**2)))}
    print(json.dumps({"tracks":report,"foleyTransients":len(grains),"effects":len(ITEMS)},indent=2))


if __name__=="__main__":
    main()
