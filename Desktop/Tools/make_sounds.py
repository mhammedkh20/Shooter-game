"""Cleans the Pixabay files (June-December 2026 download) into the game's sound folder.
python3 Tools/make_sounds.py <folder with the mp3 files> <Assets/_Game/Resources/SFX>
Every sound: cut to the useful part, mono, rumble removed, short fades (no clicks), all equally loud (loudest 0.1 s = -17.5 dB), peak below -1.5 dB."""
import subprocess, sys, os, wave, numpy as np
from concurrent.futures import ThreadPoolExecutor
RAW, OUT = sys.argv[1:3]; SR = 44100
#  name            file      from  to    fade-in fade-out
CUTS = [('BodyFall_0','259680',.045,.40,.005,.06),('BodyFall_1','352725',.095,.56,.005,.08),('BodyFall_2','142378',.045,.36,.005,.06),
 ('RobotStep_0','445103',.32,.86,.02,.14),('RobotStep_1','445104',.45,.98,.02,.14),('RobotStep_2','500843',.15,.70,.015,.12),('RobotStep_3','423600',1.05,1.60,.02,.18),
 ('Servo_0','37130',.04,.74,.05,.16),('GateAlarm_0','279206',.0,1.36,.008,.12),('Click_0','43196',.205,.40,.005,.03),('Hit_0','147358',.09,.34,.005,.06),('Kill_0','140881',.0,.17,.003,.04),
 ('Pickup_0','37089',.04,.47,.005,.06),('Cloth_0','101711',.36,1.02,.01,.10),('EnemyShot_1','81062',.035,.80,.004,.30),('EnemyShot_2','652999',.19,.92,.004,.30),('EnemyShot_3','101733',.03,.50,.004,.18)]
def load(f): return np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',os.path.join(RAW,f+'.mp3'),'-ac','1','-ar',str(SR),'-af','highpass=f=45','-f','f32le','-'],capture_output=True,check=True).stdout,np.float32).astype(np.float64)
db = lambda v: 20*np.log10(max(v,1e-9))
def loud(x, n=4410): c=np.concatenate(([0],np.cumsum(x*x))); return np.sqrt(max((c[n:]-c[:-n]).max()/n,0)) if len(x)>n else np.sqrt((x*x).sum()/n)
def limit(x, top):                                                    # soft limiter with a 3 ms look ahead
    p=np.abs(x); w=int(.003*SR); pad=np.pad(p,(w,w)); m=np.lib.stride_tricks.sliding_window_view(pad,2*w+1).max(1); g=np.minimum(1,top/np.maximum(m,1e-9)); k=np.hanning(w|1); k/=k.sum(); return x*np.minimum(np.convolve(np.pad(g,w//2,mode='edge'),k,'valid')[:len(x)],g*1.02)
def save(n,x):
    top=10**(-1.5/20); x=np.clip(x,-top,top)
    with wave.open(os.path.join(OUT,n+'.wav'),'wb') as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x*32767).astype('<i2').tobytes())
    return f"{n:14s} {len(x)/SR:5.2f} s  peak {db(np.abs(x).max()):5.1f} dB  loudest 0.1 s {db(loud(x)):5.1f} dB  first/last sample {abs(x[0]):.4f} {abs(x[-1]):.4f}"
def one(c):
    n,f,a,b,i,o=c; x=load(f)[int(a*SR):int(b*SR)].copy(); x-=x.mean(); i,o=int(i*SR),int(o*SR); x[:i]*=.5-.5*np.cos(np.linspace(0,np.pi,i)); x[-o:]*=.5+.5*np.cos(np.linspace(0,np.pi,o))
    for _ in range(3): x*=10**(-17.5/20)/loud(x); x=limit(x,10**(-1.6/20))
    return save(n,x)
def night():                                                          # night wind: a calm part, evened out, end melted into the start
    x=load('58798'); L,F=44*SR,4*SR; e=np.array([np.sqrt((x[i:i+SR]**2).mean()) for i in range(0,len(x)-SR,SR)]); s=min(range(4,len(e)-49),key=lambda k:e[k:k+48].max()); x=x[s*SR:s*SR+L+F].copy()
    p=np.sqrt(np.convolve(x*x,np.ones(SR//2)/(SR//2),'same')); g=(10**(-27/20)/np.maximum(p,10**(-62/20)))**.72; k=np.hanning(SR); g=np.convolve(np.pad(g,SR//2,mode='edge'),k/k.sum(),'same')[SR//2:SR//2+len(x)]; x=x*g; t=np.linspace(0,np.pi/2,F); y=x[:L].copy(); y[:F]=x[:F]*np.sin(t)+x[L:L+F]*np.cos(t); y*=10**(-27/20)/np.sqrt((y*y).mean()); y=limit(y,10**(-12/20)); return f'wind taken from second {s}  jump at the loop {abs(y[0]-y[-1]):.4f}\n'+save('Ambience_0',y)
with ThreadPoolExecutor(6) as p: print('\n'.join(list(p.map(one,CUTS))+[p.submit(night).result()]))
