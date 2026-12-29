"""the user's "Tripod 2005" model as it is, only tentacles added -> metres, facing +Y, own skeleton, own tentacles and baskets, clips, LODs, fbx. First version: rig_old.py"""
import bpy,os,math,json,sys,bmesh,time
T0=time.time(); tick=lambda n:print('TIME',n,round(time.time()-T0))
from mathutils import Vector as V, Matrix as M, Quaternion as Q
from mathutils.bvhtree import BVHTree
P=__import__('os').path.dirname(__import__('os').path.dirname(__import__('os').path.abspath(__file__))).replace('\\','/')+'/'; FPS=30
K=40/136.374; CX,CY,Z0=9.3,3.6,4.55
def N(p): return V(((p[1]-CY)*K,(CX-p[0])*K,(p[2]+Z0)*K))      # the file looks along -x; one scale for everything: shape, stance and colours stay as supplied
bpy.ops.wm.open_mainfile(filepath=P+'source/m3_import.blend'); sc=bpy.context.scene; sc.render.fps=FPS
verts=[];faces=[];uvs=[];mats=[];grp=[];nrm=[];mir=[];tone=[]
BN={}   # name -> (parent, head)
def B(n,p,h): BN[n]=(p,V(h))
rig0=next(o for o in bpy.data.objects if o.type=='ARMATURE'); PB={b.name.rsplit('_',1)[0]:N(rig0.matrix_world@b.head) for b in rig0.pose.bones}
B('root',None,(0,0,0)); B('hips','root',N((CX,CY,111.8))); B('head','hips',N((CX,CY,115.5)))
J={'R':[PB[n] for n in('l.pierna','l.pierna.004','l.pierna.009','l.pierna.018')],'L':[PB[n] for n in('r.pierna','r.pierna.004','r.pierna.009','r.pierna.018')],'B':[PB[n] for n in('l.pierna.022','l.pierna.026','l.pierna.034','l.pierna.040')]}
for s in 'RLB':
    for n,p,i in(('thigh','hips',0),('knee','thigh_'+s,1),('shin','knee_'+s,2),('foot','shin_'+s,3)): B(n+'_'+s,p,J[s][i])
step=lambda x,a,b:(lambda u:u*u*(3-2*u))(min(max((x-a)/(b-a),0),1))
TOE={}
for s,side,t in(('R','l.',('','.001')),('L','r.',('','.001')),('B','l.',('.013','.014'))):
    for k,n in enumerate(('dedo','dedo 2','dedo 3')): h=PB[side+n+t[0]]; o=h-J[s][3]; q=[v for v in PB if v.startswith(side+n+'.')]; end=PB[side+n+('.025' if s=='B' else '.012')]; B('toe_%s%d'%(s,k),'foot_'+s,h); TOE['toe_%s%d'%(s,k)]=V((end.x-h.x,end.y-h.y,0)).normalized()
