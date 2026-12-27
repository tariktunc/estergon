"""İndirilen modelden ağı ve dokuları çıkarır."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from glb import *; import cv2
for n in ('soldier-rigged','soldier'):
    g=Glb(f'{sys.argv[1]}/indirilen/model/{n}.glb'); p=g.j['meshes'][0]['primitives'][0]
    d={k.lower():g.acc(i) for k,i in p['attributes'].items()}; d['faces']=g.acc(p['indices']).reshape(-1,3).astype(np.int32)
    mt=g.j['materials'][0]; ti=lambda k:g.j['textures'][k]['source']
    for nm,t in (('renk',mt['pbrMetallicRoughness']['baseColorTexture']['index']),('orm',mt['pbrMetallicRoughness']['metallicRoughnessTexture']['index']),('normal',mt['normalTexture']['index'])):
        b=g.image(ti(t)); open(f'{sys.argv[1]}/{n}_{nm}.jpg','wb').write(b); im=cv2.imdecode(np.frombuffer(b,np.uint8),1); print(n,nm,im.shape)
    np.savez(f'{sys.argv[1]}/{n}.npz',**d)
    pos=d['position']; u,inv=np.unique(np.round(pos,5),axis=0,return_inverse=True); print(n,len(pos),'tekil',len(u))
    # uv chart sayısı
    par=np.arange(len(pos))
    f=d['faces']
    def comps(f,n):
        lab=np.arange(n)
        while True:
            m=np.minimum.reduce([lab[f[:,0]],lab[f[:,1]],lab[f[:,2]]]); new=lab.copy()
            for k in range(3): np.minimum.at(new,f[:,k],m)
            new=new[new]
            if (new==lab).all(): return lab
            lab=new
    c=comps(f,len(pos)); u2,cn=np.unique(c,return_counts=True); print('uv parça',len(u2),np.sort(cn)[::-1][:20])
    inv=inv.ravel(); c=comps(inv[f],len(u)); u2,cn=np.unique(c,return_counts=True); print('ağ parça',len(u2),np.sort(cn)[::-1][:20])
