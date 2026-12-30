"""Blender (headless): models the small no-collision dressing pieces and exports Dressing.fbx
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python Tools/make_dressing.py"""
import bpy, bmesh, math, os, random
from mathutils import Vector, noise, Matrix
ROOT=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','_Game','Art','Models'))
bpy.ops.wm.read_factory_settings(use_empty=True); random.seed(7)
mats={n:bpy.data.materials.new(n) for n in('Rubble_MAT','Weeds_MAT','Plank_MAT','Brass_MAT','Paper_MAT','Cable_MAT')}
def finish(bm,name,mat,smooth=False):
    bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3]); me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mats[mat])
    for p in me.polygons: p.use_smooth=smooth
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
def boxuv(bm,scale=1.0):
    uv=bm.loops.layers.uv.verify()
    for f in bm.faces:
        n=f.normal; a=max(range(3),key=lambda i:abs(n[i]))
        for l in f.loops:
            c=l.vert.co; l[uv].uv=((c.y,c.z),(c.x,c.z),(c.x,c.y))[a]; l[uv].uv*=scale
def stone(bm,at,r,seed,flat=.62):
    b=bmesh.new(); bmesh.ops.create_icosphere(b,subdivisions=2,radius=1); rnd=random.Random(seed)
    # chop by random planes => broken-concrete facets
    for v in b.verts: v.co*=1+.22*noise.noise(v.co*1.3+Vector((seed*3.1,0,0)))
    for _ in range(9):
        n=Vector((rnd.gauss(0,1),rnd.gauss(0,1),rnd.gauss(0,1))).normalized(); d=rnd.uniform(.55,.86)
        for v in b.verts:
            k=v.co.dot(n)-d
            if k>0: v.co-=n*k
    bmesh.ops.dissolve_limit(b,angle_limit=math.radians(9),verts=b.verts[:],edges=b.edges[:]); bmesh.ops.triangulate(b,faces=b.faces[:])
    M=Matrix.Translation(at)@Matrix.Rotation(rnd.uniform(0,6.28),4,'Z')@Matrix.Diagonal((r*rnd.uniform(.8,1.25),r*rnd.uniform(.7,1.05),r*flat*rnd.uniform(.8,1.1),1))
    b.transform(M); lo=min(v.co.z for v in b.verts); 
    for v in b.verts: v.co.z+=-lo-r*.10
    me=bpy.data.meshes.new('t'); b.to_mesh(me); b.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
objs=[]
for i,(cnt,spread,rmin,rmax) in enumerate([(1,0,.17,.17),(1,0,.11,.11),(6,.34,.04,.15),(9,.50,.03,.17),(13,.62,.025,.09),(7,.42,.02,.05)]):
    bm=bmesh.new(); r=random.Random(100+i)
    for k in range(cnt):
        a=r.uniform(0,6.28); d=spread*math.sqrt(r.random()); rad=r.uniform(rmin,rmax)*(1.15-.6*(d/spread if spread else 0))
        stone(bm,Vector((math.cos(a)*d,math.sin(a)*d*.75,0)),rad,i*50+k)
    bm.normal_update(); boxuv(bm,1.6); objs.append(finish(bm,f'Dress_Rubble_{i}','Rubble_MAT'))
for i,(h,w,q) in enumerate([(.42,.46,4),(.30,.36,3),(.55,.42,4)]):
    bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); r=random.Random(i)
    for k in range(q):
        a=math.pi*k/q+r.uniform(-.2,.2); c,s=math.cos(a),math.sin(a); tilt=r.uniform(-.09,.09); ox,oy=r.uniform(-.05,.05),r.uniform(-.05,.05); hh=h*r.uniform(.8,1.1)
        vs=[bm.verts.new((ox+c*x-s*t,oy+s*x+c*t,z)) for x,z,t in((-w/2,-.01,0),(w/2,-.01,0),(w/2,hh,tilt),(-w/2,hh,tilt))]
        f=bm.faces.new(vs)
        for l,u in zip(f.loops,((0,0),(1,0),(1,1),(0,1))): l[uv].uv=u
    objs.append(finish(bm,f'Dress_Weeds_{i}','Weeds_MAT'))
