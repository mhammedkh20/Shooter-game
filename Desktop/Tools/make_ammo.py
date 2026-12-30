"""Blender (headless): models what enemies leave on the ground and exports Ammo.fbx (Ammo_Mags, Ammo_Can)
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python Tools/make_ammo.py -- [preview.png]"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
ROOT=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','_Game','Art','Models'))
bpy.ops.wm.read_factory_settings(use_empty=True)
NAMES=('AmmoPaint','AmmoDark','Brass','AmmoCopper','AmmoMark'); LOOK=((.17,.20,.10),(.045,.05,.055),(.78,.52,.20),(.62,.27,.12),(.86,.70,.30))
mats=[bpy.data.materials.new(n+'_MAT') for n in NAMES]; PAINT,DARK,BRASS,COPPER,MARK=range(5)
T,R,S=Matrix.Translation,Matrix.Rotation,lambda x,y,z:Matrix.Diagonal((x,y,z,1)); rad=math.radians
class Part:
    def __init__(s): s.bm=bmesh.new()
    def add(s,b,M,mat=None):
        if mat is not None:
            for f in b.faces: f.material_index=mat
        b.transform(M); bmesh.ops.recalc_face_normals(b,faces=b.faces[:]) if mat is not None else None; me=bpy.data.meshes.new('t'); b.to_mesh(me); b.free(); s.bm.from_mesh(me); bpy.data.meshes.remove(me)
    def box(s,size,M,mat,bevel=.006,seg=2):
        b=bmesh.new(); bmesh.ops.create_cube(b,size=1); b.transform(S(*size)); bmesh.ops.bevel(b,geom=b.edges[:],offset=bevel,segments=seg,profile=.7,affect='EDGES'); s.add(b,M,mat)
    def lathe(s,prof,M,mat,n=14):                                      # profile (along x, radius)
        b=bmesh.new(); rings=[[b.verts.new((x,r*math.cos(k*math.tau/n),r*math.sin(k*math.tau/n))) for k in range(n)] for x,r in prof]
        for a,c in zip(rings,rings[1:]):
            for k in range(n): b.faces.new((a[k],a[(k+1)%n],c[(k+1)%n],c[k]))
        b.faces.new(rings[0][::-1]); b.faces.new(rings[-1]); s.add(b,M,mat)
    def round(s,L,r,M):                                                # one rifle cartridge: case with rim and shoulder, copper bullet
        s.lathe([(0,.80),(.012,.98),(.045,.98),(.055,.80),(.085,.80),(.10,1),(.60,.95),(.70,.60),(.79,.58)],M@S(L,r,r),BRASS)
        s.lathe([(.77,.50),(.84,.50),(.91,.40),(.96,.25),(1,.07)],M@S(L,r,r),COPPER)
    def mag(s,M,L=.29,W=.118,D=.050,bend=.60):                         # curved rifle magazine: length along x, front edge = +y, thickness z
        n=14; hw,hd=W/2,D/2; c=.011
        sec=[(-hw+c,-hd),(hw-c,-hd),(hw,-hd+c),(hw,hd-c),(hw-c,hd),(-hw+c,hd),(-hw,hd-c),(-hw,-hd+c)]
        def at(t,y,z): a=t*L/bend; return Vector(((bend-y)*math.sin(a),bend-(bend-y)*math.cos(a),z))
        def sweep(sec,t0,t1,mat):
            b=bmesh.new(); rs=[[b.verts.new(at(t0+(t1-t0)*i/n,y,z)) for y,z in sec] for i in range(n+1)]; k=len(sec)
            for p,q in zip(rs,rs[1:]):
                for j in range(k): b.faces.new((p[j],p[(j+1)%k],q[(j+1)%k],q[j]))
            b.faces.new(rs[0][::-1]); b.faces.new(rs[-1]); s.add(b,M,mat)
        sweep(sec,0,1,DARK)
        for y in(-.034,-.004,.026):                                      # pressed ribs on both faces
            for z in(1,-1): sweep([(y-.006,z*(hd-.002)),(y+.006,z*(hd-.002)),(y+.0035,z*(hd+.0045)),(y-.0035,z*(hd+.0045))],.10,.86,DARK)
        sweep([(-hw-.003,-hd-.003),(hw+.003,-hd-.003),(hw+.003,hd+.003),(-hw-.003,hd+.003)],.12,.165,MARK)   # painted band
        s.box((.022,W+.020,D+.014),M@T(at(-.02,0,0)),DARK,.005)         # base plate
        e=at(1,0,0); A=M@T(e)@R(L/bend,4,'Z')
        for z in(1,-1): s.box((.026,W*.80,.007),A@T((.008,-.010,z*(hd-.004))),DARK,.002,1)                  # feed lips
        s.round(.128,.0165,A@T((.024,-W/2-.004,.008))@R(rad(90),4,'Z')); s.round(.128,.0165,A@T((.002,-W/2-.004,-.010))@R(rad(90),4,'Z'))
    def text(s,word,size,M):
        c=bpy.data.curves.new('t','FONT'); c.body=word; c.size=size; c.align_x='CENTER'; c.align_y='CENTER'; c.extrude=.0012; c.resolution_u=2; o=bpy.data.objects.new('t',c); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update()
        me=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); b=bmesh.new(); b.from_mesh(me); o.to_mesh_clear(); bpy.data.objects.remove(o); s.add(b,M,MARK)
    def finish(s,name):
        bm=s.bm; bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bm.normal_update(); uv=bm.loops.layers.uv.verify()
        for f in bm.faces:
            a=max(range(3),key=lambda i:abs(f.normal[i]))
            for l in f.loops: v=l.vert.co; l[uv].uv=Vector(((v.y,v.z),(v.x,v.z),(v.x,v.y))[a])*2.2
        bmesh.ops.split_edges(bm,edges=[e for e in bm.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>rad(38)]); bmesh.ops.triangulate(bm,faces=bm.faces[:])
        me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
        for m in mats: me.materials.append(m)
        for p in me.polygons: p.use_smooth=True
        o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); lo=min(v.co.z for v in me.vertices); me.transform(T((0,0,-lo))); return o
def mags():
    p=Part(); p.mag(R(rad(-10),4,'Z')@T((-.19,-.115,.028))); p.mag(T((.0,.055,.074))@R(rad(28),4,'Z')@R(rad(-9),4,'Y')@R(rad(7),4,'X')@T((-.13,-.02,0)))
    for x,y,a in((.215,-.13,24),(-.20,.10,118),(-.02,-.225,-14)): p.round(.150,.0195,T((x,y,.0195))@R(rad(a),4,'Z')@T((-.06,0,0)))
    return p.finish('Ammo_Mags')
def can():
    p=Part(); X,Y,Z=.44,.235,.245; b=bmesh.new(); bmesh.ops.create_cube(b,size=1); b.transform(T((0,0,Z/2))@S(X,Y,Z)); up=[e for e in b.edges if abs(e.verts[0].co.z-e.verts[1].co.z)>.1]; bmesh.ops.bevel(b,geom=up,offset=.022,segments=3,profile=.5,affect='EDGES')
    low=[e for e in b.edges if all(v.co.z<.001 for v in e.verts)]; bmesh.ops.bevel(b,geom=low,offset=.008,segments=2,profile=.5,affect='EDGES')
    top=max(b.faces,key=lambda f:f.calc_center_median().z); bmesh.ops.inset_region(b,faces=[top],thickness=.009,depth=0); r=bmesh.ops.extrude_discrete_faces(b,faces=[top]); f=r['faces'][0]; bmesh.ops.translate(b,verts=f.verts[:],vec=(0,0,-.075)); p.add(b,Matrix(),PAINT)
    p.box((X+.014,Y+.014,.016),T((0,0,Z-.018)),PAINT,.004,1); hole=p.bm                                    # rolled rim, its middle is hidden under the rounds
    for z in(.050,.165): p.box((X+.008,Y+.008,.010),T((0,0,z)),PAINT,.004,1)                                # pressed ribs
    for x in(1,-1): p.box((.012,.10,.030),T((x*(X/2+.006),0,.200)),DARK,.004,1)                             # side handles
    p.box((.075,.012,.085),T((0,-Y/2-.008,.198)),DARK,.004,1); p.box((.050,.016,.016),T((0,-Y/2-.014,.170)),DARK,.004,1)          # latch
    for i in range(9): x=(i-4)*.0445; p.round(.205,.0215,T((x,.100,Z+.004+(.006 if i%2 else 0)))@R(rad(-90),4,'Z'))                # rounds side by side, bullets to the front
    for i in range(3): p.round(.205,.0215,T((-.115+i*.052,.092,Z+.041))@R(rad(-90+(-9,4,13)[i]),4,'Z'))
    H=T((0,Y/2+.004,Z-.004))@R(rad(-112),4,'X'); p.box((X+.018,Y+.016,.026),H@T((0,-Y/2-.004,.0)),PAINT,.008); p.box((X-.05,Y-.05,.008),H@T((0,-Y/2-.004,-.013)),DARK,.003,1)      # open lid, hinge at the back
    for x in(1,-1): p.box((.014,.014,.030),H@T((x*.075,-Y/2,.024)),DARK,.003,1)
    p.box((.17,.016,.012),H@T((0,-Y/2,.038)),DARK,.004,1)
    F=T((0,-Y/2-.0008,.108))@R(rad(90),4,'X'); p.text('5.56',.078,T((-.125,0,0))@F); p.text('AMMO',.060,T((.120,0,0))@F); p.box((X*.985,.002,.012),T((0,-Y/2-.0006,.030)),MARK,.0006,1)
    for x,y,a in((.27,-.10,70),(.24,-.17,20),(-.10,-.20,-12)): p.round(.150,.0175,T((x,y,.0175))@R(rad(a),4,'Z')@T((-.07,0,0)))
    return p.finish('Ammo_Can')
objs=[mags(),can()]; bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.join(ROOT,'Ammo.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
print('AMMO',[(o.name,len(o.data.polygons),[round(v,3) for v in o.dimensions]) for o in objs])
if '--' in sys.argv and sys.argv[-1].endswith('.png'):                 # quick look: near view on top, the angle of the game camera below
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=24; sc.cycles.use_denoising=False; sc.render.resolution_x,sc.render.resolution_y=1500,700; sc.view_settings.view_transform='Standard'
    for m,c,k in zip(mats,LOOK,(.1,.5,.95,.9,0)):
        m.use_nodes=True; q=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); q.inputs['Base Color'].default_value=(*c,1); q.inputs['Metallic'].default_value=k; q.inputs['Roughness'].default_value=.42
    objs[0].location.x=-.42; objs[1].location.x=.36; me=bpy.data.meshes.new('floor'); me.from_pydata([(-4,-4,0),(4,-4,0),(4,4,0),(-4,4,0)],[],[(0,1,2,3)]); sc.collection.objects.link(bpy.data.objects.new('floor',me))
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; next(n for n in w.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(.32,.38,.50,1); l=bpy.data.lights.new('s','AREA'); l.energy=60; l.size=1.5; lo=bpy.data.objects.new('s',l); lo.location=(-1.2,-1.4,2.2); sc.collection.objects.link(lo); lo.rotation_euler=(-lo.location).to_track_quat('-Z','Y').to_euler()
    ca=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',ca); sc.collection.objects.link(co); sc.camera=co; ca.lens=70; co.location=(0,-1.95,1.88); co.rotation_euler=(Vector((0,0,.10))-co.location).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=sys.argv[-1]; bpy.ops.render.render(write_still=True)
