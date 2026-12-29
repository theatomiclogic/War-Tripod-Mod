"""Three-legged walk as Fourier series of joint positions, so wheels rolled by the distance walked can replay it. Unity axes: x right, y up, z ahead."""
import numpy as np, json
P=__import__('os').path.dirname(__import__('os').path.dirname(__import__('os').path.abspath(__file__))).replace('\\','/')+'/'; J={k:np.array([v[0],v[2],v[1]]) for k,v in json.load(open(P+'export/rig.json'))['joints'].items()}
CYCLE=18.; H=4; N=240; t=np.arange(N)/N; A=np.stack([np.ones(N)]+[f(2*np.pi*h*t) for h in range(1,H+1) for f in(np.cos,np.sin)],-1)
def rot(v,ax,a): c,s=np.cos(a)[:,None],np.sin(a)[:,None]; return v*c+np.cross(ax,v)*s+ax*(v@ax)[:,None]*(1-c)
for name,duty,lift,drop,bob in[('walk',.70,4.2,3.5,.30),('run',.60,5.6,4.4,.45)]+[('crouch%d'%i,.70,4.2-1.4*i/6,3.5+9.3*i/6,.30-.1*i/6) for i in range(1,7)]:
    out=[]; stride=CYCLE*duty; hy=-drop+bob*np.cos(2*np.pi*(3*t+.1)); hc=np.zeros(1+2*H); hc[0]=-drop; hc[5]=bob*np.cos(.2*np.pi); hc[6]=-bob*np.sin(.2*np.pi); feet={}
    for s,ph in(('R',0),('B',1/3),('L',2/3)):
        u=(t+ph)%1; st=u<duty; v=np.clip((u-duty)/(1-duty),0,1); e=v**3*(v*(6*v-15)+10)
        ank=np.tile(J['foot_'+s],(N,1)); ank[:,2]+={"R":-3.5,"L":-3.2,"B":1.8}[s]+np.where(st,stride*(.5-u/duty),stride*(e-.5)); ank[:,1]+=np.where(st,0,lift*np.sin(np.pi*v)**1.6)
        pitch=np.where(st,0,np.radians(-9)*np.sin(np.pi*v)*np.cos(np.pi*v*.9)); p0=np.tile(J['thigh_'+s],(N,1)); p0[:,1]+=hy
        seg=[J[b+s]-J[a+s] for a,b in(('thigh_','knee_'),('knee_','shin_'),('shin_','foot_'))]; r0=J['foot_'+s]-J['thigh_'+s]; d=ank-p0; un=r0/np.linalg.norm(r0); bl=J['shin_'+s]-J['thigh_'+s]; bl=bl-un*(bl@un); bl/=np.linalg.norm(bl); ax=np.cross(bl,un)   # every leg folds along its own curve
        def end(b): return [rot(np.tile(g,(N,1)),ax,b*k) for g,k in zip(seg,(0,.55,1.55))]
        lo=np.full(N,-.5);hi=np.full(N,1.75); L=np.linalg.norm(d,axis=-1)
        for _ in range(50): m=(lo+hi)/2; g=np.linalg.norm(sum(end(m)),axis=-1)>L; lo=np.where(g,m,lo); hi=np.where(g,hi,m)
        q=end((lo+hi)/2); E=sum(q); e1=E/np.linalg.norm(E,axis=-1)[:,None]; d1=d/L[:,None]; cr=np.cross(e1,d1); co=(e1*d1).sum(-1)[:,None]; pos=p0.copy(); prev=p0.copy(); lens=[np.linalg.norm(g) for g in seg]
        turn=lambda x:x*co+np.cross(cr,x)+cr*(cr*x).sum(-1)[:,None]/(1+co)   # shortest turn from the folded leg to its target
        for g,l,n in zip(q,lens,('knee_','shin_','foot_')):
            pos=pos+turn(g); W=np.where(st,1.,.25); c=np.linalg.lstsq(A*W[:,None],pos*W[:,None],rcond=None)[0]; out.append(dict(n=n+s,x=c[:,0].tolist(),y=c[:,1].tolist(),z=c[:,2].tolist())); T=A@c; dirn=T-prev; prev=prev+dirn/np.linalg.norm(dirn,axis=-1)[:,None]*l
        c=np.linalg.lstsq(A,np.tan(pitch),rcond=None)[0]; out.append(dict(n='pitch_'+s,x=[0.]*9,y=c.tolist(),z=[0.]*9))
        err=prev-ank; w=np.abs(prev[st]-ank[st]); bend=(lo+hi)/2; print(f"{name} {s} ik miss {np.linalg.norm(pos-ank,axis=-1).max():.3f} | planted foot off: along {w[:,2].max():.2f}/{w[:,2].mean():.2f} m, height {w[:,1].max():.2f} m | lifted {prev[:,1].max()-J['foot_'+s][1]:.1f} m, bend {np.degrees([bend.min(),bend.max()]).round()}")
    json.dump(dict(cycle=CYCLE,H=H,l=out,hips=hc.tolist()),open(P+f'UnityProject/Assets/Tripod/Data/{name}.json','w'))
