"""Silahta yazı kaldı mı: üretilen son dosyalardan (glb, _renk.jpg, _normal.jpg) kabartması abartılı görünüş çizer.
python -X utf8 Kaynak/silah/kanit.py <çıktı klasörü> <görünüş,..> <en> <ad...>     görünüş: sag, sol, ust, alt, on, arka
Ortam değişkenleri: AYRIK=1 parçaları ayrı ayrı (içeride kalan yazılar), KUTU="z0,z1,y0,y1" yakından (cm), EK=_son dosya adının eki."""
import json, os, struct, sys
import cv2
import numpy as np
import ham
from glb import *

HERE = os.path.dirname(os.path.abspath(__file__))
class OldGlb:
    def __init__(s,p):
        d=open(p,"rb").read(); n=struct.unpack("<I",d[12:16])[0]; s.i,s.b=json.loads(d[20:20+n]),d[28+n:]
    def read(s,k):
        a=s.i["accessors"][k]; v=s.i["bufferViews"][a["bufferView"]]; t=TYPES[a["componentType"]]; n=SIZES[a["type"]]
        return np.frombuffer(s.b,t,a["count"]*n,v["byteOffset"]).reshape(-1,n)
    def parts(s):
        out={}
        for n in s.i["nodes"]:
            if "mesh" in n and n["name"]!="kollar":
                ms=[]
                for p in s.i["meshes"][n["mesh"]]["primitives"]:
                    a=p["attributes"]; ms.append(Mesh(s.read(a["POSITION"]).astype(float),s.read(a["NORMAL"]).astype(float),s.read(a["TEXCOORD_0"]).astype(float),s.read(p["indices"]).reshape(-1,3).astype(int)))
                out[n["name"]]=join(ms)
        return out
AX={'sag':((0,0,-1),(0,1,0)),'sol':((0,0,1),(0,1,0)),'ust':((0,0,-1),(-1,0,0)),'alt':((0,0,-1),(1,0,0)),'on':((-1,0,0),(0,1,0)),'arka':((1,0,0),(0,1,0))}
def draw(items,view,ppm,lo,hi,grid=0.05,light=True,label=True):
    """items: [(Mesh, renk işlevi(uv)->rgb 0..1 doğrusal)]"""
    r,u=np.array(AX[view][0],float),np.array(AX[view][1],float); f=np.cross(r,u)
    c=np.array([[lo[i] if s==0 else hi[i] for i,s in enumerate(b)] for b in np.ndindex(2,2,2)])
    x0,x1=(c@r).min(),(c@r).max(); y0,y1=(c@u).min(),(c@u).max()
    W,H=int((x1-x0)*ppm)+1,int((y1-y0)*ppm)+1
    depth=np.full(W*H,-1e9); img=np.full((W*H,3),0.35)
    for m,col in items:
        if len(m.faces)==0: continue
        q=m.points[m.faces]; a,b=q@r,q@u; k=(a.max(1)>=x0)&(a.min(1)<=x1)&(b.max(1)>=y0)&(b.min(1)<=y1)&((m.normals[m.faces]@f).max(1)>-0.2)
        if not k.any(): continue
        m=m.part(k)
        if not (m.normals@f>-0.2).any(): continue
        fc,sh=ham.sprinkle(m,0.7/ppm)
        p=ham.spots(m,fc,sh); n=unit(np.einsum('ni,nij->nj',sh,m.normals[m.faces[fc]])); uv=np.einsum('ni,nij->nj',sh,m.uv[m.faces[fc]])
        keep=n@f>-0.2; p,n,uv=p[keep],n[keep],uv[keep]
        if len(p)==0: continue
        a,b=(p@r-x0)*ppm,(y1-p@u)*ppm; keep=(a>=0)&(a<W)&(b>=0)&(b<H); p,n,uv=p[keep],n[keep],uv[keep]
        if len(p)==0: continue
        k=((y1-p@u)*ppm).astype(int).clip(0,H-1)*W+((p@r-x0)*ppm).astype(int).clip(0,W-1); d=p@f
        o=np.lexsort((d,k)); k,d=k[o],d[o]; last=np.r_[k[1:]!=k[:-1],True]; o=o[last]; k,d=k[last],d[last]
        win=d>depth[k]; k,o,d=k[win],o[win],d[win]; depth[k]=d
        c=col(uv[o]); sh_=(0.35+0.65*np.abs(n[o]@unit(f*1.0+u*0.8+r*0.3)))[:,None] if light else 1
        img[k]=np.clip(c,0,1)**(1/2.2)*sh_
    img=(img.reshape(H,W,3)*255).astype(np.uint8)[...,::-1].copy()
    if grid:
        for g in np.arange(np.ceil(x0/grid)*grid,x1,grid):
            x=int((g-x0)*ppm); cv2.line(img,(x,0),(x,H),(255,255,0) if abs(g)<1e-6 else (90,120,90),1); cv2.putText(img,f"{g*(r.sum())*100:.0f}",(x+2,10),0,.35,(0,255,255),1)
        for g in np.arange(np.ceil(y0/grid)*grid,y1,grid):
            y=int((y1-g)*ppm); cv2.line(img,(0,y),(W,y),(255,255,0) if abs(g)<1e-6 else (90,120,90),1); cv2.putText(img,f"{g*(u.sum())*100:.0f}",(2,y-2),0,.35,(0,255,255),1)
    return img
