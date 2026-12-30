"""Blender (headless), on a COPY of the blend file: rebuilds the three death clips and exports the animated FBX files.
Blender -b copy.blend --python Tools/make_deaths.py -- <output folder> [preview folder]"""
import bpy, math, sys, os
from mathutils import Vector, Quaternion, Matrix
args=sys.argv[sys.argv.index('--')+1:]; OUT=args[0]; PREV=args[1] if len(args)>1 else None
sc=bpy.context.scene; sc.render.fps=24
X,Y,Z=Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1))
upd=lambda: bpy.context.view_layer.update()
def smooth(t): return t*t*(3-2*t)
EASE={'s':smooth,'in':lambda t:t*t,'out':lambda t:1-(1-t)**2,'lin':lambda t:t}

class Poser:
    def __init__(s,rig,mesh,src):
        s.o=bpy.data.objects[rig]; s.m=bpy.data.objects[mesh]; s.b=s.o.pose.bones
        for x in(s.o,s.m): x.hide_viewport=False; x.hide_set(False)
        a=bpy.data.actions[src]; s.o.animation_data_create(); s.o.animation_data.action=a; s.o.animation_data.action_slot=a.slots[0]; sc.frame_set(int(a.frame_range[0])); upd()
        s.start=s.get(); s.o.animation_data.action=None
    def get(s): return {b.name:(b.location.copy(),b.rotation_quaternion.copy()) for b in s.b}
    def set(s,p):
        for n,(l,q) in p.items(): s.b[n].location=l; s.b[n].rotation_quaternion=q
        upd()
    def rest(s):
        for b in s.b: b.location=(0,0,0); b.rotation_quaternion=(1,0,0,0)
        upd()
    def h(s,n): return s.b[n].head.copy()
    def rot(s,n,axis,deg):
        b=s.b[n]; h=b.head.copy(); b.matrix=Matrix.Translation(h)@Matrix.Rotation(math.radians(deg),4,axis)@Matrix.Translation(-h)@b.matrix; upd()
    def move(s,n,v): b=s.b[n]; b.matrix=Matrix.Translation(Vector(v))@b.matrix; upd()
    def orient(s,n,q): b=s.b[n]; b.matrix=Matrix.Translation(b.head)@q.to_matrix().to_4x4(); upd()
    def aim(s,n,child,target):
        b=s.b[n]; h=b.head.copy(); cur=(s.h(child) if child else b.tail)-h; q=cur.rotation_difference(target-h); b.matrix=Matrix.Translation(h)@q.to_matrix().to_4x4()@Matrix.Translation(-h)@b.matrix; upd()
    def ik(s,up,lo,end,target,hint):
        a,k,e=s.h(up),s.h(lo),s.h(end); l1,l2=(k-a).length,(e-k).length; d=target-a; L=max(abs(l1-l2)+.002,min(l1+l2-.002,d.length)); u=d.normalized(); hv=(hint-u*hint.dot(u)).normalized()
        c=(l1*l1-l2*l2+L*L)/(2*L); knee=a+u*c+hv*math.sqrt(max(0,l1*l1-c*c)); s.aim(up,lo,knee); s.aim(lo,end,a+u*L)
    def low(s,mesh=None):
        dg=bpy.context.evaluated_depsgraph_get(); e=(mesh or s.m).evaluated_get(dg); m=e.to_mesh(); M=e.matrix_world; r=min((M@v.co).z for v in m.vertices); e.to_mesh_clear(); return r
    def bake(s,name,keys,root,length,floor):
        """keys: (frame, pose, ease, lift). Blends the poses, then lifts or lowers the root so the mesh always touches the floor."""
        if name in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[name])
        act=bpy.data.actions.new(name); act.use_fake_user=True; slot=act.slots.new(id_type='OBJECT',name=s.o.name); prev={}
        out=[]
        for f in range(length+1):
            i=max(k for k in range(len(keys)) if keys[k][0]<=f); A=keys[i]; B=keys[min(i+1,len(keys)-1)]
            t=0 if A is B else EASE[B[2]]((f-A[0])/(B[0]-A[0]))
            p={n:(A[1][n][0].lerp(B[1][n][0],t),A[1][n][1].slerp(B[1][n][1] if A[1][n][1].dot(B[1][n][1])>=0 else -B[1][n][1],t)) for n in A[1]}
            lift=A[3]+(B[3]-A[3])*t; s.set(p)
            s.move(root,(0,0,floor+lift-s.low())); out.append(s.get())
        s.o.animation_data.action=act; s.o.animation_data.action_slot=slot
        for f,p in enumerate(out):
            for n,(l,q) in p.items():
                b=s.b[n]; q=q.copy()
                if n in prev and prev[n].dot(q)<0: q.negate()
                prev[n]=q.copy(); b.location=l; b.rotation_quaternion=q; b.scale=(1,1,1)
                b.keyframe_insert('location',frame=f,group=n); b.keyframe_insert('rotation_quaternion',frame=f,group=n); b.keyframe_insert('scale',frame=f,group=n)
        return act

