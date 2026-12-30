"""Generates every procedural texture of BONECLAN: Night Ops. Run: python3 Tools/make_textures.py [section ...]   (no section = everything)
Ground tile = 8 x 8 m at 2048 px. Macro mask = 64 x 64 m, never repeats inside the arena."""
import os, sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
OUT=os.path.join(os.path.dirname(__file__),'..','Assets','_Game','Art','Generated'); os.makedirs(OUT,exist_ok=True)
MOD=os.path.join(os.path.dirname(__file__),'..','Assets','_Game','Art','Models','Textures')
rng=np.random.default_rng(17)
def noise(n,beta,lo=1,hi=1e9,seed=None):
    r=np.random.default_rng(seed) if seed is not None else rng
    f=np.fft.fftfreq(n)*n; fx,fy=np.meshgrid(f,f); k=np.hypot(fx,fy); k[0,0]=1
    a=k**(-beta/2); a[(k<lo)|(k>hi)]=0; a[0,0]=0
    s=np.fft.ifft2(np.fft.fft2(r.standard_normal((n,n)))*a).real
    s-=s.mean(); return s/s.std()
def norm01(a,p=1): l,h=np.percentile(a,p),np.percentile(a,100-p); return np.clip((a-l)/(h-l),0,1)
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def blur(a,s): return nd.gaussian_filter(a,s,mode='wrap')
def save(a,name):
    a=(np.clip(a,0,1)*255+0.5).astype(np.uint8); Image.fromarray(a).save(os.path.join(OUT,name)); print(name,a.shape)
def normal_from(h,strength):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*strength; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*strength
    nx,ny,nz=-dx,dy,np.ones_like(h); l=np.sqrt(nx*nx+ny*ny+nz*nz)
    return np.stack([nx/l*.5+.5,ny/l*.5+.5,nz/l*.5+.5],-1)
def wrap_lines(n,paths,width,seed=0):
    """draw polylines on a wrapped canvas, 2x supersampled"""
    q=2; im=Image.new('L',(n*q,n*q),0); d=ImageDraw.Draw(im)
    for pts,w in paths:
        for ox in (-n,0,n):
            for oy in (-n,0,n):
                d.line([((x+ox)*q,(y+oy)*q) for x,y in pts],fill=255,width=max(1,int(round(w*q*width))),joint='curve')
    return np.asarray(im.resize((n,n),Image.LANCZOS),float)/255
def crack_paths(n,count,length,seed,branch=.35):
    r=np.random.default_rng(seed); out=[]
    def walk(x,y,a,L,w):
        pts=[(x,y)]; 
        while L>0:
            a+=r.normal(0,.32); st=r.uniform(8,20); x+=np.cos(a)*st; y+=np.sin(a)*st; pts.append((x,y)); L-=st
            if r.random()<branch*.12 and w>.5: walk(x,y,a+r.choice([-1,1])*r.uniform(.5,1.1),L*.55,w*.7)
        out.append((pts,w))
    for _ in range(count): walk(r.uniform(0,n),r.uniform(0,n),r.uniform(0,6.28),r.uniform(.4,1)*length,r.uniform(.6,1.3))
    return out

WANT=set(sys.argv[1:])
def want(n): return not WANT or n in WANT

