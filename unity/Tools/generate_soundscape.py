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

def environment():
    seconds = 18
    t = np.arange(seconds * RATE) / RATE
    breeze = .50 + .22 * np.sin(2 * np.pi * t / 18) + .12 * np.sin(2 * np.pi * t / 6 + .7)
    air = shaped_noise(seconds, 73015, 265) * breeze * .077
    air += shaped_noise(seconds, 73016, 980, 145) * (.022 + breeze * .018)
    canopy = []
    for side, seed in enumerate((73017, 73018)):
        leaves = shaped_noise(seconds, seed, 4000, 1300)
        rustles = .16 + .7 * np.maximum(0, np.sin(2 * np.pi * t / 9 + side * 1.6)) ** 4
        rustles *= .65 + .35 * np.sin(2 * np.pi * t * 4 + side) ** 2
        canopy.append(air + leaves * rustles * .042)
    write('meadow-wind', np.column_stack(canopy))

    water = shaped_noise(seconds, 81215, 4900, 720) * .056
    water += shaped_noise(seconds, 81216, 840, 120) * .042
    water *= .86 + .10 * np.sin(2 * np.pi * t / 9) + .04 * np.sin(2 * np.pi * t / 3)
    rng = np.random.default_rng(81217)
    for at in np.cumsum(rng.uniform(.06, .53, 85)):
        if at > seconds - .2:
            break
        length = rng.uniform(.055, .16)
        local = t - at
        mask = (local >= 0) & (local < length)
        u = local[mask]
        frequency = rng.uniform(530, 1620)
        phase = 2 * np.pi * frequency * (u - 1.7 * u * u)
        water[mask] += rng.uniform(.023, .08) * np.sin(phase) * np.sin(np.pi * u / length) * np.exp(-u * 24)
    write('fountain-stream', water)

    birds = shaped_noise(seconds, 81221, 2800, 1800) * .008
    phrases = [
        (1.20, .25, 1970, 560, .14), (1.55, .20, 2620, -180, .11),
        (2.10, .32, 2310, 260, .08), (5.20, .17, 3140, -410, .10),
        (5.45, .14, 2860, 270, .09), (7.80, .36, 1850, 710, .13),
        (8.31, .24, 2360, -330, .09), (12.60, .22, 2460, 370, .10),
        (12.90, .18, 2860, 450, .11), (13.18, .28, 2320, -320, .12),
        (15.96, .31, 2000, 470, .11), (16.36, .22, 2460, -210, .08),
    ]
    for at, length, frequency, glide, level in phrases:
        local = t - at
        mask = (local >= 0) & (local < length)
        u = local[mask]
        arch = np.sin(np.pi * u / length) ** 2
        trill = .67 + .33 * np.sin(2 * np.pi * 24 * u + at) ** 2
        phase = 2 * np.pi * (frequency * u + glide * u * u / length) + .8 * np.sin(2 * np.pi * 31 * u)
        birds[mask] += level * arch * trill * (np.sin(phase) + .19 * np.sin(2 * phase))
    write('garden-birds', birds)

    seconds = 14
    t = np.arange(seconds * RATE) / RATE
    fall = shaped_noise(seconds, 81231, 390, 45) * .081
    fall += shaped_noise(seconds, 81232, 1750, 210) * .054
    mist = shaped_noise(seconds, 81233, 5900, 1450)
    fall += mist * (.023 + .021 * np.sin(2 * np.pi * t / 3.5) ** 4)
    fall *= .92 + .085 * np.sin(2 * np.pi * t / 7 + .4) + .05 * np.sin(2 * np.pi * t / 2)
    write('island-cascade', fall)


def battle():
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

if __name__ == '__main__':
    environment()
    battle()
