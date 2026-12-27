"""Modeli, dokuları ve hareket paketlerini Varliklar/asker klasörüne yazar."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from govde import *
import shutil
P_=sys.argv[2]+'/Varliklar/asker/'; g,J,W=agirliklar(); T=np.fromfile(D+'/teget.f4','<f4').reshape(-1,4)
V=[];A=[];B=b''
def add(d,k,f,t=None,lim=False):
    global B
    r=np.ascontiguousarray(d).tobytes(); V.append(dict(buffer=0,byteOffset=len(B),byteLength=len(r),**({'target':t} if t else {}))); A.append(dict(bufferView=len(V)-1,componentType=k,count=len(d),type=f,**(dict(min=d.min(0).tolist(),max=d.max(0).tolist()) if lim else {}))); B+=r+b'\0'*(-len(r)%4); return len(A)-1
f4=lambda x: np.asarray(x,'<f4')
at=dict(POSITION=add(f4(g['P']),5126,'VEC3',34962,True),NORMAL=add(f4(g['N']),5126,'VEC3',34962),TANGENT=add(T,5126,'VEC4',34962),TEXCOORD_0=add(f4(g['T']),5126,'VEC2',34962),JOINTS_0=add(np.where(W>0,J,0).astype('u1'),5121,'VEC4',34962),WEIGHTS_0=add(W,5126,'VEC4',34962)); fa=add(g['F'].astype('<u4').reshape(-1),5125,'SCALAR',34963)
ib=np.tile(np.eye(4),(NB,1,1)); ib[:,:3,3]=-YER; iv=add(f4(ib.transpose(0,2,1).reshape(-1,16)),5126,'MAT4')
nodes=[dict(name='asker',mesh=0,skin=0)]
for i,n in enumerate(KEM): c=[k+1 for k in range(NB) if ATA[k]==i]; nodes.append(dict(name='Bip01 '+n,translation=(YER[i]-(YER[ATA[i]] if i else 0)).tolist(),**({'children':c} if c else {})))
info=dict(asset=dict(version='2.0',generator='Kaynak/asker'),scene=0,scenes=[dict(nodes=[0,1])],nodes=nodes,meshes=[dict(name='asker',primitives=[dict(attributes=at,indices=fa,material=0)])],materials=[dict(name='asker',doubleSided=True)],skins=[dict(joints=list(range(1,NB+1)),skeleton=1,inverseBindMatrices=iv)],accessors=A,bufferViews=V,buffers=[dict(byteLength=len(B))])
t=json.dumps(info,separators=(',',':')).encode(); t+=b' '*(-len(t)%4); open(P_+'asker.glb','wb').write(struct.pack('<4sIII4s',b'glTF',2,28+len(t)+len(B),len(t),b'JSON')+t+struct.pack('<I4s',len(B),b'BIN\0')+B)
for a in('mavi','mavi2','kirmizi','kirmizi2'): shutil.copy(f'{D}/cikti/{a}_renk.jpg',P_)
shutil.copy(D+'/cikti/normal.jpg',P_+'asker_normal.jpg'); cv2.imwrite(P_+'asker_orm.jpg',cv2.resize(cv2.imread(D+'/cikti/orm.jpg'),(1024,1024),interpolation=cv2.INTER_AREA),[1,92])
shutil.copy(D+'/cikti/hareket.bin',P_+'hareket.ehr'); shutil.copy(D+'/cikti/hareket_acik.bin',P_+'hareket_acik.ehr'); print(NB,'kemik',len(g['P']),'köşe',len(g['F']),'üçgen')