def look(out,n,views,width):
    V=os.path.join(HERE,"..","..","Varliklar","silah","")
    g=OldGlb(V+n+".glb"); col=cv2.imread(V+n+"_renk.jpg").astype(np.float32)/255; nm=cv2.imread(V+n+"_normal.jpg").astype(np.float32)/127.5-1
    nodes={x["name"]:x for x in g.i["nodes"] if "mesh" in x and x["name"]!="kollar"}
    def paint(uv):
        h=lambda L:L[(np.mod(uv[:,1],1)*L.shape[0]).astype(int).clip(0,L.shape[0]-1),(np.mod(uv[:,0],1)*L.shape[1]).astype(int).clip(0,L.shape[1]-1)]
        b=h(nm); v=(.18+.6*(b[:,2]+b[:,1])).clip(.01,1)[:,None]; return v*.75+(h(col)**2.2)*.6
    it=[]; anim=g.i.get("animations",[])
    idle=next((a for a in anim if a["name"]=="Idle"),None); at={}
    for c in (idle["channels"] if idle else []):
        name=g.i["nodes"][c["target"]["node"]].get("name"); at.setdefault(name,{})[c["target"]["path"]]=g.read(idle["samplers"][c["sampler"]]["output"])[0].astype(float)
    for name,m in g.parts().items():
        x=nodes[name]; t=at.get(name,{}); M=pose(rotation(t.get("rotation",np.array(x.get("rotation",[0,0,0,1]),float))),t.get("translation",np.array(x.get("translation",[0,0,0]),float)))
        if name in ("yedek","mermiler","fisek"): continue
        it.append((m if name=="govde" and not os.environ.get("AYRIK") else m.moved(M),paint))
    P=np.concatenate([m.points for m,_ in it]); lo,hi=P.min(0)-.002,P.max(0)+.002; k=os.environ.get('KUTU')
    if k: z0,z1,y0,y1=[float(v)/100 for v in k.split(',')]; lo[1:],hi[1:]=(y0,z0),(y1,z1)
    ppm=width/(hi-lo)[2]; ims=[]
    for v in views:
        im=np.clip(draw(it,v,ppm,lo,hi,0).astype(float)*1.2,0,255).astype(np.uint8).copy(); cv2.putText(im,f"{n} {v}",(8,24),0,.8,(0,0,255),2); ims.append(im)
    w=max(i.shape[1] for i in ims); cv2.imwrite(os.path.join(out,"")+f"kanit_{n}{os.environ.get('EK','')}.png",np.vstack([np.pad(i,((0,4),(0,w-i.shape[1]),(0,0))) for i in ims])); print(n,ims[0].shape)
if __name__ == "__main__":
    os.makedirs(sys.argv[1], exist_ok=True)
    for name in sys.argv[4:]:
        look(sys.argv[1], name, sys.argv[2].split(","), int(sys.argv[3]))
