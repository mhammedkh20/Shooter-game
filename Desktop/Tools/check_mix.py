"""Mixes the sounds written down by Tests.Mix with the rules of the game (voices, music, duck, limiter) and measures the result.
python3 Tools/check_mix.py <Captures/mix.txt> <Assets/_Game/Resources/SFX> <out.wav>"""
import sys, os, wave, numpy as np
LOG,SFX,OUT=sys.argv[1:4]; SR=44100; cache={}
def clip(n):
    if n not in cache:
        with wave.open(os.path.join(SFX,n+'.wav')) as f: x=np.frombuffer(f.readframes(f.getnframes()),'<i2')/32768.; cache[n]=x.reshape(-1,f.getnchannels()).mean(1)
    return cache[n]
ev=[l.split() for l in open(LOG) if l.strip()]; end=max(float(e[2]) for e in ev)+3; N=int(end*SR); mix=np.zeros(N); by={}; voices={}; busy=np.zeros(N//441+1); booms=[]
items=[]
for n,c,t,v,p,m in ev:
    x=clip(c); p=float(p); L=int(len(x)/p); s=int(float(t)*SR); y=np.interp(np.arange(L)*p,np.arange(len(x)),x)*float(v); it=[s,y]; q=[i for i in voices.get(n,[]) if i[0]+len(i[1])>s]
    if len(q)>=int(m): o=q.pop(0); o[1]=o[1][:max(0,s-o[0])]                       # the oldest voice of the same sound is taken over
    voices[n]=q+[it]; items.append((n,it));
    if n=='Explosion': booms.append(float(t))
for n,(s,y) in items: e=min(N,s+len(y)); mix[s:e]+=y[:e-s]; by.setdefault(n,np.zeros(N))[s:e]+=y[:e-s]; busy[s//441:e//441+1]+=1
t=np.arange(N)/SR; duck=np.zeros(N)
for b in booms: duck=np.maximum(duck,np.where(t>=b,np.clip(1-(t-b)/.9,0,1),0))
music=np.zeros(N)
for n,v in(('MusicDrone_0',.32),('MusicPulse_0',.22),('Ambience_0',.30)): music+=np.resize(clip(n),N)*v*(1-.55*duck)
mix+=music; raw=mix.copy(); B=512; g=1.; least=1.
for k in range(0,N,B):                                                          # same limiter as MixLimiter.cs
    d=mix[k:k+B]; pk=np.abs(d).max(); w=min(1,.89/pk) if pk>0 else 1; to=w if w<g else min(w,g+len(d)/(.16*SR)); r=48 if w<g else len(d); d*=np.where(np.arange(len(d))<r,g+(to-g)*np.arange(len(d))/r,to); np.clip(d,-.89,.89,out=d); g=to; least=min(least,g)
db=lambda v:20*np.log10(max(float(v),1e-9)); rms=lambda x:np.sqrt((x*x).mean())
def loud(x): c=np.concatenate(([0],np.cumsum(x*x))); return np.sqrt((c[4410:]-c[:-4410]).max()/4410)
print(f'{len(ev)} sounds, up to {int(busy.max())} at once. Sum before the limiter: peak {db(np.abs(raw).max()):.1f} dB. After: peak {db(np.abs(mix).max()):.1f} dB, average {db(rms(mix)):.1f} dB. Limiter: at most {db(least):.1f} dB, clipped samples {(np.abs(mix)>=.999).sum()}')
print('music + wind average',round(db(rms(music)),1),'dB;  loudest 0.1 s of every sound in the fight:',', '.join(f'{n} {db(loud(x)):.0f}' for n,x in sorted(by.items(),key=lambda i:-loud(i[1]))))
with wave.open(OUT,'wb') as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((mix*32767).astype('<i2').tobytes())