# ---------------------------------------------------------------- creature: buckles, rolls onto its side, settles
c=Poser('Creature_Rig','Creature_Mesh','Creature_Idle'); S0=c.start; c.set(S0); FL=-0.09                     # the idle feet dip 9 cm; the prefab is raised by the same amount
d=(c.h('Spine3')-c.h('Hips')); d.z=0; d.normalize(); side=Z.cross(d)
def C(roll,lift,shift,front,back,neck):                                                                    # still on its feet: buckling
    c.set(S0); c.rot('Hips',d,roll); c.move('Hips',side*(-shift))
    for sh,fa,g in(('LeftShoulder','LeftForeArm',1),('RightShoulder','RightForeArm',.6)): c.rot(sh,side,front*g); c.rot(fa,side,-front*.7*g)
    for ul,ll,g in(('LeftUpLeg','LeftLeg',.7),('RightUpLeg','RightLeg',1)): c.rot(ul,side,back*g); c.rot(ll,side,-back*.8*g)
    for n in('Neck','Neck1','Head'): c.rot(n,side,neck/3)
    return c.get()
def L(up,spread,bend,nk,jaw=0,over=0):
    """Lying on the left side: built from the clean rest pose, every foot is placed close to the ground."""
    c.rest(); f=c.h('Spine3')-c.h('Hips'); f.z=0; f.normalize(); c.rot('Hips',Z,math.degrees(math.atan2(f.x*d.y-f.y*d.x,f.x*d.x+f.y*d.y)))
    c.rot('Hips',d,FALL*(90+over)); c.move('Hips',(0,0,.24+up-c.h('Hips').z)); v=side*FALL                              # v = where the belly and the legs point
    for n in('Spine','Spine1','Spine2','Spine3'): c.rot(n,Z,FALL*bend/4)
    for n in('Neck','Neck1','Head'): c.rot(n,Z,FALL*nk/3); c.rot(n,side,(3 if up<.05 else -2))
    c.rot('Jaw',Z,-FALL*jaw)
    for S,low in((LOW,1),(HIGH,0)):
        for A,B,E,fw,rch in((S+'Shoulder',S+'Arm',None,1,0),(S+'Arm',S+'ForeArm',S+'FrontFoot',1,.40),(S+'UpLeg',S+'Leg',S+'HindFoot',-1,.52)):
            if E is None: continue
            h=c.h(A); t=h+v*(rch+(.06 if low else -.04))+d*fw*(spread*(1.0 if low else .45)+(.02 if low else .10)); t.z=c.h('Hips').z-.20+(.0 if low else .10)+up*.5; c.ik(A,B,E,t,(-d if fw>0 else d)+Z*.05)
    return c.get()
c.rest(); print('CREATURE REST',[(n,tuple(round(x,2) for x in c.h(n))) for n in('Hips','Spine3','Head','LeftArm','LeftForeArm','LeftFrontFoot','LeftUpLeg','LeftLeg','LeftHindFoot','RightHindFoot')])
FALL=1; c.rot('Hips',d,90); LOW,HIGH=('Left','Right') if c.h('LeftUpLeg').z<c.h('RightUpLeg').z else('Right','Left')
k=[(0,S0,'s',0),(4,C(-6,0,.0,-12,-8,-26),'out',.02),(11,C(16,0,.05,26,30,20),'s',0),(16,C(42,0,.14,16,22,8),'in',0),(21,L(.03,.20,-10,-10,14,4),'in',0),(24,L(.10,.10,-4,8,6,-6),'out',.03),(28,L(0,.17,-10,14,10),'in',0),(36,L(0,.19,-12,18,12),'s',0)]
c.bake('Creature_Death',k,'Hips',36,FL)