# ---------------------------------------------------------------- ground tile (8 m)
if want('ground'):
    n=2048; ppm=n/8
    big=noise(n,2.2,1,24); mid=noise(n,1.6,8,200); fine=noise(n,.7,90,900); grit=noise(n,0,400,1024)
    yy,xx=np.mgrid[0:n,0:n]/ppm
    warp=noise(n,2.6,3,60)*.006
    def edge(c,period): 
        f=np.mod(c+warp,period); return np.minimum(f,period-f)
    seam=np.minimum(edge(xx,4),edge(yy,4))      # slab joints, every 4 m
    grid=np.minimum(edge(xx,1),edge(yy,1))      # shallow saw cuts, every 1 m
    chip=norm01(noise(n,1.4,30,300))
    seam_m=1-ss(.008,.020+.022*chip**4,seam)
    grid_m=(1-ss(.004,.011,grid))*(.45+.55*norm01(noise(n,2,3,40)))
    slab=np.floor(xx/4).astype(int)*2+np.floor(yy/4).astype(int)
    slab_v=np.array([-.085,.075,.03,-.05])[slab]
    cr=np.clip(wrap_lines(n,crack_paths(n,9,620,5),1.6),0,1)
    cr2=np.clip(wrap_lines(n,crack_paths(n,26,150,8,.1),.8),0,1)
    pits=ss(.80,.93,norm01(noise(n,.9,70,330)))*ss(.35,.8,norm01(noise(n,2,2,16)))
    worn=ss(.52,.85,norm01(noise(n,2.0,3,60)*.75+mid*.5))         # rubbed, lighter areas
    stain=ss(.62,.92,norm01(noise(n,2.4,2,40)))                    # darker soaked areas
    v=.50+.055*big+.05*mid+.035*fine+.028*grit+slab_v+.13*worn-.13*stain
    edge_wear=(ss(.10,.02,seam))*.10*norm01(mid)
    v+=edge_wear
    v=v*(1-.62*seam_m)*(1-.17*grid_m)*(1-.55*np.clip(cr,0,1))*(1-.28*cr2)*(1-.32*pits)
    smooth=.22+.05*worn+.12*stain-.03*fine-.12*seam_m-.10*pits
    height=.5*blur(fine,1)*.05+.05*mid*.5+.05*grit*.35-.95*blur(seam_m,1.2)-.30*blur(grid_m,1)-.75*blur(cr,.8)-.3*cr2-.45*blur(pits,1)
    save(np.stack([norm01(v,.05)*.0+np.clip(v,0,1),np.clip(smooth,0,1),np.clip(1-.85*seam_m-.6*cr-.3*pits,0,1),np.clip(worn,0,1)],-1),'Ground_Data.png')
    save(normal_from(height,2.1),'Ground_Normal.png')

# ---------------------------------------------------------------- detail normal (2 m)
if want('detail'):
    m=1024; h=noise(m,1.0,20,500)*.6+noise(m,0,200,512)*.5
    save(normal_from(h,.22),'Ground_Detail_Normal.png')

# ---------------------------------------------------------------- macro mask (64 m): R damp, G dirt, B brightness, A painted lines + tyre marks packed
if want('macro'):
    M=2048; mp=M/64
    damp=nd.gaussian_filter(ss(.78,.98,norm01(noise(M,3.0,5,34,seed=6),.2)),3)
    yy2,xx2=np.mgrid[0:M,0:M]; damp*=1-np.exp(-(np.hypot(xx2-M/2,yy2-M/2)/mp/4.5)**2)      # keep the middle of the arena dry
    dirt=norm01(noise(M,2.0,4,220,seed=9))
    bright=norm01(noise(M,2.4,2,40,seed=12))
    im=Image.new('L',(M,M),0); d=ImageDraw.Draw(im)
    def P(x,z): return ((x+32)*mp,(32-z)*mp)                      # world metres -> pixels
    def tyre(pts,w=.24,gap=1.55):
        p=np.array(pts,float); t=np.linspace(0,1,120); 
        B=np.array([(1-a)**3*p[0]+3*(1-a)**2*a*p[1]+3*(1-a)*a*a*p[2]+a**3*p[3] for a in t]); T=np.gradient(B,axis=0); T/=np.linalg.norm(T,axis=1)[:,None]; Nn=np.stack([-T[:,1],T[:,0]],1)
        for s in(-.5,.5): d.line([P(*q) for q in B+Nn*gap*s],fill=150,width=int(w*mp))
    tyre([(-3,22),(-2,8),(3,2),(22,1.5)]); tyre([(22,-2.5),(8,-3),(2,3),(1,22)]); tyre([(-22,1),(-10,.5),(-6,-8),(-13,-17)]); tyre([(-22,-1.2),(-8,-1),(4,-6),(15,-14)])
    ty=np.asarray(im,float)/255; ty=nd.gaussian_filter(ty,.8)*ss(.25,.75,norm01(noise(M,1.4,20,500,seed=21)))
    im=Image.new('L',(M,M),0); d=ImageDraw.Draw(im)
    def line(a,b,w=.13): d.line([P(*a),P(*b)],fill=255,width=max(2,int(w*mp)))
    for gx,gz,ax in((0,17.2,'x'),(17.2,0,'z'),(-17.2,0,'z')):      # faded stop lines + hatching inside each gate
        for k in(-1,1):
            if ax=='x': line((gx-3,gz-.5*k),(gx+3,gz-.5*k))
            else: line((gx-.5*k,gz-3),(gx-.5*k,gz+3))
        for i in range(-6,6):
            if ax=='x': line((gx+i*.5,gz-.5),(gx+i*.5+.5,gz+.5),.12)
            else: line((gx-.5,gz+i*.5),(gx+.5,gz+i*.5+.5),.12)
    line((-9,-9),(9,-9),.12); line((-9,9.5),(-3,9.5),.12); line((3,9.5),(9,9.5),.12)
    pa=np.asarray(im,float)/255; pa=nd.gaussian_filter(pa,.5)*ss(.30,.62,norm01(noise(M,1.2,30,900,seed=31)))
    save(np.stack([damp,dirt,bright,np.clip(pa,0,1)*.5+.5*(pa>.02)],-1),'Ground_Macro.png')
    save(np.clip(ty,0,1),'Ground_Tyres.png')

