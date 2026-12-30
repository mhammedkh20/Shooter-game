"""Blender (headless): walls, gates, lamp posts, crates and the silhouettes outside the arena. Exports Environment.fbx (1 unit = 1 m).
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python Tools/make_environment.py [-- preview.png]"""
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Matrix, noise
ROOT=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','_Game','Art','Models')); bpy.ops.wm.read_factory_settings(use_empty=True)
MN=('Concrete_MAT','Steel_MAT','Container_MAT','Crate_MAT','Fence_MAT','LampLens_MAT','WarnLens_MAT','Sand_MAT','Tarp_MAT','Window_MAT'); mats={n:bpy.data.materials.new(n) for n in MN}; objs=[]
class B:
    """Builds one object out of bevelled boxes and cylinders; every face gets metre-scaled UVs."""
    def __init__(s,name): s.name=name; s.bm=bmesh.new(); s.slots=[]; s.smooth=set()
    def mi(s,m):
        if m not in s.slots: s.slots.append(m)
        return s.slots.index(m)
    def add(s,b,m,M):
        b.transform(M); b.normal_update(); me=bpy.data.meshes.new('t'); i=s.mi(m)
        for f in b.faces: f.material_index=i
        b.to_mesh(me); b.free(); s.bm.from_mesh(me); bpy.data.meshes.remove(me)
    def box(s,size,at,m,bev=.012,rot=None,taper=None):
        b=bmesh.new(); bmesh.ops.create_cube(b,size=1); b.transform(Matrix.Diagonal((*size,1)))
        if taper:
            for v in b.verts:
                if v.co.z>0: v.co.x*=taper[0]; v.co.y*=taper[1]
        if bev: bmesh.ops.bevel(b,geom=b.edges[:],offset=min(bev,min(size)*.3),segments=1,affect='EDGES',profile=.5)
        s.add(b,m,Matrix.Translation(at)@(rot.to_4x4() if rot else Matrix()))
    def cyl(s,r1,r2,a,b_,m,seg=12):
        a,b_=Vector(a),Vector(b_); d=b_-a; b=bmesh.new(); bmesh.ops.create_cone(b,segments=seg,radius1=r1,radius2=r2,depth=d.length,cap_ends=True); s.add(b,m,Matrix.Translation((a+b_)/2)@d.to_track_quat('Z','Y').to_matrix().to_4x4())
    def done(s,uvs=.5,smooth=0):
        bm=s.bm; bm.normal_update(); uv=bm.loops.layers.uv.verify()
        for f in bm.faces:
            n=f.normal; a=max(range(3),key=lambda i:abs(n[i])); k=1.0 if s.slots[f.material_index]=='Crate_MAT' else uvs
            c0=f.calc_center_median(); ext=[max(v.co[i] for v in f.verts)-min(v.co[i] for v in f.verts) for i in range(3)]
            for l in f.loops:
                c=l.vert.co; p=((c.y,c.z),(c.x,c.z),(c.x,c.y))[a]; e=((ext[1],ext[2]),(ext[0],ext[2]),(ext[0],ext[1]))[a]
                if s.slots[f.material_index]=='Crate_MAT' and e[1]>e[0]: p=(p[1],p[0])          # wood grain follows the long side of the plank
                l[uv].uv=(p[0]*k,p[1]*k)
        bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3]); me=bpy.data.meshes.new(s.name); bm.to_mesh(me); bm.free()
        for m in s.slots: me.materials.append(mats[m])
        if smooth:
            for p in me.polygons: p.use_smooth=True
            me.set_sharp_from_angle(angle=math.radians(smooth))
        o=bpy.data.objects.new(s.name,me); bpy.context.scene.collection.objects.link(o); objs.append(o); return o