# ---------------------------------------------------------------- robot: jolts, front legs give way, hull slams down, turret droops
r=Poser('Robot_Rig','Robot_Mesh','Idle'); R0=r.start; r.set(R0)
LEG=[f'{a}_{b}' for a in('front','back') for b in 'LR']; foot={l:(r.h(l+'_ankle'),r.b[l+'_ankle'].matrix.to_quaternion(),r.b[l+'_foot'].matrix.to_quaternion()) for l in LEG}
names={g.index:g.name for g in r.m.vertex_groups}; notbody=('hip','_leg','ankle','_foot','turret','barrel','sensor'); isleg=lambda n:any(k in n for k in notbody) and 'control' not in n
hull=[v.index for v in r.m.data.vertices if v.groups and not isleg(names[max(v.groups,key=lambda g:g.weight).group])]
def hull_low():
    dg=bpy.context.evaluated_depsgraph_get(); e=r.m.evaluated_get(dg); m=e.to_mesh(); z=min((e.matrix_world@m.vertices[i].co).z for i in hull); e.to_mesh_clear(); return z
hl=hull_low(); print('robot hull bottom',round(hl,3))
def T(drop,pitch,roll,splay,turret,ty):
    r.set(R0); r.rot('body',X,pitch); r.rot('body',Y,roll); r.move('body',(0,0,drop)) if drop else None
    if splay is not None:
        for l in LEG:
            a,qa,qf=foot[l]; out=Vector((math.copysign(1,a.x),math.copysign(.55,a.y),0)).normalized(); t=a+out*splay*(1.15 if l in('front_L','back_R') else .85); t.z=a.z
            r.ik(l+'_upper_leg',l+'_lower_leg',l+'_ankle',t,Vector((out.x*.8,out.y*.4,1.0))); r.orient(l+'_ankle',qa); r.orient(l+'_foot',qf)
    r.rot('turret_head',Z,ty); ax=(r.b['barrel'].tail-r.h('barrel')); ax.z=0; ax=Z.cross(ax.normalized()); r.rot('turret_head',ax,turret); r.rot('barrel',ax,turret*.35); return r.get()
def settle(pitch,roll,splay,tu,ty,up):
    T(0,pitch,roll,None,0,0); z=hull_low(); return T(-z+.01+up,pitch,roll,splay,tu,ty)
kr=[(0,R0,'s',0),(4,T(.05,-4,2,0,-6,4),'out',0),(10,T(-.17,9,-3,.06,8,0),'s',0),(16,settle(12,-8,.22,18,-4,.10),'in',0),(20,settle(8,-13,.30,30,-14,.0),'in',0),(23,settle(6,-10,.30,20,-16,.045),'out',0),(27,settle(6,-13,.31,34,-20,0),'in',0),(34,settle(6,-13,.31,42,-24,0),'s',0),(40,settle(6,-13,.31,40,-24,0),'s',0)]
_low=r.low; r.low=lambda mesh=None:0.0                                                                    # the feet are placed by IK: no automatic lift
r.bake('Robot_Death',kr,'root',40,0.0)
# trot: the original walk covers only 0.19 m/s. Diagonal legs, 20 frames, stride made for the real 1.9 m/s, so the feet never slide
TN,DUTY=16,.54; STRIDE=1.9*(TN/24)*DUTY; reach=[]
def trot(f):
    u=(f%TN)/TN; r.set(R0); w=math.tau*u; r.rot('body',Y,2.2*math.sin(w)); r.rot('body',X,1.2*math.sin(2*w+.6)); r.move('body',(.018*math.sin(w),0,-.085+.020*math.cos(2*w+.9)))
    for l in LEG:
        a,qa,qf=foot[l]; ph=(u+(0 if l in('front_L','back_R') else .5))%1
        if ph<DUTY: y,z=-STRIDE*(.5-ph/DUTY),0.0; tilt=0
        else: q=(ph-DUTY)/(1-DUTY); e=smooth(q); y,z=-STRIDE*(e-.5),.17*math.sin(math.pi*q)**.8; tilt=10*math.sin(math.tau*q)
        t=a+Vector((-math.copysign(.05,a.x),y-math.copysign(.15,a.y),z)); reach.append((t-r.h(l+'_upper_leg')).length/((r.h(l+'_lower_leg')-r.h(l+'_upper_leg')).length+(r.h(l+'_ankle')-r.h(l+'_lower_leg')).length))
        r.ik(l+'_upper_leg',l+'_lower_leg',l+'_ankle',t,Vector((math.copysign(.5,a.x),math.copysign(.35,a.y),1.0))); r.orient(l+'_ankle',Quaternion(X,math.radians(tilt))@qa); r.orient(l+'_foot',Quaternion(X,math.radians(tilt))@qf)
    r.rot('turret_base',Y,-1.6*math.sin(w)); return r.get()