rib=[]
for i,n in enumerate(('l.detalle','l.detalle.003','l.detalle.006','r.detalle','r.detalle.003','r.detalle.006')): B('rib_%d'%i,'hips',PB[n]); rib.append('rib_%d'%i)
for s,n in(('R','l.head rais'),('L','r.head rais')): B('gun_'+s,'head',PB[n])
whip=[]
def weight(part,p,gw):
    """the file's own weights, gathered onto the game skeleton"""
    leg={'16':'R','17':'R','19':'L','20':'L','14':'B','22':'B','23':'B'}.get(part); w={}
    if leg:
        toe=0
        for n,x in gw.items():
            if 'dedo' in n: b=n[2:].split('.')[0]; k={'dedo':0,'dedo 2':1,'dedo 3':2}[b]; w['toe_%s%d'%(leg,k)]=w.get('toe_%s%d'%(leg,k),0)+x; toe+=x
        z=p.z; q=max(0,1-toe); j=J[leg]; a=step(z,j[1].z-1.2,j[1].z+1.2); b=step(z,j[2].z-3.2,j[2].z+3.2); c=step(z,j[3].z-.8,j[3].z+.8)
        for n,x in(('thigh_',a),('knee_',(1-a)*b),('shin_',(1-a)*(1-b)*c),('foot_',(1-a)*(1-b)*(1-c))): w[n+leg]=q*x
        return w
    for n,x in gw.items():
        if 'head rais' in n: t={'gun_'+('R' if n[0]=='l' else 'L'):1}
        elif 'detalle' in n: i=int(n.split('.')[2]) if n.count('.')>1 else 0; t={'rib_%d'%((0 if n[0]=='l' else 3)+i//3):1}
        elif n.startswith('cabeza'): t={'head':1}
        elif n.startswith('cuello'): u=step(p.z,N((0,0,114.6)).z,N((0,0,118.6)).z); t={'head':u,'hips':1-u}
        else: t={'hips':1}
        for k,y in t.items(): w[k]=w.get(k,0)+x*y
    m=sum(w.values()) or 1; return {k:x/m for k,x in w.items()}
# ---- the supplied mesh, every triangle of it; tone = material number of the file
dg=bpy.context.evaluated_depsgraph_get(); tips={'R':[],'L':[]}; raw=0; R3=M(((0,1,0),(-1,0,0),(0,0,1))); dup=0
for o in [o for o in bpy.data.objects if o.type=='MESH' and o.vertex_groups]:
    part=o.name[7:]; e=o.evaluated_get(dg); m=e.data; W=e.matrix_world; WN=R3@W.to_3x3().inverted().transposed(); names={g.index:g.name.rsplit('_',1)[0] for g in o.vertex_groups}; at={}; vi=[]; tn=int(o.data.materials[0].name.split('_')[1]); seen=set()
    def new(v,p):
        verts.append(p); gw={}
        for g in o.data.vertices[v.index].groups:
            if g.weight>.001: gw[names[g.group]]=gw.get(names[g.group],0)+g.weight
        grp.append({a:x for a,x in weight(part,p,gw).items() if x>.004}); return len(verts)-1
    for v in m.vertices:
        p=N(W@v.co); k=tuple(round(c*2000) for c in p)
        if k not in at: at[k]=new(v,p)
        vi.append(at[k])
        if part=='10': tips['R' if p.x>0 else 'L'].append(p)
    cn0=[(WN@V(c.vector)).normalized() for c in m.corner_normals]; raw+=len(m.polygons)
    for f in m.polygons:
        ids=[vi[i] for i in f.vertices]
        if len(set(ids))<3: dup+=1; continue
        if frozenset(ids) in seen: ids=[new(m.vertices[i],verts[k].copy()) for i,k in zip(f.vertices,ids)]
        seen.add(frozenset(ids)); faces.append(ids); nrm.append([cn0[l] for l in f.loop_indices]); mats.append(0); mir.append(0); tone.append(tn)
# the file relies on being drawn from both sides: turn every island of faces outward (seen from more directions = outside), give open sheets a back; no point moves
import random; random.seed(3); bm=bmesh.new(); BV=[bm.verts.new(v) for v in verts]; lay=bm.faces.layers.int.new('tone'); lost=0
for f,t in zip(faces,tone):
    k=frozenset(f)
    try: bm.faces.new([BV[i] for i in f])[lay]=t
    except ValueError: lost+=1                          # the same triangle twice
bm.faces.ensure_lookup_table(); bm.verts.index_update(); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.faces.index_update(); bm.normal_update(); tree=BVHTree.FromBMesh(bm); DIR=[V((random.gauss(0,1),random.gauss(0,1),random.gauss(0,1))).normalized() for _ in range(26)]
def seen_from(f,sg):
    n=f.normal*sg; c=f.calc_center_median()+n*.004; D=[d if d.dot(n)>0 else -d for d in DIR]; return sum(1 for d in D if tree.ray_cast(c,d,80)[0] is None)/len(D)
todo=set(bm.faces); flip=[]; back=[]; isl=0
while todo:
    st=[todo.pop()]; I=[st[0]]
    while st:
        for e in st.pop().edges:
            if len(e.link_faces)==2:
                for g in e.link_faces:
                    if g in todo: todo.discard(g); st.append(g); I.append(g)
    isl+=1; q=random.sample(I,min(24,len(I))); a=sum(seen_from(f,1)*f.calc_area() for f in q); b=sum(seen_from(f,-1)*f.calc_area() for f in q); w=sum(f.calc_area() for f in q) or 1
    if b>a: flip+=I
    if min(a,b)/w>.06 and any(len(e.link_faces)==1 for f in I for e in f.edges): back+=I
fl=set(flip); faces=[]; tone=[]; nrm=[]; mats=[]; mir=[]; copy={}
for f in bm.faces: ids=[v.index for v in f.verts]; faces.append(ids[::-1] if f in fl else ids); tone.append(f[lay])
for f in back:
    ids=[]
    for v in f.verts:
        if v.index not in copy: copy[v.index]=len(verts); verts.append(verts[v.index].copy()); grp.append(dict(grp[v.index]))
        ids.append(copy[v.index])
    faces.append(ids if f in fl else ids[::-1]); tone.append(f[lay])
print('NEW BODY file triangles',raw,'without area',dup,'twice',lost,'| islands',isl,'faces turned',len(flip),'backs added',len(back)); bm.free()
TIP={s:[sum(p[i] for p in L)/len(L) for i in range(3)] for s,L in tips.items()}
for s in TIP: TIP[s][1]=max(p.y for p in tips[s])-.12; print('TIP',s,[round(q,2) for q in TIP[s]])
sys.path.insert(0,P+'tools'); import meshfix
keep=meshfix.clean(verts,[tuple(f) for f in faces],grp); used=sorted({v for i in keep for v in faces[i]}); new_at={v:i for i,v in enumerate(used)}; tone=[tone[i] for i in keep]; faces=[[new_at[v] for v in faces[i]] for i in keep]; verts=[verts[v] for v in used]; grp=[grp[v] for v in used]
tick('parts')
body_tree=BVHTree.FromPolygons(verts,faces)
print('NEW BODY size',[round(f(v[i] for v in verts),2) for i in range(3) for f in(min,max)],'height',max(v.z for v in verts).__round__(2))
def under(x,y,d=0): h=body_tree.ray_cast(V((x,y,20)),V((0,0,1))); return h[0].z if h[0] and h[0].z<35 else d
# ---- own parts: tubes with rings
def tube(pts,rad,n,bones,cap=True,u=(.06,.84),v0=.425,v1=.475):
    b=len(verts); d=[(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized() for i in range(len(pts))]; x=d[0].orthogonal().normalized()
    for i,p in enumerate(pts):
        x=(x-d[i]*x.dot(d[i])).normalized(); y=d[i].cross(x)
        for k in range(n): a=2*math.pi*k/n; verts.append(p+(x*math.cos(a)+y*math.sin(a))*rad[i]); grp.append(bones[i])
    for i in range(len(pts)-1):
        for k in range(n):
            q=(k+1)%n; faces.append([b+i*n+k,b+i*n+q,b+i*n+n+q,b+i*n+n+k]); f=lambda i,k:(u[0]+(u[1]-u[0])*i/(len(pts)-1),v0+(v1-v0)*abs(2*k/n-1)); uvs.append([f(i,k),f(i,k+1),f(i+1,k+1),f(i+1,k)]); mats.append(1)
    if cap:
        for r,fl in((0,1),(len(pts)-1,0)): L=[b+r*n+k for k in range(n)]; faces.append(L[::-1] if fl else L); uvs.append([(.3,.45)]*n); mats.append(1)
SEG=9; TL=20.5; TEN=[]
for i,(x,y) in enumerate(((.75,.95),(-.75,.95),(.85,-1.6),(-.85,-1.6))):
    r=V((x,y,under(x,y,33.8)+.35)); print('TEN',i,tuple(round(c,2) for c in r)); ln=TL*(1 if i<2 else .82)/SEG; names=['ten%d_%d'%(i,k) for k in range(SEG)]; TEN.append(names)
    for k,n in enumerate(names): B(n,'hips' if k==0 else names[k-1],r-V((0,0,ln*k)))
    pts=[];rad=[];bs=[]
    for k in range(SEG*2+1):
        f=k/2; pts.append(r-V((0,0,ln*f))); rad.append((.25-.17*f/SEG)*(1.14 if k%2==0 else .92)); a=min(int(f),SEG-1); bs.append({names[a]:.5,names[a-1]:.5} if k%2==0 and 0<a and f<SEG else {names[a]:1})
    tube(pts,rad,8,bs)
    e=pts[-1]                                            # three blunt grippers
    for c in range(3): a=2*math.pi*c/3+.4; o=V((math.cos(a),math.sin(a),0)); tube([e+o*.04,e+o*.36-V((0,0,.45)),e+o*.1-V((0,0,1.15))],[.08,.09,.025],4,[{names[-1]:1}]*3,cap=False)
CAGE={}
for s,x in(('R',1.75),('L',-1.75)): B('cage_'+s,'hips',(x,-3.2,33.6)); CAGE[s]=V((x,-3.2,32.6))      # nothing to see: a grabbed player is carried here, right under the body
# ---- objects
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
tone+=[21]*(len(faces)-len(tone)); CELL={0:0,1:0,13:0,14:0,15:0,17:0,19:0,21:0,23:0,2:1,3:1,4:1,5:1,7:1,8:1,12:1,22:1,11:2,16:2,18:2,20:2,6:3,9:4,10:5,24:6}   # colour patches, see textures.py; tentacles = colour of the legs
uvs=[[(CELL[t]/8+.0625,.5)]*len(f) for f,t in zip(faces,tone)]; mats=[0]*len(faces)
me=bpy.data.meshes.new('WarTripod'); me.from_pydata(verts,[],faces); L=me.uv_layers.new(name='UVMap'); k=0
for f,u in zip(me.polygons,uvs):
    f.use_smooth=True; f.material_index=mats[f.index]
    for l,q in zip(f.loop_indices,u): L.data[l].uv=q
for n in('Top',): m=bpy.data.materials.new(n); me.materials.append(m)
ob=bpy.data.objects.new('Model_0',me); sc.collection.objects.link(ob); me.set_sharp_from_angle(angle=math.radians(40)); cn=[V(c.vector) for c in me.corner_normals]
for f in me.polygons:
    if f.index<len(nrm):
        for l,q in zip(f.loop_indices,nrm[f.index]): cn[l]=q
me.normals_split_custom_set([tuple(c) for c in cn])
for n,L in(('mir',mir),('tone',tone)): at=me.attributes.new(n,'INT','FACE'); at.data.foreach_set('value',L+[0]*(len(me.polygons)-len(L)))

for n in BN: ob.vertex_groups.new(name=n)
for i,w in enumerate(grp):
    for n,x in w.items(): ob.vertex_groups[n].add([i],x,'REPLACE')
ar=bpy.data.armatures.new('Skeleton'); rg=bpy.data.objects.new('Skeleton',ar); sc.collection.objects.link(rg); bpy.context.view_layer.objects.active=rg; bpy.ops.object.mode_set(mode='EDIT')
for n,(p,h) in BN.items(): b=ar.edit_bones.new(n); b.head=h; b.tail=h+V((0,.8,0)); b.roll=0; b.parent=ar.edit_bones[p] if p else None
bpy.ops.object.mode_set(mode='OBJECT'); ob.parent=rg; ob.modifiers.new('a','ARMATURE').object=rg
for b in rg.pose.bones: b.rotation_mode='QUATERNION'
print('TOTAL tris',sum(len(f)-2 for f in faces),'bones',len(BN),'height',max(v.z for v in verts).__round__(2),'lowest',min(v.z for v in verts).__round__(2))
tick('mesh')
# ---- posing: every rotation is given about the axes of the machine (x right, y ahead, z up)
H={n:h for n,(p,h) in BN.items()}; ORDER=list(BN); X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1)); rot=lambda a,d:Q(a,math.radians(d))
ANK={s:H['foot_'+s].copy() for s in 'RLB'}; OUT={s:V((ANK[s].x-H['hips'].x,ANK[s].y-H['hips'].y,0)).normalized() for s in 'RLB'}
BAX={}
for s in 'RLB': h=[H[n+'_'+s] for n in('thigh','knee','shin','foot')]; u=(h[3]-h[0]).normalized(); d=h[2]-h[0]; d=(d-u*d.dot(u)).normalized(); BAX[s]=d.cross(u); print('LEG',s,'curve side',[round(x,2) for x in d],'lengths',[round((h[i+1]-h[i]).length,1) for i in range(3)])
def ik(s,hipM,target,fold=0.):
    """hip, upper knee, lower knee -> ankle target; every leg folds further along the curve it already has"""
    h=[H[n+'_'+s] for n in('thigh','knee','shin','foot')]; p0=hipM@h[0]; seg=[h[i+1]-h[i] for i in range(3)]; q0=hipM.to_quaternion(); d=target-p0; ax=BAX[s]
    def end(b): a=[Q(ax,b*k) for k in(0,.55,1.55)]; return a,sum((q@v for q,v in zip(a,seg)),V())
    lo,hi=-.5,1.75
    for _ in range(40):
        m=(lo+hi)/2
        if end(m)[1].length>d.length: lo=m
        else: hi=m
    a,e=end((lo+hi)/2); R=(q0@e).rotation_difference(d)@q0; return [R@x for x in a],(d.length-e.length)
def pose(P_,feet,extra={},footrot={}):
    """P_: (hip offset, hip quaternion); feet: world ankle positions; extra: bone -> quaternion or (quaternion, offset)"""
    W={}; off=P_[0]; 
    for n in ORDER:
        p,h=BN[n]; pm=W[p] if p else M.Identity(4); loc=pm@h; q=pm.to_quaternion(); e=extra.get(n)
        if n=='hips': loc=h+off; q=P_[1].copy()
        if e is not None:
            r,o=e if isinstance(e,tuple) else (e,None); q=q@r
            if o: loc=loc+pm.to_quaternion()@o
        if n[:-2] in('thigh','knee','shin','foot') and feet:
            s=n[-1]
            if n[:5]=='thigh': LEGQ[s],err=ik(s,W['hips'],feet[s]); WORST[0]=max(WORST[0],abs(err) if feet[s].z<ANK[s].z+.05 and off.z>-20 else 0)
            q=LEGQ[s][('thigh','knee','shin').index(n[:-2])] if n[:4]!='foot' else footrot.get(s,Q())
        W[n]=M.Translation(loc)@q.to_matrix().to_4x4()@M.Translation(-h)
    for n in ORDER:
        p=BN[n][0]; R=M.Translation(H[n]); b=(((W[p] if p else M.Identity(4))@R).inverted()@W[n]@R); pb=rg.pose.bones[n]; l,q,_=b.decompose()
        # rest bone axes equal the machine axes, so the basis is the local change itself
        pb.location=l; pq=LAST.get(n); q.negate() if pq is not None and pq.dot(q)<0 else None; LAST[n]=q.copy(); pb.rotation_quaternion=q
LEGQ={};LAST={};WORST=[0.]
sm=lambda t,a,b:(lambda u:u*u*(3-2*u))(min(max((t-a)/(b-a),0),1)); mix=lambda a,b,u:a+(b-a)*u
def tens(t,curl,sway=1.,reach=None):
    """curl 1 = rolled up under the hull, 0 = hanging; reach (i,u) = that tentacle strikes ahead"""
    e={}
    for i,N in enumerate(TEN):
        out=V((-1 if i%2==0 else 1,1.1 if i<2 else -.9,0)).normalized(); ax=Z.cross(out)
        for k,n in enumerate(N):
            c=(38+k*3.5)*curl; w=sway*(1-curl)*(3+k*1.1); q=rot(ax,-c if k else -70*curl)@rot(X,w*math.sin(t*2*math.pi*1+i*1.9-k*.55))@rot(Y,w*.8*math.sin(t*2*math.pi*2+i*2.7-k*.5))
            if reach and reach[0]==i: u=reach[1]; q=q.slerp(rot(X,(24,14,9,6,3,-2,-6,-10,-14)[k]*1.0),u)
            e[n]=q
    for i,n in enumerate(whip): e[n]=rot(X,50*curl+(1-curl)*sway*3.2*math.sin(t*2*math.pi+i*1.3))@rot(Y,sway*2.6*math.sin(t*2*math.pi*2+i*2.1))
    return e
def toes(s,a): return {n:rot(Z.cross(o),a) for n,o in TOE.items() if n[4]==s}
DROP=0.; CLIPS={}
def clip(name,n,fn,loop=False):
    a=bpy.data.actions.new(name); rg.animation_data_create(); rg.animation_data.action=a; LAST.clear(); WORST[0]=0
    for f in range(0,n+1,1 if n<=60 else 2):
        fn(f/n)
        for b in rg.pose.bones:
            b.keyframe_insert('rotation_quaternion',frame=f)
            if b.name in('hips','root') : b.keyframe_insert('location',frame=f)
    a.use_fake_user=True; CLIPS[name]=(n,loop); print('CLIP',name,n,'leg reach miss %.2f m'%WORST[0])
BIAS={'R':-3.5,'L':-3.2,'B':1.8}; FEET=lambda:{s:ANK[s].copy() for s in 'RLB'}; TAU=2*math.pi; S=lambda x:math.sin(x*TAU); C=lambda x:math.cos(x*TAU)
def cages(t,a=1.): return {'cage_R':rot(X,3*a*S(t))@rot(Y,2*a*C(t)),'cage_L':rot(X,3*a*S(t+.2))@rot(Y,2*a*C(t+.3))}
def idle(t): pose((V((.25*S(t),.15*S(2*t),-DROP+.25*C(t))),rot(X,.6*S(t))),FEET(),{'head':rot(Z,7*S(t))@rot(X,1.5*C(t)),**tens(t,.0),**cages(t),'gun_R':rot(X,2*S(2*t)),'gun_L':rot(X,2*C(2*t))})
def gait(t,stride,lift,duty,bob,lean):
    f={};fr={};tc={}
    for s,ph in(('R',0),('B',1/3),('L',2/3)):
        u=(t+ph)%1
        if u<duty: y=stride*(.5-u/duty); z=0; r=0
        else: v=(u-duty)/(1-duty); e=v*v*v*(v*(6*v-15)+10); y=stride*(e-.5); z=lift*math.sin(math.pi*v)**1.3; r=-9*math.sin(math.pi*v)*math.cos(math.pi*v*.9)
        tc.update(toes(s,0 if u<duty else 20*math.sin(math.pi*v)))
        f[s]=ANK[s]+V((0,y+BIAS[s],z)); fr[s]=rot(X,r)
    side=sum((f[s].z*ANK[s].x) for s in 'RL')/ (lift*8)
    pose((V((-.55*side,0,-3.4+bob*C(3*t+.1))),rot(X,-lean+1.2*S(3*t))@rot(Y,1.6*side)),f,{'head':rot(X,lean*.6-1.*S(3*t-.1))@rot(Z,2.5*S(t)),**tens(t,.12,1.6),**cages(t,2.6),**tc},fr)
def fire(t):
    a=sm(t,0,.22)-sm(t,.78,1); k=.0 if t<.28 or t>.8 else math.sin(t*90)*.35
    pose((V((0,-.5*a,-DROP-.5*a)),rot(X,-2.5*a)),FEET(),{'head':rot(X,-9*a+k)@rot(Z,5*a*S(t)),'gun_R':rot(X,9*a)@rot(Z,-3*a),'gun_L':rot(X,7*a)@rot(Z,3*a),**{n:rot(X,14*a) for n in rib},**tens(t,.25*a),**cages(t)})
def grab(t):
    a=sm(t,.05,.35)-sm(t,.55,.95); pose((V((0,1.2*a,-DROP-5.5*a)),rot(X,-9*a)),FEET(),{'head':rot(X,-7*a),**{n:rot(X,26*a) for n in rib},**tens(t,0,1,(0,a)),**cages(t,2)})
def horn(t):
    a=sm(t,0,.2)-sm(t,.8,1); pose((V((0,-.6*a,-DROP+.15*a)),rot(X,6*a)),FEET(),{'head':rot(X,13*a+.5*a*S(t*9)),'gun_R':rot(Z,-9*a),'gun_L':rot(Z,9*a),**{n:rot(X,20*a) for n in rib},**tens(t,.0,1.5),**cages(t,1.5)})
def rise(t):
    # own staging: the hull breaks the surface slowly turning, then the legs climb out one by one and heave it up
    up=sm(t,.10,.42)*13.5+sm(t,.62,.93)*(H['hips'].z-DROP-13.5+15.5)-0; z=-15.5+up; yaw=-60*(1-sm(t,.10,.55)); f={};fr={};tc={}; Rz=rot(Z,yaw)
    for s,a in(('R',.34),('L',.42),('B',.50)):
        u=sm(t,a,a+.17); tuck=Rz@(OUT[s]*5.5)+V((0,0,z-6.5)); q=tuck.lerp(ANK[s],u)+V((0,0,13*math.sin(math.pi*u)))+OUT[s]*(3.5*math.sin(math.pi*u)); f[s]=q; fr[s]=rot(X,0); tc.update(toes(s,26*(1-sm(t,a+.10,a+.17))))
    c=1-sm(t,.80,.98); shake=.12*(1-sm(t,.5,.7)); pose((V((shake*S(t*31),shake*S(t*27),z-H['hips'].z)),Rz@rot(X,9*math.sin(math.pi*sm(t,.1,.6)))),f,{'head':rot(X,-12*(1-sm(t,.86,.99))),'gun_R':rot(X,-28*c),'gun_L':rot(X,-28*c),**tens(t*3,c),**cages(t*4,1.2),**tc},fr)
DEADT=8.; IMPACT=5.2; LMAX={s:sum((H[b+'_'+s]-H[a+'_'+s]).length for a,b in(('thigh','knee'),('knee','shin'),('shin','foot')))*.985 for s in 'RLB'}; GR={}
def dead(t):
    # hit, two staggering steps, the front legs give way, then it goes over forwards with its feet dragging behind and slides to a stop
    T=t*DEADT; u=min(max((T-2.5)/(IMPACT-2.5),0),1); v=sm(T,IMPACT,IMPACT+1.6); jolt=sm(T,0,.18)*(1-sm(T,.3,1.0)); st=sm(T,.4,.9)*(1-sm(T,2.5,3.2)); hop=math.sin(math.pi*min(max((T-IMPACT)/.75,0),1))
    if t==0: GR.clear(); GR.update({s:V((ANK[s].x,ANK[s].y,0)) for s in 'RLB'})
    y=-1.6*jolt+3.4*sm(T,.7,2.3)+31*u**1.7+3.4*(1-(1-v)**2); x=st*2.3*math.sin((T-.4)*2.6)+2.2*u; z=-1.1*jolt-1.6*st*(.6+.4*math.sin(T*4.1))-(H['hips'].z-3.7)*u**2.1+1.5*hop
    pitch=7*jolt-6*st-34*u**1.5*(1-.72*sm(T,IMPACT-.12,IMPACT+.3)); roll=st*5*math.sin((T-.4)*2.6+.5)+9*u+5*v; hq=rot(Z,-7*u)@rot(X,pitch)@rot(Y,roll); off=V((x,y,z)); f={};fr={}
    for s,(a0,a1,dy,dx) in {'L':(.75,1.35,5.2,-1),'R':(1.6,2.15,4.6,1),'B':(2.15,2.6,2.2,0)}.items():
        k=sm(T,a0,a1); up=3.2*math.sin(math.pi*min(max((T-a0)/(a1-a0),0),1)); g=GR[s]; base=V((ANK[s].x+dx*k,ANK[s].y+dy*k,0)); g.x=base.x; g.y=max(g.y,base.y)
        tip=(82*u**1.5 if s!='B' else 84*u**1.25); h=M.Translation(H['hips']+off)@hq.to_matrix().to_4x4()@H_IN@H['thigh_'+s]
        for _ in range(400):
            r=rot(X,-tip)@rot(Y,(6 if s=='R' else -6 if s=='L' else 0)*u); q=V((g.x,g.y,up+.6*u))+r@V((0,0,ANK[s].z))
            if (q-h).length<=LMAX[s]: break
            g.y+=.05*(1 if h.y>q.y else -1); g.x+=.012*(1 if h.x>q.x else -1)
        else: print('DEAD reach',round(T,2),s,(q-h).length-LMAX[s])
        f[s]=q; fr[s]=r
    e={}; root=H['hips'].z+z-.6
    for i,N in enumerate(TEN):
        L=TL*(1 if i<2 else .82); c=min(math.cos(math.radians(6+30*sm(T,2.5,4.6))),max(.02,(root-.5)/L)); w=V(((-1 if i%2 else 1)*(.9 if i<2 else .45),-1,0)).normalized()*math.sqrt(1-c*c); d=w+V((0,0,-c)); q0=V((0,0,-1)).rotation_difference(d); whipk=math.exp(-max(T-IMPACT,0)*2.2)*(T>IMPACT-.3); lie=sm(T,4.2,IMPACT+.3)
        for k,n in enumerate(N): e[n]=(hq.inverted()@q0) if k==0 else rot(Z,lie*(9 if (i+k//3)%2 else -8))@rot(X,(1-lie)*(3+k)*math.sin(T*3.1+i*1.7-k*.5)+whipk*7*math.sin(T*17-k*.9+i))
    for i,n in enumerate(whip): e[n]=rot(X,14*u*math.sin(T*6+i))
    pose((off,hq),f,{'head':rot(X,-7*st+9*jolt-6*u-5*hop)@rot(Z,10*st*math.sin(T*3.3)+9*v),'gun_R':rot(X,8*jolt-20*st*.6+16*u-10*v),'gun_L':rot(X,-14*st+20*u-16*v)@rot(Z,6*v),**e,**cages(t*5,2*(1-u))},fr)
H_IN=M.Translation(-H['hips'])
clip('Idle',150,idle,True); clip('Walk',84,lambda t:gait(t,11,4.2,.70,.35,2),True); clip('Run',54,lambda t:gait(t,15,5.5,.66,.55,5),True); clip('Fire',96,fire); clip('Grab',84,grab); clip('Horn',120,horn); clip('Rise',330,rise); clip('Dead',240,dead)
tick('clips')
json.dump(dict(tips=TIP,clips=CLIPS,joints={n:[round(c,3) for c in h] for n,h in H.items()},cages={s:[round(c,3) for c in v] for s,v in CAGE.items()},stride=dict(Walk=[11,.70,84],Run=[15,.66,54])),open(P+'export/rig.json','w'),indent=1)
bpy.ops.wm.save_as_mainfile(filepath=P+'source/WarTripod_Rig.blend')
# ---- pose sheet
sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; me.materials[0].diffuse_color=(.42,.44,.48,1); sc.render.resolution_x=480; sc.render.resolution_y=480; sc.world=bpy.data.worlds.new('w2'); sc.world.color=(.3,.33,.37)
g=bpy.data.meshes.new('ground'); g.from_pydata([(-60,-60,0),(60,-60,0),(60,60,0),(-60,60,0)],[],[(0,1,2,3)]); go=bpy.data.objects.new('ground',g); sc.collection.objects.link(go); gm=bpy.data.materials.new('g'); gm.diffuse_color=(.25,.33,.22,1); g.materials.append(gm)
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.clip_end=500; cam.data.lens=40
def shot(n,act,fr,pos,at):
    rg.animation_data.action=bpy.data.actions[act]; sc.frame_set(fr); cam.location=pos; cam.rotation_euler=(V(at)-V(pos)).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=P+'renders/pose/%s.png'%n; bpy.ops.render.render(write_still=True)
q=(42,46,24); a=(0,0,19)
ONLY=os.environ.get('SHOTS'); shot0=shot
def shot(n,*a): shot0(n,*a) if not ONLY or n in ONLY.split(',') else None
for n,ac,fr in(('00','Idle',0),('01','Walk',0),('02','Walk',28),('03','Walk',56),('04','Run',18),('05','Fire',30),('06','Grab',38),('07','Horn',60),('08','Rise',70),('09','Rise',130),('10','Rise',165),('11','Rise',200),('12','Rise',250),('13','Rise',330),('14','Dead',30),('15','Dead',66),('20','Dead',100),('21','Dead',126),('22','Dead',142),('23','Dead',154),('24','Dead',170),('25','Dead',240)): shot(n,ac,48 if ac=='Fire' else fr,(74,22,20) if ac=='Dead' else q,(0,20,14) if ac=='Dead' else a)
shot('16','Idle',0,(14,20,24),(0,0,31)); shot('17','Idle',0,(-14,-19,26),(0,0,30)); shot('18','Idle',0,(5,9,18),(0,0,33)); shot('19','Fire',48,(16,19,33),(0,3,33))
tick('pictures')
# ---- export: distance versions and one fbx with every clip; mesh and skeleton side by side, as the game's animals need them
bpy.data.objects.remove(go); bpy.data.objects.remove(cam); rg.animation_data.action=bpy.data.actions['Idle']; sc.frame_set(0)
objs=[ob]
for i,q in((1,.36),(2,.16)):
    o=ob.copy(); o.data=ob.data.copy(); o.data.attributes.remove(o.data.attributes['custom_normal']); o.name='Model_%d'%i; sc.collection.objects.link(o); g=o.vertex_groups.new(name='thin'); g.add([v.index for v in o.data.vertices if not any(o.vertex_groups[w.group].name[:3]=='toe' for w in v.groups)],1,'REPLACE'); d=o.modifiers.new('d','DECIMATE'); d.ratio=q; d.vertex_group='thin'; d.vertex_group_factor=.03; bpy.context.view_layer.objects.active=o
    while o.modifiers[0].name!='d': bpy.ops.object.modifier_move_up(modifier='d')
    bpy.ops.object.modifier_apply(modifier='d'); objs.append(o); o.vertex_groups.remove(o.vertex_groups['thin']); o.data.calc_loop_triangles(); print('LOD',i,len(o.data.loop_triangles)); x=o.modifiers.new('n','DATA_TRANSFER'); x.object=ob; x.use_loop_data=True; x.data_types_loops={'CUSTOM_NORMAL'}; x.loop_mapping='POLYINTERP_NEAREST'
    while o.modifiers[0].name!='n': bpy.ops.object.modifier_move_up(modifier='n')
    ob.modifiers['a'].show_viewport=False; bpy.ops.object.modifier_apply(modifier='n'); ob.modifiers['a'].show_viewport=True; o.modifiers['a'].show_viewport=False; meshfix.lod_normals(o); o.modifiers['a'].show_viewport=True
bpy.ops.object.select_all(action='DESELECT')
for o in objs: o.parent=None; o.matrix_world=M.Identity(4); o.select_set(True)
rg.select_set(True); bpy.context.view_layer.objects.active=rg
bpy.ops.export_scene.fbx(filepath=P+'export/WarTripod.fbx',use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,primary_bone_axis='Y',secondary_bone_axis='X',bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=.2,mesh_smooth_type='OFF',use_mesh_modifiers=False)
tick('export'); print('EXPORT ok')
