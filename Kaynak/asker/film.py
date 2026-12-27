"""--test=film ile yazılan pozları okur."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from govde import *
class Oku:
    def __init__(s,y): s.b=open(y,'rb').read(); s.o=0
    def i(s): v=struct.unpack_from('<i',s.b,s.o)[0]; s.o+=4; return v
    def s_(s):
        n=k=0
        while 1:
            c=s.b[s.o]; s.o+=1; n|=(c&127)<<k; k+=7
            if c<128: break
        v=s.b[s.o:s.o+n].decode(); s.o+=n; return v
    def f(s,n): v=np.frombuffer(s.b,'<f4',n,s.o).astype(float); s.o+=n*4; return v
def T(v): v=v.reshape(-1,4,3); return np.concatenate([v[:,:3].transpose(0,2,1),v[:,3,:,None]],2)  # 3x4
def film(yol=D+'/film.bin'):
    r=Oku(yol); nb=r.i(); ad=[r.s_() for _ in range(nb)]; si=[ad.index('Bip01 '+k) for k in KEM]; tuf=[]
    for _ in range(3): b=r.f(3*r.i()).reshape(-1,3); m=r.f(3*r.i()).reshape(-1,3); tuf.append((b,m,T(r.f(12))[0],T(r.f(12))[0],T(r.f(12))[0]))
    S={}
    while r.o<len(r.b):
        n=r.s_(); k=r.i(); F=r.i(); v=r.f(F*(nb+2)*12).reshape(F,-1); assert r.i()==0x4e4f53; m=T(v).reshape(F,nb+2,3,4); S[n]=(k,m[:,si],m[:,nb],m[:,nb+1])
    return tuf,S
def duz(p): n=np.cross(p[1::3]-p[0::3],p[2::3]-p[0::3]); return np.repeat(n/(np.linalg.norm(n,axis=1,keepdims=True)+1e-12),3,0)
def uy(M,p): return p@M[:,:3].T+M[:,3]
DS=('mavi','mavi2','kirmizi','kirmizi2'); DK=[dict(renk=f'{D}/cikti/{a}.bgr',normal=D+'/cikti/normal.bgr',orm=D+'/cikti/orm.bgr',w=2048,h=2048) for a in DS]