r.bake('Robot_Trot',[(f,trot(f),'lin',0) for f in range(TN+1)],'root',TN,0.0); r.low=_low; print('robot hull trot stride',round(STRIDE,2),'reach max',round(max(reach),3))

# ---------------------------------------------------------------- soldier: hit in the chest, knees buckle, falls flat on his back
p=Poser('Player_White_Rig','Player_White_Mesh','Idle_Aim'); w=bpy.data.objects['Weapon_Player']; mag=bpy.data.objects['Weapon_Player_Magazine']; muz=bpy.data.objects['Weapon_Player_Muzzle']
for x in(w,mag):                                                                                          # the rifle exactly as he holds it at frame 110
    if x.name not in sc.collection.objects: sc.collection.objects.link(x)
    x.hide_viewport=x.hide_render=False; x.hide_set(False)
    an={w:'Weapon_Run_Reload_Fire',mag:'Magazine_Run_Reload_Fire'}[x]; x.animation_data_create(); x.animation_data.action=bpy.data.actions[an]; x.animation_data.action_slot=bpy.data.actions[an].slots[0]
sc.frame_set(110); hold={x:x.matrix_basis.copy() for x in(w,mag)}
for x in(w,mag): x.animation_data.action=None; x.matrix_basis=hold[x]
P0=p.start; p.set(P0); hq=p.b['RightHand'].matrix.to_quaternion(); org=p.o.matrix_world.translation
fw=(muz.matrix_world.translation-org-p.h('RightHand')); fw.z*=.2; fw.normalize(); right=fw.cross(Z).normalized(); upv=right.cross(fw); fl,ul=hq.inverted()@fw,hq.inverted()@upv
print('rifle: hand->muzzle',tuple(round(v,2) for v in fw),'dist',round((muz.matrix_world.translation-org-p.h('RightHand')).length,2))
def gun(f,u):
    f=f.normalized(); u=(u-f*u.dot(f)).normalized(); A=Matrix((fl,ul,fl.cross(ul))).transposed(); B=Matrix((f,u,f.cross(u))).transposed(); return (B@A.inverted()).to_quaternion()
feet={k:(p.h(k+'Foot'),p.b[k+'Foot'].matrix.to_quaternion()) for k in('Left','Right')}
def plant(k,off,toe=0):
    a,q=feet[k]; p.ik(k+'UpLeg',k+'Leg',k+'Foot',a+Vector(off),Vector((.25 if k=='Left' else -.25,-1,.15))); p.orient(k+'Foot',Quaternion(X,math.radians(toe))@q)
def stage(back,drop,lean,chest,head,lf,rf,ltoe=0,rtoe=0,arms=None):
    p.set(P0); p.move('Hips',(0,back,-drop)); p.rot('Hips',X,-lean)
    for n in('Spine','Spine1','Spine2'): p.rot(n,X,-chest/3)
    for n in('Neck','Head'): p.rot(n,X,-head/2)
    plant('Left',lf,ltoe); plant('Right',rf,rtoe)
    if arms:
        lt,rt,gf,gu=arms; s=p.h('Hips'); p.ik('LeftArm','LeftForeArm','LeftHand',s+Vector(lt),Vector((.7,.3,-.5))); p.ik('RightArm','RightForeArm','RightHand',s+Vector(rt),Vector((-.7,.3,-.5))); p.orient('RightHand',gun(Vector(gf),Vector(gu)))
    return p.get()
