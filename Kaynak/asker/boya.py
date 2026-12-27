"""Bölge maskeleri ve takım renkleri. Çıktı: renk (4), normal, orm."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from govde import *
N=2048
ren=np.fromfile(D+'/pis_renk.bgr',np.uint8).reshape(N,N,3); nrm=np.fromfile(D+'/pis_normal.bgr',np.uint8).reshape(N,N,3); ao=np.fromfile(D+'/pis_ao.g',np.uint8).reshape(N,N)/255.; dolu=np.fromfile(D+'/pis_maske.g',np.uint8).reshape(N,N)>0; yer=np.fromfile(D+'/pis_yer.f3','<f4').reshape(N,N,3)
g=ham(D+'/acik.ham'); F=g['F']; w=np.fromfile(D+'/agirlik24.f4','<f4').reshape(-1,24)
no=np.full((N,N),-1,np.int32); T=g['T'][F]*N
for i,t in enumerate(T): cv2.fillConvexPoly(no,np.round(t*16-8).astype(np.int32),int(i),cv2.LINE_8,4)
def tasi(a,m,k=24):
    """Dolu gözleri ada dışına taşır (mip sızıntısı olmasın)."""
    a=a.astype(np.float32); d,l=cv2.distanceTransformWithLabels((~m).astype(np.uint8),cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL); ix=np.zeros(l.max()+1,np.int64); ix[l[m]]=np.flatnonzero(m); r=a.reshape(N*N,-1)[ix[l]]; return r.reshape(a.shape)
no=tasi(no.astype(np.float32),no>=0).astype(int); kol=np.array([('Arm' in n or 'Hand' in n) and 'Shoulder' not in n for n in ad]); tk=w[:,kol].sum(1)[F].mean(1)[no]; el_=w[:,[ad.index('LeftHand'),ad.index('RightHand')]].sum(1)[F].mean(1)[no]
x,y,z=[yer[...,i] for i in range(3)]; ax=np.abs(x)
def poli(P,u,v):
    im=np.zeros((4800,4800),np.uint8); cv2.fillPoly(im,[np.round((np.array(P)-[-.3,.9])*8000).astype(np.int32)],255); i=np.clip(((u+.3)*8000).astype(int),0,4799); j=np.clip(((v-.9)*8000).astype(int),0,4799); return im[j,i]>0
hsv=cv2.cvtColor(ren,cv2.COLOR_BGR2HSV); b,gg,r=[ren[...,i].astype(float) for i in range(3)]
ten=(r>gg*1.14)&(r>70)&(y>1.42)&(r-b>25); ten=cv2.morphologyEx(ten.astype(np.uint8),cv2.MORPH_OPEN,np.ones((5,5))); 
yuzB=((x/.085)**2+((y-1.625)/.10)**2<1)&(z>.04)   # Kaş, göz, dudak boşlukları yalnız yüzde kapanır
kap=cv2.morphologyEx(ten,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(61,61))); yesil=(gg>=r*.97)&(cv2.GaussianBlur(gg-r,(0,0),3)>-3); ten=(ten>0)|((kap>0)&yuzB&~yesil&(y<1.70))
kask=~ten&((y>1.625)|(y>1.598)&((ax>.088)|(z<-.03))); kayis=~ten&~kask&((y>1.50)&(z>.085)|(y>1.535)&~((y<1.565)&(z<.0)&(ax<.095))); 
def iki(P): return [*[(-a,b) for a,b in P],*P[::-1]]   # Yarım çizgi iki yana aynalanır
aski=[(.107,1.53),(.103,1.503),(.081,1.441),(.0715,1.421)]
on=poli(iki([(.0,1.4075),(.023,1.409),(.05,1.4135),*aski[::-1],(.15,1.53),(.17,1.483),(.139,1.413),(.129,1.397),(.138,1.35),(.138,1.262),(.142,1.224),(.26,1.224),(.26,1.05)]),x,y); ark=poli(iki([(.0,1.412),(.07,1.414),(.071,1.425),(.093,1.503),(.107,1.53),(.15,1.53),(.172,1.487),(.141,1.415),(.123,1.39),(.124,1.33),(.121,1.262),(.128,1.226),(.26,1.226),(.26,1.05)]),x,y)
yelek=np.where(z>0,on,ark)&(tk<.35)&~ten&~kask&~kayis; yelek&=~((y<1.075)&(ax<.17)&(z<.10)&(z>-.10))
tk=cv2.GaussianBlur(tasi(tk.astype(np.float32),dolu),(0,0),9); eldiven=el_>.5; bot=(y<.27)&(w[:,[ad.index(k) for k in('LeftFoot','RightFoot','LeftToeBase','RightToeBase')]].sum(1)[F].mean(1)[no]>.35)
def yakin(c,e): return np.linalg.norm((yer-np.array(c))/np.array(e),axis=-1)<1
sat=cv2.GaussianBlur(hsv,(0,0),4)
# Kol bandı: pazudaki düz renkli kumaş; omuzdan dirseğe uzanan eksende yeri ölçülür.
bant=np.zeros((N,N),bool); diz=np.zeros((N,N),bool)
for s,yy in ((1,'L'),(-1,'R')):
    A,B=YER[I(yy+' UpperArm')],YER[I(yy+' Forearm')]; d=B-A; q=((yer-A)@d)/(d@d); r_=np.linalg.norm(yer-A-q[...,None]*d,axis=-1); bant|=(x*s>.15)&(q>.27)&(q<.60)&(r_<.135)&(tk>.30)&~yelek&~((A[0]*s+q*d[0]*s-x*s>.022)&(tk<.87)); K=YER[I(yy+' Calf')]; diz|=(np.abs(x-K[0])<.062)&(np.abs(y-K[1]+.005)<.082)&(z>K[2]+.035)
kemer=(y>.985)&(y<1.045)&~yelek&(tk<.3)
B=np.zeros((N,N),np.uint8)
for i,m in enumerate((ten,kask,kayis,yelek,eldiven,bot,bant,diz,kemer),1): B[m&(B==0)]=i
def lin(c): c=np.asarray(c,float)/255; return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def srgb(c): c=np.clip(c,0,1); return np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)*255
def hexr(h): return lin([int(h[i:i+2],16) for i in (0,2,4)])
Y=lin(ren[...,::-1])@[.2126,.7152,.0722]
def oran(m): return Y/np.median(Y[m&dolu])
# Yelekteki kamuflaj lekesi bastırılır, dikiş ve kıvrım kalır: geniş leke bölünür.
def kumas(m,leke=.35):
    q=np.log(np.maximum(oran(m),.02)); a=m.astype(np.float32)+1e-4; ge=cv2.GaussianBlur((q*a).astype(np.float32),(0,0),7)/cv2.GaussianBlur(a,(0,0),7); return np.exp(q-ge*(1-leke))
def harita(m,duraklar):
    '''Parlaklık sırasına göre renk durakları (kamuflaj lekeleri kendi biçiminde kalır).'''
    v=cv2.GaussianBlur(ren,(0,0),.8); v=lin(v[...,::-1])@[.2126,.7152,.0722]; q=np.quantile(v[m&dolu],np.linspace(0,1,201)); t=np.interp(v,q,np.linspace(0,1,201)); ds=[d for d,_ in duraklar]; rs=np.array([hexr(c) for _,c in duraklar]); return np.stack([np.interp(t,ds,rs[:,i]) for i in range(3)],-1)
M={n:B==i for i,n in enumerate(('uni','ten','kask','kayis','yelek','eldiven','bot','bant','diz','kemer'))}
yumusak=lambda m,s=1.0: cv2.GaussianBlur(tasi(m.astype(np.float32),dolu),(0,0),s)[...,None]
CEPZ=.178
TAKIM=dict(mavi=dict(uni=((0,'141A24'),(.22,'1E2734'),(.45,'2E3A4C'),(.62,'3C4A5E'),(.85,'55657A'),(1,'6A7A8E')),ana='0A3088',koyu='092868',kumas='0C172C',parlak='1450CC',yan='191D24'),kirmizi=dict(uni=((0,'121316'),(.25,'1C1E22'),(.5,'2B2E33'),(.7,'3A3E44'),(.88,'50545B'),(1,'63676E')),ana='860B10',koyu='6C090D',kumas='2A0E15',parlak='C8161B',yan='17181B'))
# Miğfer ve plaka taşıyıcının koyuluğu. 0: parlak ilk ayar, 1: koyu kumaş. Kol bandı bundan etkilenmez.
KOYULUK=1.0
def koyult(acik,koyu): return acik+(koyu-acik)*KOYULUK
def boya(takim,gor):
    t=TAKIM[takim]; al=np.zeros((N,N,3)); 
    def koy(m,c): 
        nonlocal al; a=yumusak(m,.9); al=al*(1-a)+c*a
    al[:]=harita(M['uni'],t['uni']) if gor==0 else hexr(t['uni'][2][1])*1.25*np.clip(kumas(M['uni'],.35),.2,1.6)[...,None]
    koy(M['ten'],lin(ren[...,::-1])*[.80,.76,.74])
    ana,koyu,par,yan=[hexr(t[k]) for k in('ana','koyu','parlak','yan')]; ana,koyu=koyult(ana,hexr(t['kumas'])),koyult(koyu,hexr(t['kumas'])*.92)
    koy(M['yelek'],ana*np.clip(kumas(M['yelek'],.50)**1.15,.10,2.0)[...,None])
    cep=M['yelek']&(y<np.where(z>0,np.where((z>CEPZ)&(ax<.130),1.275,np.where(ax<.130,1.255,1.23)),1.226)); koy(cep,(yan*1.35+ana*.10)*np.clip(kumas(M['yelek'],.55),.15,2.0)[...,None])
    k=np.clip(kumas(M['kask'],.45),.12,1.8)[...,None]; gri=cv2.GaussianBlur((np.abs(ren.astype(float)-ren.mean(2,keepdims=True)).max(2)/np.maximum(ren.mean(2),1)).astype(np.float32),(0,0),3); yan_=(gri<.12)&(ax>.100)&(y>1.63)&(y<1.755); yan_=cv2.GaussianBlur(tasi(yan_.astype(np.float32),dolu),(0,0),5)>.5; metal=M['kask']&(yan_|(z>.10)&(np.abs(x/.036)**4+np.abs((y-1.724)/.044)**4<1))
    koy(M['kask'],(ana if gor==0 else koyu*1.05)*k); koy(metal,yan*np.clip(oran(M['kask'])*1.0,.2,2.2)[...,None])
    koy(M['kayis'],yan*np.clip(kumas(M['kayis'],.5),.2,2)[...,None]); koy(M['bant'],par*np.clip(kumas(M['bant'],.25),.2,1.7)[...,None])
    for n in('eldiven','bot','diz','kemer'): koy(M[n],yan*{'eldiven':1.0,'bot':.85,'diz':1.25,'kemer':1.0}[n]*np.clip(kumas(M[n],.8),.25,2.2)[...,None])
    if gor==1: # Yüz örtüsü: gözler ve burun kökü açık kalır; kumaş örgüsü ince çizgidir.
        ort=M['ten']&((y<1.638)|(y>1.688)|(z<.055)); p=.5+.5*np.sin(y*2600); doku=(.86+.14*p)*np.clip(ao,.45,1); koy(ort,hexr(t['uni'][0][1])[None,None]*1.25*doku[...,None])
    return al,metal
def kaydet(yol,im,k=93): cv2.imwrite(yol,im,[cv2.IMWRITE_JPEG_QUALITY,k,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])
def hepsi():
    os.makedirs(D+'/cikti',exist_ok=True); m=dolu
    for t in TAKIM:
        for gor in (0,1):
            al,metal=boya(t,gor); im=tasi(srgb(al)[...,::-1],m).round().astype(np.uint8); ad_=t+('' if gor==0 else '2'); kaydet(f'{D}/cikti/{ad_}_renk.jpg',im); im.tofile(f'{D}/cikti/{ad_}.bgr')
    pr=np.full((N,N),.88)
    for n,v in (('ten',.55),('kask',.62),('eldiven',.75),('bot',.62),('diz',.6),('kayis',.8)): pr[M[n]]=v
    pr[metal]=.45; pr=np.clip(pr+(.5-np.clip(oran(M['uni']),0,1))*.08,.3,1); orm=np.stack([metal*.35,pr,np.clip(ao,.15,1)],-1)*255; kaydet(D+'/cikti/orm.jpg',tasi(cv2.GaussianBlur(orm.astype(np.float32),(0,0),.6),m).round().astype(np.uint8),90); kaydet(D+'/cikti/normal.jpg',tasi(nrm,m).round().astype(np.uint8),95); tasi(nrm,m).astype(np.uint8).tofile(D+'/cikti/normal.bgr')
if __name__=='__main__' and 'boya' in sys.argv:
    hepsi(); ds=('mavi','mavi2','kirmizi','kirmizi2'); dk=[dict(renk=f'{D}/cikti/{a}.bgr',normal=D+'/cikti/normal.bgr',w=N,h=N) for a in ds]; k=[]
    for i in range(4):
        ag=[dict(yol=D+'/acik.ham',doku=i)]
        for gz,h,f in (((-1.2,1.3,3.8),(0,.92,0),29),((1.6,1.5,-3.6),(0,.92,0),29),((-.35,1.68,1.0),(0,1.52,0),30)): k.append(dict(ag=ag,goz=gz,hedef=h,fov=f,gunes=(.3,.8,.7)))
    im=sahne(k,dk,440,640); cv2.imwrite(D+'/takim.jpg',np.vstack([np.hstack(im[:6]),np.hstack(im[6:])]))
if __name__=='__main__' and 'maske' in sys.argv:
    P=np.array([(120,120,120),(150,180,240),(255,80,0),(0,255,255),(0,0,230),(0,160,0),(20,60,90),(255,0,255),(200,200,0),(0,120,255)],np.uint8); im=P[B]; im=(im*(ren.max(2)/90.).clip(.3,1.3)[...,None]).clip(0,255).astype(np.uint8); im=tasi(im,dolu).astype(np.uint8); im.tofile(D+'/maske.bgr'); dk=[dict(renk=D+'/maske.bgr',normal=D+'/pis_normal.bgr',w=N,h=N)]; ag=[dict(yol=D+'/acik.ham',doku=0)]
    k=[dict(ag=ag,goz=gz,hedef=h,fov=f,gunes=(.3,.8,.7)) for gz,h,f in (((0,1.35,2),(0,1.35,0),26),((2,1.35,0),(0,1.35,0),26),((0,1.35,-2),(0,1.35,0),26),((.4,1.7,1.2),(0,1.6,0),26),((0,.9,4),(0,.9,0),28),((0,.9,-4),(0,.9,0),28))]
    im=sahne(k,dk,640,640); cv2.imwrite(D+'/maske.jpg',np.vstack([np.hstack(im[:3]),np.hstack(im[3:])]))