rot=lambda ax,d:Matrix.Rotation(math.radians(d),3,ax)
# wall piece 4 m: footing, panel with two shallow recesses, metal cap with bolts
w=B('Env_Wall'); w.box((4,.46,.22),(0,0,.11),'Concrete_MAT',.03); w.box((3.99,.30,1.2),(0,0,.80),'Concrete_MAT',.015)
for x in(-1.94,0,1.94): w.box((.14 if x else .18,.37,1.18),(x,0,.80),'Concrete_MAT',.02)
w.box((4,.44,.07),(0,0,1.435),'Steel_MAT',.012); w.box((4,.36,.05),(0,0,1.385),'Steel_MAT',.01)
for x in(-1.5,-.5,.5,1.5):
    for y in(-.16,.16): w.cyl(.022,.018,(x,y,1.468),(x,y,1.482),'Steel_MAT',6)
w.done()
c=B('Env_WallCorner'); c.box((.62,.62,1.62),(0,0,.81),'Concrete_MAT',.03); c.box((.70,.70,.09),(0,0,1.655),'Steel_MAT',.015); c.done()
# gate pillar with a warning lamp
p=B('Env_GatePillar'); p.box((.92,.92,.30),(0,0,.15),'Concrete_MAT',.04); p.box((.70,.70,2.1),(0,0,1.3),'Concrete_MAT',.035); p.box((.80,.80,.10),(0,0,2.38),'Steel_MAT',.015)
for z in(.75,1.6): p.box((.76,.76,.09),(0,0,z),'Steel_MAT',.01)
p.cyl(.13,.13,(0,0,2.43),(0,0,2.50),'Steel_MAT',14); p.cyl(.095,.075,(0,0,2.50),(0,0,2.68),'WarnLens_MAT',14); p.cyl(.10,.09,(0,0,2.68),(0,0,2.70),'Steel_MAT',14)
for k in range(4): a=k*math.pi/2+.78; p.cyl(.009,.009,(math.cos(a)*.11,math.sin(a)*.11,2.49),(math.cos(a)*.10,math.sin(a)*.10,2.70),'Steel_MAT',5)
p.done(smooth=40)
t=B('Env_GateTrack'); t.box((4.0,.34,.035),(0,0,.0),'Steel_MAT',.008); [t.box((.06,.34,.02),(-1.9+i*.2,0,.02),'Steel_MAT',0) for i in range(20)]; t.done()
# lamp post: 5.2 m, arm towards +Y (screen or arena side), head pointing down
l=B('Env_LampPost'); l.box((.62,.62,.36),(0,0,.18),'Concrete_MAT',.04); l.box((.34,.34,.03),(0,0,.375),'Steel_MAT',.006); l.cyl(.085,.06,(0,0,.38),(0,0,5.1),'Steel_MAT',12); l.cyl(.10,.10,(0,0,.9),(0,0,1.2),'Steel_MAT',12)
l.cyl(.045,.04,(0,0,4.95),(0,1.25,5.25),'Steel_MAT',10); l.cyl(.025,.025,(0,0,4.35),(0,.75,5.12),'Steel_MAT',8); l.box((.36,.66,.13),(0,1.45,5.25),'Steel_MAT',.03); l.box((.28,.54,.03),(0,1.45,5.175),'LampLens_MAT',.005); l.done(smooth=40)
# crates: frame, inner boards and a cross brace on the four sides, like the wood barrier
def crate(name,s,h):
    k=B(name); f=.10; th=.045; r=random.Random(name); k.box((s-.07,s-.07,h-.05),(0,0,h/2),'Crate_MAT',0)
    for sx in(-1,1):
        for sy in(-1,1): k.box((f,f,h),(sx*(s/2-f/2),sy*(s/2-f/2),h/2),'Crate_MAT',.010)
    for a in range(4):
        R=rot('Z',90*a); n=5
        for i in range(n): k.box((s-.16,.022,(h-.2)/n-.012),R@Vector((0,-(s/2-.030),.10+(i+.5)*(h-.2)/n)),'Crate_MAT',.004,R)
        for z in(f/2,h-f/2): k.box((s-f*2+.01,th+.03,f),R@Vector((0,-(s/2-.036),z)),'Crate_MAT',.008,R)
        L=math.hypot(s-f*2,h-f*2)-.03; k.box((L,th*.7,f*.85),R@Vector((0,-(s/2-.022),h/2)),'Crate_MAT',.006,R@rot('Y',math.degrees(math.atan2(h-f*2,s-f*2))*(1 if a%2 else -1)))
        for sx in(-1,1):
            for z in(f/2,h-f/2): k.cyl(.011,.009,R@Vector((sx*(s/2-.05),-(s/2+.0),z)),R@Vector((sx*(s/2-.05),-(s/2+.007),z)),'Steel_MAT',6)
    for i in range(5): k.box((s-.02,(s-.02)/5-.010,.03),(0,-(s-.02)/2+(i+.5)*(s-.02)/5,h),'Crate_MAT',.006)
    k.done()
