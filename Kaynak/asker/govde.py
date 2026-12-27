"""İskelet, parmak kemikleri ve ağırlıklar. Kemiklerin dinlenme dönüşü birimdir; iskelet +Z yönüne bakar, sol +X."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from ortak import *
ad=json.load(open(BURA+'/eklem.json')); E=dict(zip(ad,np.load(BURA+'/eklem.npy').astype(float)))
KEM=[]; YER=[]; ATA=[]
def kemik(n,ata,p): KEM.append(n); ATA.append(KEM.index(ata) if ata else -1); YER.append(np.array(p,float))
def sag(p): return np.array(p)*[-1,1,1]
R=ham(D+'/soldier-rigged.ham'); RP=R['P'].astype(float)
# Parmakların önden görünen kök ve uçları (sol el, metre); derinlik ağdan ölçülür.
PLAN={'0':((.553,1.000),(.590,.999),(.627,.981)),'1':((.601,.957),(.612,.930),(.631,.891)),'2':((.577,.948),(.588,.918),(.609,.864)),'3':((.553,.940),(.562,.912),(.583,.855)),'4':((.529,.936),(.537,.910),(.545,.866))}
def derin(p,s,on):
    m=(np.hypot(RP[:,0]*s-p[0],RP[:,1]-p[1])<.0065)&(RP[:,2]>.02); z=RP[m,2]
    if on: z=z[z>z.max()-.03]
    return (z.min()+z.max())/2
el={}
for s,yan in ((1,'L'),(-1,'R')):
    for f,(a,b,c) in PLAN.items():
        pb,pc=[np.array([p[0],p[1],derin(p,s,f=='0')]) for p in (b,c)]; pc=pc-(pc-pb)/np.linalg.norm(pc-pb)*.004
        if f=='0': pa=np.array([.545,.997,.080]); j=[pa,pa+(pb-pa)*.75,pb+(pc-pb)*.45,pc]
        else: u=(pc-pb)/np.linalg.norm(pc-pb); pa=pb-u*.027; pa[2]=(pa[2]+derin(a,s,False))/2; L=pc-pa; j=[pa,pa+L*.45,pa+L*.74,pc]
        el[yan,f]=np.array(j)*[s,1,1]
bilek={'L':np.array([.514,1.006,.060])}; bilek['R']=bilek['L']*[-1,1,1]
kemik('Pelvis',None,E['Hips']); kemik('Spine','Pelvis',E['Spine02']); kemik('Spine1','Spine',E['Spine01']); kemik('Spine2','Spine1',E['Spine']); kemik('Neck','Spine2',E['neck']); kemik('Head','Neck',E['Head'])
for y,u,s in (('L','Left',1),('R','Right',-1)):
    kemik(y+' Clavicle','Spine2',E[u+'Shoulder']); kemik(y+' UpperArm',y+' Clavicle',E[u+'Arm']); kemik(y+' UpperArmTwist',y+' UpperArm',E[u+'Arm']); kemik(y+' Forearm',y+' UpperArm',E[u+'ForeArm']); kemik(y+' ForeTwist',y+' Forearm',(E[u+'ForeArm']+bilek[y])/2); kemik(y+' Hand',y+' Forearm',bilek[y])
for y,u in (('L','Left'),('R','Right')):
    kemik(y+' Thigh','Pelvis',E[u+'UpLeg']); kemik(y+' Calf',y+' Thigh',E[u+'Leg']); kemik(y+' Foot',y+' Calf',E[u+'Foot']); kemik(y+' Toe0',y+' Foot',E[u+'ToeBase'])
for y in 'LR':
    for f in '01234':
        for k in range(3): kemik(f'{y} Finger{f}{k or ""}',f'{y} Hand' if k==0 else f'{y} Finger{f}{(k-1) or ""}',el[y,f][k])
YER=np.array(YER); NB=len(KEM); I=KEM.index
def yumus(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def agirliklar():
    """Oyun ağının köşe başına kemik ağırlıkları (köşe × kemik)."""
    g=ham(D+'/acik.ham'); P=g['P'].astype(float); w=np.fromfile(D+'/agirlik24.f4','<f4').reshape(len(P),24).astype(float); W=np.zeros((len(P),NB)); es={'Hips':'Pelvis','Spine02':'Spine','Spine01':'Spine1','Spine':'Spine2','neck':'Neck','Head':'Head','head_end':'Head','headfront':'Head'}
    for y,u in (('L','Left'),('R','Right')): es.update({u+'Shoulder':y+' Clavicle',u+'Arm':y+' UpperArm',u+'ForeArm':y+' Forearm',u+'Hand':y+' Hand',u+'UpLeg':y+' Thigh',u+'Leg':y+' Calf',u+'Foot':y+' Foot',u+'ToeBase':y+' Toe0'})
    for i,n in enumerate(ad): W[:,I(es[n])]+=w[:,i]
    # Yelek, cepler ve miğfer sert durur: gövde ağırlıkları komşularla yumuşatılır, baş tek parça.
    for s,y in ((1,'L'),(-1,'R')):
        def boy(a,b): d=YER[I(b)]-YER[I(a)]; return (P-YER[I(a)])@d/(d@d)
        # Bilek ayrımını kendi eklemimize göre yeniden kur: kol ağı eldivenin içine girer.
        q=boy(y+' Forearm',y+' Hand'); kol=W[:,I(y+' Forearm')]+W[:,I(y+' Hand')]; e=yumus(.93,1.06,q); W[:,I(y+' Hand')]=kol*e; f=kol*(1-e); t=yumus(.2,.9,q); W[:,I(y+' ForeTwist')]=f*t; W[:,I(y+' Forearm')]=f*(1-t)
        q=boy(y+' UpperArm',y+' Forearm'); u=W[:,I(y+' UpperArm')].copy(); t=1-yumus(.1,.75,q); W[:,I(y+' UpperArmTwist')]=u*t; W[:,I(y+' UpperArm')]=u*(1-t)
        # Parmaklar: köşe en yakın parmağın eksenine bağlanır, eklemlerde yumuşak geçer.
        h=np.where(W[:,I(y+' Hand')]>.3)[0]; p=P[h]; uz=np.full((len(h),5),9.); bo=np.zeros((len(h),5))
        for f in range(5):
            j=el[y,str(f)]; en=9*np.ones(len(h)); 
            for k in range(3):
                d=j[k+1]-j[k]; t=(p-j[k])@d/(d@d); t=np.clip(t,0 if k else -.6,1 if k<2 else 1.5); m=np.linalg.norm(p-j[k]-t[:,None]*d,axis=1); a=m<en; en=np.where(a,m,en); L=np.linalg.norm(d); bas=sum(np.linalg.norm(j[i+1]-j[i]) for i in range(k)); bo[a,f]=(bas+t*L)[a]
            uz[:,f]=en-(.0125 if f==0 else .0095 if f==4 else .0105)
        f=uz.argmin(1); el0=W[h,I(y+' Hand')].copy()
        for i,v in enumerate(h):
            F=f[i]; j=el[y,str(F)]; L=[np.linalg.norm(j[k+1]-j[k]) for k in range(3)]; b=bo[i,F]
            if F==0 and uz[i,F]>.012: continue   # Avuç içi başparmağa bağlanmasın
            g0=yumus(-.012,.010,b) if F else yumus(-.010,.022,b); g1=yumus(L[0]-.007,L[0]+.007,b); g2=yumus(L[0]+L[1]-.006,L[0]+L[1]+.006,b); ta=[1-g0,g0*(1-g1),g1*(1-g2),g2]; W[v,I(y+' Hand')]=el0[i]*ta[0]
            for k in range(3): W[v,I(f'{y} Finger{F}{k or ""}')]+=el0[i]*ta[k+1]
    # Dört kemik sınırı
    s=np.argsort(-W,axis=1)[:,:4]; w4=np.take_along_axis(W,s,1); w4[w4<.02]=0; w4/=w4.sum(1,keepdims=True); return g,s.astype('u1'),w4.astype('f4')
def q2m(q):
    x,y,z,w=np.moveaxis(np.asarray(q),-1,0); return np.stack([np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],-1),np.stack([2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],-1),np.stack([2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],-1)],-2)
def giydir(g,J,W,GR,GP):
    """GR: kemiklerin genel dönüşü (matris), GP: genel yeri."""
    off=g['P'][:,None]-YER[J]; p=np.einsum('vkij,vkj->vki',GR[J],off)+GP[J]; n=np.einsum('vkij,vj->vki',GR[J],g['N']); n=(n*W[...,None]).sum(1); return (p*W[...,None]).sum(1),n/np.linalg.norm(n,axis=1,keepdims=True)
if __name__=='__main__':
    for k in el: print(k,el[k].round(3).tolist())