def slab(bm,at,size,rotz,tilt=0,jag=0,seed=0):
    b=bmesh.new(); bmesh.ops.create_cube(b,size=1); bmesh.ops.subdivide_edges(b,edges=[e for e in b.edges if abs(e.verts[0].co.y-e.verts[1].co.y)>.5 or abs(e.verts[0].co.z-e.verts[1].co.z)>.5],cuts=2); r=random.Random(seed)
    for v in b.verts:
        if abs(v.co.x)>.49: v.co.x+=r.uniform(-jag,jag)/size[0]
    b.transform(Matrix.Translation(at)@Matrix.Rotation(rotz,4,'Z')@Matrix.Rotation(tilt,4,'Y')@Matrix.Diagonal((*size,1)))
    me=bpy.data.meshes.new('t'); b.to_mesh(me); b.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
for i in range(2):
    bm=bmesh.new(); r=random.Random(40+i)
    for k in range(1+i*2): slab(bm,Vector((r.uniform(-.1,.1)*k,r.uniform(-.25,.25)*k,.018+.034*k)),(r.uniform(.6,1.1),.13,.032),r.uniform(-.6,.6),0,.05,k)
    bm.normal_update(); boxuv(bm,1); objs.append(finish(bm,f'Dress_Plank_{i}','Plank_MAT'))
bm=bmesh.new(); r=random.Random(5)
for k in range(9):
    b=bmesh.new(); bmesh.ops.create_cone(b,segments=7,radius1=.0065,radius2=.0055,depth=.045,cap_ends=True)
    a=r.uniform(0,6.28); d=.32*math.sqrt(r.random()); b.transform(Matrix.Translation((math.cos(a)*d,math.sin(a)*d,.0065))@Matrix.Rotation(r.uniform(0,6.28),4,'Z')@Matrix.Rotation(math.pi/2,4,'Y'))
    me=bpy.data.meshes.new('t'); b.to_mesh(me); b.free(); bm.from_mesh(me)
bm.normal_update(); boxuv(bm); objs.append(finish(bm,'Dress_Casings_0','Brass_MAT',True))
for i in range(2):
    bm=bmesh.new(); r=random.Random(60+i)
    for k in range(2+i):
        b=bmesh.new(); bmesh.ops.create_grid(b,x_segments=4,y_segments=5,size=.5)
        for v in b.verts: v.co.z=.10*max(0,.35+noise.noise(v.co*2.2+Vector((k*7,i*3,0))))
        b.transform(Matrix.Translation((r.uniform(-.25,.25),r.uniform(-.2,.2),.012+k*.004))@Matrix.Rotation(r.uniform(0,6.28),4,'Z')@Matrix.Diagonal((.21,.297,.21,1)))
        me=bpy.data.meshes.new('t'); b.to_mesh(me); b.free(); bm.from_mesh(me)
    bm.normal_update(); boxuv(bm,3); objs.append(finish(bm,f'Dress_Paper_{i}','Paper_MAT',True))
for i in range(2):                                                     # loose cables
    bm=bmesh.new(); r=random.Random(80+i); p=Vector((-1.1,0,.016)); a=r.uniform(-.4,.4); pts=[p.copy()]
    for _ in range(26): a+=r.gauss(0,.33); p=p+Vector((math.cos(a),math.sin(a),0))*.09; pts.append(p.copy())
    prev=None
    for j,q in enumerate(pts):
        t=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized(); s=Vector((-t.y,t.x,0)); ring=[bm.verts.new(q+(s*math.cos(u)+Vector((0,0,1))*math.sin(u))*.015) for u in[k*math.tau/6 for k in range(6)]]
        if prev: [bm.faces.new((prev[k],prev[(k+1)%6],ring[(k+1)%6],ring[k])) for k in range(6)]
        prev=ring
    bm.normal_update(); boxuv(bm); objs.append(finish(bm,f'Dress_Cable_{i}','Cable_MAT',True))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.join(ROOT,'Dressing.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
print('DRESSING',[(o.name,len(o.data.polygons)) for o in objs])
