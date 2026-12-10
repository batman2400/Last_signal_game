import ufbx, numpy as np, time, sys
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree
import fast_simplification as fs
src=sys.argv[1]; out=sys.argv[2]; target=int(sys.argv[3])
t=time.time()
opts=dict(target_unit_meters=1.0, target_axes=ufbx.axes_right_handed_y_up, space_conversion=ufbx.SpaceConversion.MODIFY_GEOMETRY, generate_missing_normals=True)
s=ufbx.load_file(src, **opts)
m=s.meshes[0]
print('tris',m.num_triangles, 'load',time.time()-t)
node=[n for n in s.nodes if n.mesh][0]
# world transform of node to apply
M=np.array([[getattr(node.geometry_to_world,'m%d%d'%(r,c)) for c in range(4)] for r in range(3)]) if hasattr(node.geometry_to_world,'m00') else None
P=np.array(m.vertex_position.values,dtype=np.float64).reshape(-1,3)
Pi=np.array(m.vertex_position.indices,dtype=np.int64)
U=np.array(m.vertex_uv.values,dtype=np.float64).reshape(-1,2)
Ui=np.array(m.vertex_uv.indices,dtype=np.int64)
print('corners',len(Pi),'P',P.shape,'U',U.shape)
# triangulated faces assumed (all tris)
assert len(Pi)==3*m.num_triangles
key=Pi*(len(U)+1)+Ui
uk,inv=np.unique(key,return_inverse=True)
vp=P[uk//(len(U)+1)]; vu=U[uk%(len(U)+1)]
F=inv.reshape(-1,3)
print('unwelded verts',len(vp))
# components = UV islands
n=len(vp)
A=coo_matrix((np.ones(len(F)*3),(np.r_[F[:,0],F[:,1],F[:,2]],np.r_[F[:,1],F[:,2],F[:,0]])),shape=(n,n))
nc,lab=connected_components(A,directed=False)
print('islands',nc)
ov=[];ouv=[];of=[];base=0
fl=lab[F[:,0]]
for c in range(nc):
    fi=np.where(fl==c)[0]
    if len(fi)==0: continue
    vids=np.unique(F[fi]); remap=-np.ones(n,dtype=np.int64); remap[vids]=np.arange(len(vids))
    cp=vp[vids]; cf=remap[F[fi]]
    tgt=max(60,int(target*len(fi)/len(F)))
    if len(fi)>tgt+10:
        rp,rf=fs.simplify(cp.astype(np.float32),cf.astype(np.int32),target_count=tgt,agg=5)
    else:
        rp,rf=cp,cf
    _,nn=cKDTree(cp).query(rp)
    ruv=vu[vids][nn]
    ov.append(rp);ouv.append(ruv);of.append(rf+base);base+=len(rp)
V=np.vstack(ov);UV=np.vstack(ouv);Fo=np.vstack(of).astype(np.int64)
# normals
fn=np.cross(V[Fo[:,1]]-V[Fo[:,0]],V[Fo[:,2]]-V[Fo[:,0]])
N=np.zeros_like(V)
for k in range(3): np.add.at(N,Fo[:,k],fn)
N/= (np.linalg.norm(N,axis=1,keepdims=True)+1e-12)
# orient: compare with original average (outward check via centroid)
c=V.mean(0); sign=np.sign(np.mean(np.einsum('ij,ij->i',N,V-c)))
print('final verts',len(V),'tris',len(Fo),'outward sign',sign)
if sign<0: Fo=Fo[:,::-1]; N=-N
mn,mx=V.min(0),V.max(0); print('bounds m',mn,mx,'size',mx-mn)
with open(out,'w') as f:
    f.write('o PowerCable\n')
    np.savetxt(f,V,fmt='v %.5f %.5f %.5f')
    np.savetxt(f,UV,fmt='vt %.5f %.5f')
    np.savetxt(f,N,fmt='vn %.4f %.4f %.4f')
    idx=Fo+1
    for a,b,cc in idx: f.write('f %d/%d/%d %d/%d/%d %d/%d/%d\n'%(a,a,a,b,b,b,cc,cc,cc))
print('done',time.time()-t)


