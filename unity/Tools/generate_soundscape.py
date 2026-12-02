"""Generate original deterministic, seamless PCM soundscape assets. Requires NumPy only for regeneration."""
from pathlib import Path
import wave
import numpy as np

RATE=44100
ROOT=Path(__file__).resolve().parents[1]/'Assets/Lumen/Resources/Audio'

def shaped_noise(seconds,seed,cutoff,lowcut=35):
    n=int(seconds*RATE);rng=np.random.default_rng(seed)
    spectrum=np.fft.rfft(rng.standard_normal(n));f=np.fft.rfftfreq(n,1/RATE)
    shape=1/np.sqrt(1+(f/cutoff)**4);shape*=1-np.exp(-(f/lowcut)**2);shape[0]=0
    result=np.fft.irfft(spectrum*shape,n=n);return result/(np.std(result)+1e-12)

def write(name,data):
    data=np.asarray(data,dtype=np.float64);data-=data.mean(axis=0)
    peak=np.max(np.abs(data));assert peak>0
    data*=min(1,.72/peak)
    # Circular crossfade: the first/last256samples join at exactly the same quiet level.
    edge=256;fade=np.linspace(0,1,edge)
    data[:edge]*=fade[:,None] if data.ndim==2 else fade
    data[-edge:]*=fade[::-1,None] if data.ndim==2 else fade[::-1]
    pcm=np.round(data*32767).astype('<i2');ROOT.mkdir(parents=True,exist_ok=True)
    with wave.open(str(ROOT/(name+'.wav')),'wb') as out:
        out.setnchannels(1 if data.ndim==1 else data.shape[1]);out.setsampwidth(2);out.setframerate(RATE);out.writeframes(pcm.tobytes())
    print(name,len(data)/RATE,'seconds',pcm.nbytes,'PCMbytes','peak',float(np.max(np.abs(data))))

def main():
    seconds=18;n=seconds*RATE;t=np.arange(n)/RATE
    gust=.38+.16*np.sin(2*np.pi*t/18)+.08*np.sin(2*np.pi*t/6+.7)
    left=shaped_noise(seconds,73015,500)*gust*.12+shaped_noise(seconds,73016,3300,500)*(.6+.4*np.sin(2*np.pi*t/9)**2)*.018
    right=shaped_noise(seconds,73017,470)*gust*.1+left*.3
    write('meadow-wind',np.column_stack([left,right]))
    water=shaped_noise(seconds,81215,4200,180)*.105+shaped_noise(seconds,81216,730,45)*.055
    water*=.82+.08*np.sin(2*np.pi*t/9)+.06*np.sin(2*np.pi*t/3)
    for at in [1.1,3.3,4.9,7.7,9.2,12.4,14.8,16.3]:
        local=t-at;mask=(local>=0)&(local<.21);u=local[mask]
        water[mask]+=.024*np.sin(2*np.pi*(1800*u-2300*u*u))*np.exp(-u*23)*np.sin(np.pi*u/.21)
    write('fountain-stream',water)
    birds=np.zeros(n)
    for at,length,freq,level in [(1.4,.22,2500,.12),(1.78,.17,3100,.08),(6.8,.34,2100,.1),(7.3,.19,2800,.07),(13.4,.26,2650,.1),(13.86,.19,3150,.08)]:
        local=t-at;mask=(local>=0)&(local<length);u=local[mask];envelope=np.sin(np.pi*u/length)**2
        phase=2*np.pi*(freq*u+450*u*u/length)+1.1*np.sin(2*np.pi*42*u)
        birds[mask]+=level*envelope*(np.sin(phase)+.17*np.sin(2*phase))
    write('garden-birds',birds)
    u=np.arange(int(.30*RATE))/RATE
    whoosh=shaped_noise(.30,91815,3800,250)*np.sin(np.pi*u/.30)**1.6*.15
    write('battle-whoosh',whoosh)
    u=np.arange(int(.21*RATE))/RATE
    hit=(shaped_noise(.21,91816,2500,80)*.18+np.sin(2*np.pi*(100*u-90*u*u))*.22)*np.exp(-u*23)*(1-np.exp(-u*800))
    write('battle-impact',hit)
    u=np.arange(int(.38*RATE))/RATE
    bell=(np.sin(2*np.pi*740*u)+.38*np.sin(2*np.pi*1110*u)+.2*np.sin(2*np.pi*1690*u))*np.exp(-u*13)*np.sin(np.pi*u/.38)*.15
    write('battle-guard',bell)
    u=np.arange(int(.72*RATE))/RATE
    heal=np.zeros(len(u))
    for at,f in [(0,523.25),(.14,659.25),(.28,783.99)]:
        local=u-at;mask=local>=0;x=local[mask]
        heal[mask]+=.08*(np.sin(2*np.pi*f*x)+.2*np.sin(2*np.pi*2*f*x))*np.exp(-x*7)*(1-np.exp(-x*100))
    write('battle-heal',heal)

if __name__=='__main__':main()