def flat(lift_leg,lift_arm,chest,headup):
    p.rest(); q=Quaternion(X,math.radians(-90)); p.rot('Hips',X,-90); h=p.h('Hips'); p.move('Hips',(0,.62-h.y,.2-h.z))
    for n in('Spine','Spine1','Spine2'): p.rot(n,X,chest/3)
    p.rot('Neck',X,headup*.5); p.rot('Head',X,headup*.5); p.rot('Head',Y,16)
    p.rot('LeftUpLeg',Z,9); p.rot('RightUpLeg',Z,-15); p.rot('LeftUpLeg',X,-(24+lift_leg)); p.rot('LeftLeg',X,50+lift_leg); p.rot('RightUpLeg',X,-(3+lift_leg*.6)); p.rot('RightLeg',X,7+lift_leg*.8)
    for k,sx in(('Left',1),('Right',-1)): p.rot(k+'UpLeg',(p.h(k+'Leg')-p.h(k+'UpLeg')).normalized(),22*sx)
    s=p.h('LeftArm'); p.ik('LeftArm','LeftForeArm','LeftHand',Vector((s.x+.33,s.y-.20,.055+lift_arm)),Vector((1,.6,-.2))); p.rot('LeftHand',(p.b['LeftHand'].tail-p.h('LeftHand')).normalized(),70)
    s=p.h('RightArm'); p.ik('RightArm','RightForeArm','RightHand',Vector((s.x-.36,s.y-.17,.075+lift_arm)),Vector((-1,.7,-.1))); p.orient('RightHand',gun(Vector((-.42,-.9,.0)),Vector((-.9,.42,.12))))
    return p.get()
F=flat(0,0,0,4)
kh=[(0,P0,'s',0),
    (4,stage(.05,.04,7,20,14,(0,0,0),(0,0,0)),'out',0),
    (11,stage(.17,.20,14,16,-6,(0,-.02,0),(-.03,.16,0),0,0,((.34,-.34,.36),(-.24,-.26,.24),(-.25,-.9,.35),(0,.3,1))),'s',0),
    (18,stage(.40,.56,42,12,-20,(0,-.02,.02),(-.02,.10,0),-16,-8,((.52,-.12,.34),(-.42,-.20,.10),(-.55,-.75,.35),(-.5,.3,.8))),'in',0),
    (23,flat(20,.16,-6,-6),'in',0),(26,flat(9,.05,-3,10),'out',.012),(30,F,'s',0),(40,F,'s',0)]
p.bake('Death',kh,'Hips',40,0.0)

# ---------------------------------------------------------------- numbers + pictures
def report(P,act,extra=()):
    a=bpy.data.actions[act]; P.o.animation_data.action=a; P.o.animation_data.action_slot=a.slots[0]; e=int(a.frame_range[1]); org=P.o.matrix_world.translation
    for f in range(0,e+1,4):
        sc.frame_set(f); dg=bpy.context.evaluated_depsgraph_get(); ev=P.m.evaluated_get(dg); m=ev.to_mesh(); v=[ev.matrix_world@x.co-org for x in m.vertices]; ev.to_mesh_clear(); q=sum(v,Vector())/len(v)
        print('DEATH',act,f,'min',round(min(x.z for x in v),3),'max',round(max(x.z for x in v),2),'centre',tuple(round(x,2) for x in q),[round(P.low(x),3) for x in extra])
