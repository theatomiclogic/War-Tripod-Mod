"""Two layers of the same surface flicker through each other. The supplied model has many, above all in the feet: take away every face that lies hidden under another one, lift what still touches."""
import collections
from mathutils import Vector
V=Vector
from mathutils.bvhtree import BVHTree
BARY=[(1/3,1/3,1/3),(.9,.05,.05),(.05,.9,.05),(.05,.05,.9),(.5,.45,.05),(.05,.5,.45),(.45,.05,.5),(.6,.2,.2),(.2,.6,.2),(.2,.2,.6)]
def setup(verts,tris):
    N=[];A=[]
    for a,b,c in tris: n=(verts[b]-verts[a]).cross(verts[c]-verts[a]); l=n.length; A.append(l/2); N.append(n/l if l>1e-9 else V((0,0,0)))
    return N,A,BVHTree.FromPolygons(verts,tris)
def like(a,b): return sum(abs(a.get(k,0)-b.get(k,0)) for k in set(a)|set(b))<.35
def covers(i,p,n,verts,tris,N,tree,grp,dead,below,above):
    """the nearest live face that looks the same way and lies from `below` under to `above` over the point"""
    o=p-n*below; left=below+above; d0=-below
    for _ in range(12):
        loc,_n,j,d=tree.ray_cast(o,n,left)
        if j is None: return None
        d0+=d
        if j!=i and not dead[j] and N[j].dot(n)>.55 and like(grp[tris[i][0]],grp[tris[j][0]]): return j,d0
        o=loc+n*2e-5; left-=d+2e-5; d0+=2e-5
    return None
def measure(verts,tris,grp,gap=.004):
    N,A,tree=setup(verts,tris); dead=bytearray(len(tris)); bad=collections.Counter(); hits={}
    for i,t in enumerate(tris):
        if A[i]<1e-7: continue
        k=0; h=[]
        for b in BARY[:4]:
            p=verts[t[0]]*b[0]+verts[t[1]]*b[1]+verts[t[2]]*b[2]; c=covers(i,p,N[i],verts,tris,N,tree,grp,dead,gap,gap)
            if c: k+=1; h.append(c)
        if k: g=grp[t[0]]; bad[max(g,key=g.get).split('_')[0]]+=A[i]*k/4; hits[i]=h
    return bad,hits,A,N
def islands(nv,tris):
    P=list(range(nv))
    def f(x):
        while P[x]!=x: P[x]=P[P[x]]; x=P[x]
        return x
    for a,b,c in tris: P[f(a)]=f(b); P[f(b)]=f(c)
    return [f(t[0]) for t in tris]
def clean(verts,tris,grp,depth=.03,gap=.0008,lift=.0012,say=print):
    """-> list of kept triangles; verts are moved in place"""
    b0,*_=measure(verts,tris,grp,gap); say('MESHFIX before: doubled m2',{k:round(v,1) for k,v in b0.items()},'sum',round(sum(b0.values()),1))
    N,A,tree=setup(verts,tris); dead=bytearray(len(tris)); isl=islands(len(verts),tris); size=collections.Counter()
    for i,s in enumerate(isl): size[s]+=A[i]
    for i in sorted(range(len(tris)),key=lambda i:(size[isl[i]],isl[i],A[i])):          # small parts give way to big ones
        t=tris[i]
        if A[i]<1e-7: dead[i]=1; continue
        if all(covers(i,verts[t[0]]*b[0]+verts[t[1]]*b[1]+verts[t[2]]*b[2],N[i],verts,tris,N,tree,grp,dead,.0015,depth) for b in BARY): dead[i]=1
    keep=[i for i in range(len(tris)) if not dead[i]]; say('MESHFIX hidden faces taken away',len(tris)-len(keep),'of',len(tris))
    for step in range(10):
        T=[tris[i] for i in keep]; bad,hits,A,N=measure(verts,T,grp,gap); say('MESHFIX step',step,'doubled m2',{k:round(v,1) for k,v in bad.items() if v>.05},'sum',round(sum(bad.values()),1))
        if sum(bad.values())<.5 or step==9: break
        isl=islands(len(verts),T); size=collections.Counter()
        for i,s in enumerate(isl): size[s]+=A[i]
        up=collections.defaultdict(lambda:V((0,0,0)))
        for i,h in hits.items():
            for j,d in h:
                a,b=(i,j) if (size[isl[i]],isl[i],i)<(size[isl[j]],isl[j],j) else (j,i)                    # the smaller part is lifted a little off the bigger one
                for v in T[a]: up[v]+=N[a]*A[a]
        for v,n in up.items():
            if n.length>1e-9: verts[v]+=n.normalized()*lift
    return keep

def lod_normals(o,least=.35):
    """a simpler version takes its shading from the full model, but where the nearest surface there is the back of a thin plate it would be lit from behind: those corners use their own"""
    m=o.data; got=[c.vector.copy() for c in m.corner_normals]; out=list(got); bad=0; at={}
    for f in m.polygons:
        for l in f.loop_indices: at.setdefault(m.loops[l].vertex_index,[]).append(f)
    for f in m.polygons:
        for l in f.loop_indices:
            if got[l].dot(f.normal)<least:
                n=Vector((0,0,0))
                for g in at[m.loops[l].vertex_index]:
                    if g.normal.dot(f.normal)>.76: n+=g.normal*g.area
                out[l]=n.normalized() if n.length>1e-9 else f.normal.copy(); bad+=1
    m.normals_split_custom_set([tuple(v) for v in out]); left=sum(1 for f in m.polygons for l in f.loop_indices if f.area>1e-7 and m.corner_normals[l].vector.dot(f.normal)<.2)
    print('LOD NORMALS',o.name,'corners turned the right way',bad,'of',len(out),'still wrong',left)