# ---------------------------------------------------------------- creature emission: isolates the cyan veins
if want('creature'):
    b=np.asarray(Image.open(os.path.join(MOD,'Creature_BaseColor.png')).convert('RGB'),float)/255
    c=np.clip((np.minimum(b[...,1],b[...,2])-b[...,0]*1.35-.10)*3.2,0,1)
    Image.fromarray((np.clip(b*c[...,None]*1.25,0,1)*255).astype(np.uint8)).save(os.path.join(MOD,'Creature_Emission.png')); print('creature emission cover',round(float((c>.3).mean()),4))

# ---------------------------------------------------------------- soft sprites
if want('soft'):
    g=256; y,x=np.mgrid[0:g,0:g]; r=np.hypot(x-g/2+.5,y-g/2+.5)/(g/2)
    a=np.clip(1-r,0,1)**2; save(np.stack([np.ones_like(a)]*3+[a],-1),'FX_Soft.png')

# ---------------------------------------------------------------- dressing atlas: grass blades (alpha), 512
if want('weeds'):
    im=Image.new('RGBA',(1024,1024),(70,78,48,0)); d=ImageDraw.Draw(im); r2=np.random.default_rng(4)
    for i in range(74):
        x0=512+r2.normal(0,105); a=r2.normal(0,.42)+(x0-512)/420; L=r2.uniform(360,930); w=r2.uniform(9,19); p=[];q=[]
        col=[(92,104,58),(120,112,66),(74,88,50),(138,122,78)][r2.integers(4)]
        for t in np.linspace(0,1,16):
            an=a*t*1.5; px=x0+np.sin(an)*L*t; py=1018-np.cos(an)*L*t; ww=w*(1-t)**.75+.6
            p.append((px-ww,py)); q.append((px+ww,py))
        k=r2.uniform(.65,1.1); d.polygon(p+q[::-1],fill=tuple(int(min(255,c*k)) for c in col)+(255,))
    im.save(os.path.join(OUT,'Weeds.png')); print('weeds')

# ---------------------------------------------------------------- rubble + raw planks (dressing)
if want('rubble'):
    k=512; a=norm01(noise(k,1.7,2,200,seed=50)); f=norm01(noise(k,.5,60,256,seed=51)); v=.40+.24*a+.16*f
    save(np.stack([v*.97,v*.985,v*1.03],-1),'Rubble_BaseColor.png'); save(normal_from(.6*a+.35*f,1.4),'Rubble_Normal.png')
    gx,gy=np.meshgrid(np.arange(1024)/1024,np.arange(256)/256); w1=np.array(Image.fromarray(norm01(noise(256,1.4,2,120,seed=60)).astype(np.float32)).resize((1024,256),Image.BICUBIC))
    gr=norm01(np.array(Image.fromarray(noise(256,.8,2,128,seed=61).astype(np.float32)[:,:32]).resize((1024,256),Image.BICUBIC))); s=.55+.45*np.sin((gy*22+w1*3.2)*6.283)*.35+.28*(gr-.5)
    save(np.stack([.50*s+.10,.36*s+.075,.235*s+.06],-1),'Plank_BaseColor.png'); save(normal_from(gr*.6+s*.4,1.0),'Plank_Normal.png')