crate('Env_Crate_L',1.15,1.1); crate('Env_Crate_S',.82,.78)
# shipping container (outside the walls)
k=B('Env_Container'); L,W,H=6.06,2.44,2.59
for sx in(-1,1):
    for sy in(-1,1): k.box((.16,.16,H),(sx*(L/2-.08),sy*(W/2-.08),H/2),'Container_MAT',.02)
    for z in(.09,H-.09): k.box((.16,W,.18),(sx*(L/2-.08),0,z),'Container_MAT',.02)
for sy in(-1,1):
    for z in(.09,H-.09): k.box((L,.16,.18),(0,sy*(W/2-.08),z),'Container_MAT',.02)
    n=26
    for i in range(n): k.box(((L-.3)/n*.55,.05,H-.34),(-(L-.3)/2+(i+.5)*(L-.3)/n,sy*(W/2-.055),H/2),'Container_MAT',.018)
    k.box((L-.3,.03,H-.3),(0,sy*(W/2-.10),H/2),'Container_MAT',0)
k.box((.04,W-.3,H-.3),(-L/2+.07,0,H/2),'Container_MAT',0); k.box((.06,W-.3,H-.3),(L/2-.06,0,H/2),'Container_MAT',.01); k.box((L-.1,W-.1,.06),(0,0,H-.05),'Container_MAT',0)
for i in range(18): k.box((.16,W-.2,.03),(-(L-.3)/2+(i+.5)*(L-.3)/18,0,H-.012),'Container_MAT',.01)
for y in(-.8,-.35,.35,.8): k.cyl(.022,.022,(L/2+.0,y,.2),(L/2+.0,y,H-.2),'Steel_MAT',8)
k.done()
f=B('Env_Fence'); [f.cyl(.035,.035,(x,0,0),(x,0,2.5),'Steel_MAT',8) for x in(-2,2)]; [f.cyl(.02,.02,(-2,0,z),(2,0,z),'Steel_MAT',6) for z in(.12,2.42)]
b=bmesh.new(); vs=[b.verts.new(q) for q in((-2,0,.12),(2,0,.12),(2,0,2.42),(-2,0,2.42))]; b.faces.new(vs); f.add(b,'Fence_MAT',Matrix()); f.done(1.0)
q=B('Env_Pole'); q.cyl(.15,.11,(0,0,0),(0,0,8.2),'Crate_MAT',10); q.box((2.2,.12,.14),(0,0,7.5),'Crate_MAT',.015); q.box((1.5,.12,.14),(0,0,6.8),'Crate_MAT',.015); [q.cyl(.05,.035,(x,0,7.57),(x,0,7.75),'Steel_MAT',8) for x in(-1,-.45,.45,1)]; q.done(smooth=40)
g=B('Env_Block'); g.box((2.4,.7,.8),(0,0,.4),'Concrete_MAT',.05,taper=(.96,.7)); g.done()
# low building silhouette with a parapet, roof units and a few windows
h=B('Env_Building'); h.box((12,7,4.6),(0,0,2.3),'Concrete_MAT',.03); 
for y,s in((-3.42,1),(3.42,1)): h.box((12.1,.26,.5),(0,y,4.8),'Concrete_MAT',.03)
for x in(-5.92,5.92): h.box((.26,7,.5),(x,0,4.8),'Concrete_MAT',.03)
h.box((2.2,1.6,1.1),(-2.6,.6,5.2),'Steel_MAT',.04); h.box((1.2,1.2,.8),(2.4,-.8,5.0),'Steel_MAT',.04); h.cyl(.22,.22,(4.4,1.4,4.6),(4.4,1.4,6.4),'Steel_MAT',10)
for i,x in enumerate((-4.4,-1.6,1.2,4.0)):
    h.box((1.5,.10,1.1),(x,-3.5,2.7),'Steel_MAT',.02); h.box((1.32,.05,.92),(x,-3.545,2.7),'Window_MAT',0)
