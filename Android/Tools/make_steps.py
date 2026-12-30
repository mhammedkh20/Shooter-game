"""Second pass over sounds already in the game: the hit starts 2 ms into the file (steps, reload), and the falling magazine is built from real recordings.
python3 Tools/make_steps.py <source folder: untouched SFX> <Assets/_Game/Resources/SFX>"""
import sys, os, wave, numpy as np
SRC,OUT=sys.argv[1:3]; SR=44100
def load(n):
    with wave.open(os.path.join(SRC,n+'.wav')) as f: assert f.getframerate()==SR and f.getnchannels()==1; return np.frombuffer(f.readframes(f.getnframes()),'<i2')/32768.
db=lambda v:20*np.log10(max(float(v),1e-9)); ms=lambda t:int(t*SR/1000)
def loud(x,n=4410): x=np.pad(x,(0,max(0,n-len(x)))); c=np.concatenate(([0],np.cumsum(x*x))); return np.sqrt((c[n:]-c[:-n]).max()/n)
def fade(x,i,o): x=x.copy(); a,b=ms(i),ms(o); x[:a]*=.5-.5*np.cos(np.linspace(0,np.pi,a)); x[-b:]*=.5+.5*np.cos(np.linspace(0,np.pi,b)); return x
def rate(x,r): n=int(len(x)/r); return np.interp(np.arange(n)*r,np.arange(len(x)),x)
def save(n,x,top=None):
    if top is not None: x=x*(10**(top/20)/np.abs(x).max())
    assert np.abs(x).max()<1; a=np.abs(x); on=np.argmax(a>a.max()*.3)/SR*1000
    with wave.open(os.path.join(OUT,n+'.wav'),'wb') as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x*32767).astype('<i2').tobytes())
    print(f'{n:10s} {len(x)/SR*1000:4.0f} ms  hit after {on:4.1f} ms  peak {db(a.max()):5.1f} dB  loudest 0.1 s {db(loud(x)):5.1f} dB')
def step(k):
    x=load(f'Step_{k}'); a=np.abs(x); at=np.argmax(a>a.max()*.3); x=x[max(0,at-ms(2)):]; e=np.sqrt(np.convolve(x*x,np.ones(ms(6))/ms(6),'same'))
    # one foot = one hit: a second hit in the same file is cut off
    late=ms(45)+e[ms(45):].argmax() if len(x)>ms(60) else 0; end=late-ms(14) if late and e[late]>.55*e[:ms(30)].max() else len(x); return fade(x[:end],1.2,min(40,end/SR*1000*.5))
steps=[step(k) for k in range(8)]; steps[3]=rate(steps[0],.92); want=10**(-20/20)
for k,x in enumerate(steps): g=min(want/loud(x),10**(-1.5/20)/np.abs(x).max()); save(f'Step_{k}',x*g)
for n,t in(('MagOut_0',165),('MagIn_0',136),('MagIn_1',62),('Reload_0',92)): x=load(n); save(n,fade(x[ms(t):],2,30))
g,m,i,p=load('GrenadeBounce_0'),load('MagIn_0'),load('MagIn_1'),load('MetalPing_0')
def mix(*l): n=max(len(x)+ms(d) for x,d,_ in l); o=np.zeros(n); [o.__setitem__(slice(ms(d),ms(d)+len(x)),o[ms(d):ms(d)+len(x)]+x/np.abs(x).max()*v) for x,d,v in l]; return o
G,M,I,P=fade(g[ms(37):],1.2,60),fade(m[ms(164):],1.2,50),fade(i[ms(70):],1.2,60),fade(p[ms(24):],1.2,60)
for k,x in enumerate((mix((rate(G,1.10),0,.8),(M,0,.7)),mix((rate(G,.96),0,.7),(rate(I,1.12),0,.8),(P,2,.10)),mix((rate(M,.90),0,.9),(rate(G,1.22),6,.5)))): save(f'MagDrop_{k}',x,-3.5)