report(c,'Creature_Death'); report(r,'Robot_Death'); report(r,'Robot_Trot'); report(p,'Death',(w,mag))
if PREV:
    gr=bpy.data.objects['Preview_Ground']; gr.hide_viewport=False; gr.hide_set(False); (gr.name in sc.collection.objects) or sc.collection.objects.link(gr); cam=bpy.data.cameras.new('dc'); co=bpy.data.objects.new('dc',cam); sc.collection.objects.link(co); sc.camera=co; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE'; sh.show_shadows=True; sh.show_cavity=True; sc.render.resolution_x=sc.render.resolution_y=640; sc.render.image_settings.file_format='PNG'
    VIEWS=[(.5,-.55,.72),(-.5,.55,.72),(0.01,-.02,1)]
    if '--creature' in sys.argv:
        for o in bpy.data.objects: o.hide_render=o.name not in('Creature_Mesh','Preview_Ground')
        a=bpy.data.actions['Creature_Death']; c.o.animation_data.action=a; c.o.animation_data.action_slot=a.slots[0]
        for vi,V in enumerate(VIEWS):
            for i,f in enumerate((11,16,21,28,36)):
                sc.frame_set(f); t=c.o.matrix_world.translation+Vector((0,0,.3)); D=Vector(V).normalized(); co.location=t+D*4.4; co.rotation_euler=(-D).to_track_quat('-Z','Y').to_euler(); cam.angle=math.radians(32); sc.render.filepath=os.path.join(PREV,f'm_{vi}_{i}.png'); bpy.ops.render.render(write_still=True)
        sys.exit()
    for P,act,vis,dist,at in((c,'Creature_Death',[c.m],4.2,.3),(r,'Robot_Death',[r.m],6.4,.5),(r,'Robot_Trot',[r.m],6.4,.7),(p,'Death',[p.m,w,mag],4.6,.4)):
        keep=set(x.name for x in vis)|{'Preview_Ground'}
        for o in bpy.data.objects: o.hide_render=o.name not in keep
        a=bpy.data.actions[act]; e=a.frame_range[1]
        for i in range(5):
            sc.frame_set(int(round(((0,.2,.4,.6,.8) if 'Trot' in act else (0,.33,.5,.62,1))[i]*e))); t=P.o.matrix_world.translation+Vector((0,.25 if act=='Death' else 0,at)); D=Vector((.5,-.55,.72)).normalized(); co.location=t+D*dist; co.rotation_euler=(-D).to_track_quat('-Z','Y').to_euler(); cam.angle=math.radians(32); sc.render.filepath=os.path.join(PREV,f'n_{act}_{i}.png'); bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- export
def export(rig,objs,clips,file):
    o=bpy.data.objects[rig]; root=o.parent or o; keep=root.location.copy(); root.location=(0,0,0); upd()
    drop=[a for a in bpy.data.actions if a.name not in clips]; bk=[(a.name) for a in drop]
    for a in drop: bpy.data.actions.remove(a)
    bpy.ops.object.select_all(action='DESELECT')
    for x in[o]+[bpy.data.objects[n] for n in objs]: x.hide_viewport=False; x.hide_set(False); x.select_set(True)
    bpy.context.view_layer.objects.active=o; o.animation_data.action=None                       # stand in the rest pose, otherwise the file stores a wrong T-pose
    for b in o.pose.bones:
        b.matrix_basis=Matrix()
        for q in b.constraints: q.mute=True
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,file),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,use_armature_deform_only=False,armature_nodetype='NULL',mesh_smooth_type='FACE',use_mesh_modifiers=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.0,path_mode='STRIP')
if OUT!='-':
    tmp=os.path.join(bpy.app.tempdir,'d.blend'); bpy.ops.wm.save_as_mainfile(filepath=tmp,copy=True)
    for a in(('Creature_Rig',['Creature_Mesh'],['Creature_Run','Creature_Idle','Creature_Attack','Creature_Flinch','Creature_Death'],'Creature.fbx'),
             ('Robot_Rig',['Robot_Mesh'],['Idle','Walk_Cycle_InPlace','Robot_Trot','Turret_Scan_Stop','Robot_Fire','Robot_Death'],'Robot.fbx'),
             ('Player_White_Rig',[],['Idle_Aim','Walk_Aim','Walk_Back_Aim','Strafe_L_Aim','Strafe_R_Aim','Run_Aim','Reload','Fire_Recoil','Hit_React','Death','Grenade_Throw'],'Humanoid_Anims.fbx')):
        bpy.ops.wm.open_mainfile(filepath=tmp); sc=bpy.context.scene; export(*a); print('EXPORTED',a[3])