# ---------------------------------------------------------------- flashlight cookie: dim towards the feet, full power far away => even beam
if want('cookie'):
    g=256; y,x=np.mgrid[0:g,0:g]; u=(x+.5)/g*2-1; v=1-(y+.5)/g*2; r=np.hypot(u,v)
    rad=1-ss(.45,.97,r); far=.26+.74*ss(-.75,.62,v)**1.35; c=rad*far
    save(np.stack([c,c,c,c],-1),'FX_FlashCookie.png')
    # near spill: fills exactly what the main beam leaves dark, so the lit floor is one even pool from his feet outwards
    T=np.tan(np.radians(22)); a35,a21=np.radians(35),np.radians(21); n=np.sqrt(u*u+v*v+1)
    dn=(np.sin(a35)-np.cos(a35)*v)/n; fw=(np.cos(a35)+np.sin(a35)*v)/n; sx=u/n          # world direction of every pixel (spot angle 90)
    mz=fw*np.cos(a21)+dn*np.sin(a21); mu=sx/np.maximum(mz,1e-3)/T; mv=(fw*np.sin(a21)-dn*np.cos(a21))/np.maximum(mz,1e-3)/T
    mr=np.where(mz>0.05,np.hypot(mu,mv),9); mc=((1-ss(.45,.97,mr))*(.26+.74*ss(-.75,.62,mv)**1.35))**2.2          # cookies are read as sRGB
    s3=np.maximum(dn,.05)**3; want_e=5.2; have=170*mc*s3
    c=np.clip((want_e-have)/s3/30,0,1)*(1-ss(.30,.99,r)); c=c**(1/2.2)
    save(np.stack([c,c,c,c],-1),'FX_SpillCookie.png')

# ---------------------------------------------------------------- walls, containers, sand, fence (tile = 2 m)
if want('env'):
    k=1024; a=norm01(noise(k,2.0,1,60,seed=70)); m=norm01(noise(k,1.4,12,220,seed=71)); f=norm01(noise(k,.4,120,512,seed=72)); yy,xx=np.mgrid[0:k,0:k]/k
    cr=wrap_lines(k,crack_paths(k,5,360,73),1.3); pit=ss(.84,.95,norm01(noise(k,.8,60,300,seed=74))); streak=norm01(np.repeat(noise(k,1.6,3,160,seed=75)[:1],k,0)+.5*noise(k,1.6,3,50,seed=76))
    joint=np.minimum(np.mod(yy,.5),.5-np.mod(yy,.5)); jm=1-ss(.003,.009,joint)
    v=.44+.16*a+.12*m+.06*f-.16*ss(.62,.95,streak)*ss(0,.9,yy); v*=(1-.5*cr)*(1-.35*pit)*(1-.30*jm)
    save(np.stack([v*.97,v*.985,v*1.02],-1),'Concrete_BaseColor.png'); save(normal_from(.35*m+.10*f-.8*blur(cr,1)-.5*blur(pit,1)-.6*blur(jm,1),1.6),'Concrete_Normal.png')
    rust=ss(.66,.90,norm01(noise(k,1.8,3,90,seed=80)+.35*noise(k,1,40,300,seed=81))); scr=wrap_lines(k,crack_paths(k,40,70,82,0),.6); p=.78+.10*a+.05*f-.14*ss(.55,.95,streak)
    base=np.stack([p,p,p],-1)*(1-.22*scr[...,None])+.16*scr[...,None]; rc=np.stack([.40+.12*m,.22+.07*m,.12+.03*m],-1); base=base*(1-rust[...,None])+rc*rust[...,None]
    save(base,'Metal_BaseColor.png'); save(normal_from(.12*f+.30*rust*m-.25*scr,1.2),'Metal_Normal.png')
    s=norm01(noise(k,.6,60,512,seed=85)); rip=.5+.5*np.sin((yy*14+.6*noise(k,2.4,1,8,seed=86)*.35)*6.283); v=.60+.14*a+.16*s+.07*rip
    save(np.stack([v*1.0,v*.86,v*.64],-1),'Sand_BaseColor.png'); save(normal_from(.25*s+.35*rip*.4,1.3),'Sand_Normal.png')
    q=512; y,x=np.mgrid[0:q,0:q]/q; d1=np.abs(np.mod((x+y)*8,1)-.5); d2=np.abs(np.mod((x-y)*8,1)-.5); w=np.maximum(ss(.38,.46,d1),ss(.38,.46,d2)); g=np.full_like(w,.42)
    save(np.stack([g,g*1.02,g*1.08,w],-1),'Fence.png')

