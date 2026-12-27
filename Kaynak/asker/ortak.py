"""Betiklerin ortak işleri: ikili ağ dosyaları ve pencere açmadan çizim."""
import sys,json,struct,subprocess,os,numpy as np,cv2
D=os.path.abspath(sys.argv[1]).replace('\\','/'); BURA=os.path.dirname(os.path.abspath(__file__)); RES=D+'/resim'
def ham(yol):
    b=open(yol,'rb').read(); nv,nf,sk=struct.unpack('<3i',b[:12]); o=12; g={}
    for k,w in (('P',3),('N',3),('T',2)): g[k]=np.frombuffer(b,'<f4',nv*w,o).reshape(nv,w); o+=nv*w*4
    if sk: g['J']=np.frombuffer(b,'u1',nv*4,o).reshape(nv,4); o+=nv*4; g['W']=np.frombuffer(b,'<f4',nv*4,o).reshape(nv,4); o+=nv*16
    g['F']=np.frombuffer(b,'<i4',nf*3,o).reshape(nf,3); return g
def yaz(yol,P,N,T,F):
    with open(yol,'wb') as f:
        f.write(struct.pack('<3i',len(P),len(F),0)); [f.write(np.asarray(a,'<f4').tobytes()) for a in (P,N,T)]; f.write(np.asarray(F,'<i4').tobytes())
def sahne(kare,doku,w,h,aa=2,ad='s'):
    """kare: [{ag:[..],goz,hedef,fov,..}] -> BGR resim listesi"""
    for i,k in enumerate(kare): k['cikti']=f'{D}/gecici/{ad}{i}.raw'
    os.makedirs(D+'/gecici',exist_ok=True); json.dump(dict(w=w,h=h,aa=aa,doku=doku,kare=kare),open(f'{D}/gecici/{ad}.json','w'))
    r=subprocess.run([D+'/arac/cikti/arac.exe','sahne',f'{D}/gecici/{ad}.json'],capture_output=True); 
    if r.returncode: raise SystemExit(r.stderr.decode('cp857','ignore')[:2000])
    out=[np.fromfile(k['cikti'],np.uint8).reshape(h,w,3) for k in kare]; [os.remove(k['cikti']) for k in kare]; return out
def etiket(im,s): 
    im=im.copy(); cv2.putText(im,s,(12,28),cv2.FONT_HERSHEY_SIMPLEX,.8,(0,0,0),4,cv2.LINE_AA); cv2.putText(im,s,(12,28),cv2.FONT_HERSHEY_SIMPLEX,.8,(255,255,255),1,cv2.LINE_AA); return im