h.box((1.3,.10,2.2),(-3.0,-3.5,1.1),'Steel_MAT',.02); h.done()
# sand spill and folded tarp
def heap(name,rx,ry,hh,m,seed,nz,seg=20):
    b=bmesh.new(); r=8; rings=[]
    for j in range(1,r+1):
        u=j/r; rings.append([b.verts.new((math.cos(a)*rx*u*(1+.30*noise.noise(Vector((math.cos(a)*1.3,math.sin(a)*1.3,seed)))),math.sin(a)*ry*u*(1+.30*noise.noise(Vector((math.cos(a)*1.3+4,math.sin(a)*1.3,seed)))),max(-.012 if j==r else 0,hh*(1-u*u)**1.3*(1+nz*noise.noise(Vector((math.cos(a)*u*3,math.sin(a)*u*3,seed+9))))-(.012 if j==r else 0)))) for a in(i*math.tau/seg for i in range(seg))])
    c=b.verts.new((0,0,hh)); [b.faces.new((c,rings[0][i],rings[0][(i+1)%seg])) for i in range(seg)]
    for A,C in zip(rings,rings[1:]): [b.faces.new((A[i],C[i],C[(i+1)%seg],A[(i+1)%seg])) for i in range(seg)]
    o=B(name); o.add(b,m,Matrix()); o.done(1.0 if m=='Sand_MAT' else .7,60)
heap('Env_Sand_0',.75,.42,.075,'Sand_MAT',1,.7); heap('Env_Sand_1',.45,.34,.05,'Sand_MAT',5,.7); 
b=bmesh.new(); n=34; g=[]
for j in range(n+1):
    for i in range(n+1):
        x,y=(i/n*2-1),(j/n*2-1); p=Vector((x*1.15,y*.85,0)); f=lambda k,o:abs(noise.noise(Vector((x*k+o,y*k*.6+x*1.1,o))))
        e=max(0,1-max(abs(x),abs(y))**4); z=e*(.055+.30*(1-f(1.7,3))**4*.55+.16*(1-f(3.6,8))**5); p.x+=.10*noise.noise(Vector((y*2.4,x,1))); p.y+=.10*noise.noise(Vector((x*2.4,y,6))); g.append(b.verts.new((p.x,p.y,z-.004)))
for j in range(n):
    for i in range(n): k=j*(n+1)+i; b.faces.new((g[k],g[k+1],g[k+n+2],g[k+n+1]))
o=B('Env_Tarp_0'); o.add(b,'Tarp_MAT',Matrix()); o.done(.7,48)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.join(ROOT,'Environment.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
print('ENV',[(o.name,len(o.data.polygons),tuple(round(x,2) for x in o.dimensions)) for o in objs])
# the broken barrier again, triangulated, so Unity keeps every face
if '--planks' in sys.argv:
    src=sys.argv[sys.argv.index('--planks')+1]; bpy.ops.wm.open_mainfile(filepath=src); root=bpy.data.objects['Prop_Wood_Barrier_Broken']; root.location=(0,0,0); ks=[o for o in bpy.data.objects if o.parent==root]
    for o in ks+[root]: o.hide_viewport=False; o.hide_set(False)
    bpy.ops.object.select_all(action='DESELECT')
    for o in ks:
        b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b,faces=b.faces[:],quad_method='BEAUTY',ngon_method='EAR_CLIP'); bmesh.ops.dissolve_degenerate(b,dist=.0004,edges=b.edges[:]); b.to_mesh(o.data); b.free(); o.select_set(True)
    root.select_set(True); bpy.ops.export_scene.fbx(filepath=os.path.join(ROOT,'Prop_Wood_Barrier_Broken.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',object_types={'MESH','EMPTY'},mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('PLANKS',len(ks))