# ---------------------------------------------------------------- effect sprites (white or tinted, alpha = shape)
if want('fx'):
    g=256; y,x=np.mgrid[0:g,0:g]; u=(x+.5)/g*2-1; v=(y+.5)/g*2-1; r=np.hypot(u,v); an=np.arctan2(v,u)
    def spr(a,name,c=(1,1,1)): save(np.stack([np.full_like(a,k) if np.isscalar(k) else k for k in c]+[a],-1),name)
    star=np.zeros_like(r)
    for k,(L,w) in enumerate([(1,.055),(.62,.06),(.8,.05),(.55,.06),(.92,.05)]):
        t=k*6.283/5+.35; al=u*np.cos(t)+v*np.sin(t); ac=-u*np.sin(t)+v*np.cos(t); star=np.maximum(star,ss(1,0,al/L)*(al>0)*ss(1,.1,np.abs(ac)/(w*(1.1-np.clip(al/L,0,1))+.004)))
    spr(np.clip(star+ss(.34,0,r),0,1),'FX_Star.png')
    n1=norm01(noise(g,2.2,2,30,seed=90)); n2=norm01(noise(g,1.6,4,60,seed=91))
    for i in range(2):
        nn=np.roll(n1,90*i,0)*.6+np.roll(n2,50*i,1)*.4; a=ss(1,.15,r*(1.32-.62*nn))*(.55+.45*nn); sh=.62+.38*norm01(nn-.35*v); spr(np.clip(a,0,1),f'FX_Smoke_{i}.png',(sh,sh,sh))
    a=ss(1,.0,np.hypot(u,v*7)); spr(a,'FX_Spark.png')
    a=np.exp(-((r-.93)/.022)**2)+.10*ss(.93,.70,r)*0; spr(np.clip(a,0,1)*(r<1),'FX_Ring.png')
    a=np.exp(-((r-.80)/.10)**2)*ss(1,.9,r); spr(a,'FX_Shock.png')
    s=ss(1,.10,r*(1.38-.75*n1))*(.55+.45*n2)+.35*ss(.9,.2,r)*ss(.55,.9,norm01(np.sin(an*17+n1*6)+n2)); spr(np.clip(s,0,1)*.92,'FX_Scorch.png',(.035,.035,.04))
    a=np.clip(ss(1,.92,np.abs(u)*1.02)*ss(1,.92,np.abs(v)*1.02),0,1)
    # bullet holes: dark core, broken lighter rim
    for nm,core,rim,jag in(('Wood',.20,(.62,.47,.31),.55),('Metal',.17,(.62,.62,.64),.12),('Stone',.13,(.66,.66,.68),.75)):
        rr=r*(1+jag*(n2-.5)*1.4+jag*.25*np.sin(an*7+n1*5)); hole=ss(core+.07,core-.03,rr); edge=ss(.62 if jag>.3 else .34,core+.05,rr); al=np.clip(np.maximum(hole,edge*(.75 if nm!='Metal' else .9)),0,1); k=1-hole
        spr(al,f'FX_Hole_{nm}.png',tuple(.03*hole+c*k*(.75+.4*n1) for c in rim))
    foot=np.maximum(ss(1.05,.85,np.hypot(u/.30,(v+.28)/.50)),ss(1.05,.85,np.hypot(u/.25,(v-.58)/.28)))*(.45+.55*(np.mod(v*11,1)>.38)); spr(np.clip(foot,0,1)*.8,'FX_Foot.png',(.03,.035,.05))
    # screen edge for damage, 16:9 safe
    e=np.maximum(np.abs(u),np.abs(v)); a=ss(.50,1.0,.55*e+.45*np.clip(r/1.35,0,1)); spr(a,'UI_Edge.png')
    big=1024//4; q=np.clip((1-r)*g/2/1.2,0,1); spr(q,'UI_Disc.png'); spr(np.clip((1-r)*g/2/1.2,0,1)*np.clip((r-.86)*g/2/1.2,0,1),'UI_Circle.png')

if want('icon'):
    q=4; g=128*q; im=Image.new('L',(g,g),0); d=ImageDraw.Draw(im); S=lambda *a:[k*q for k in a]
    d.ellipse(S(34,46,94,114),fill=255); d.rectangle(S(52,32,76,50),fill=255); d.rounded_rectangle(S(46,22,82,34),4*q,fill=255); d.line(S(80,28,100,44)+S(102,74),fill=255,width=6*q,joint='curve'); d.ellipse(S(20,20,44,44),outline=255,width=5*q)
    for yy in(66,82,98): d.line(S(36,yy,92,yy),fill=60,width=3*q)
    d.line(S(64,50,64,112),fill=60,width=3*q); a=np.asarray(im.resize((128,128),Image.LANCZOS),float)/255; save(np.stack([np.ones_like(a)]*3+[a],-1),'UI_Grenade.png')
