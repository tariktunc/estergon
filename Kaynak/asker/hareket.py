"""Kayıtlı hareketleri yeni iskelete aktarır."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from govde import *
HAM=json.load(open(D+'/dok/hareket.json',encoding='utf-8'))
def nor(v): return v/np.linalg.norm(v)
def cer(a,b): a=nor(a); b=nor(b-a*(b@a)); return np.stack([a,b,np.cross(a,b)],1)   # sütunlar: yön, yan, dik
KV={'Pelvis':'B-hips','Spine':'B-spine','Spine2':'B-chest','Neck':'B-neck','Head':'B-head'}; UA={'Pelvis':'pelvis','Spine':'spine_01','Spine1':'spine_02','Spine2':'spine_03','Neck':'neck_01','Head':'Head'}
for y,k,u in (('L','.L','_l'),('R','.R','_r')):
    for t,a,b in (('Clavicle','B-shoulder','clavicle'),('UpperArm','B-upperArm','upperarm'),('Forearm','B-forearm','lowerarm'),('Hand','B-hand','hand'),('Thigh','B-thigh','thigh'),('Calf','B-shin','calf'),('Foot','B-foot','foot'),('Toe0','B-toe','ball')): KV[f'{y} {t}']=a+k; UA[f'{y} {t}']=b+u
ANA=[i for i,n in enumerate(KEM) if 'Finger' not in n and 'Twist' not in n]
def mat(x): x=np.asarray(x,float); return q2m(x[...,:4]),x[...,4:]
class Kaynak:
    def __init__(s,dosya,esle):
        i=HAM[dosya]; s.i=i; s.ad=[b[0] for b in i['bones']]; s.R,s.P=mat([b[2] for b in i['bones']]); s.es=esle; s.C={}; ix=s.ad.index
        for n in KEM:
            C=np.eye(3)
            if n[2:] in ('UpperArm','Forearm','Hand','Thigh','Calf','Foot','Toe0'):
                y=n[0]; t=n[2:]; Y=lambda k:YER[I(f'{y} {k}')]; S=lambda k:s.P[ix(esle[f'{y} {k}'])]
                if t in('UpperArm','Forearm'):
                    u,f=Y('Forearm')-Y('UpperArm'),Y('Hand')-Y('Forearm'); hd=np.cross(u,f); a,b=(Y('UpperArm'),Y('Forearm')) if t=='UpperArm' else (Y('Forearm'),Y('Hand')); sa,sb=(S('UpperArm'),S('Forearm')) if t=='UpperArm' else (S('Forearm'),S('Hand')); C=cer(sb-sa,np.cross(sb-sa,[0,0,1.]))@cer(b-a,hd).T
                elif t=='Hand':
                    # Parmak yönü ve avuç: kaynakta el düz, avuç aşağı bakar.
                    p=el[y,'2'][0]-Y('Hand'); en=el[y,'1'][0]-el[y,'4'][0]; k1='B-middleFinger01.'+y if 'B-hips' in s.ad else 'middle_01_'+y.lower(); C=cer(s.P[ix(k1)]-S('Hand'),np.array([0,0,1.]))@cer(p,en).T
                elif t in('Thigh','Calf'):
                    a,b=('Thigh','Calf') if t=='Thigh' else ('Calf','Foot'); C=cer(S(b)-S(a),np.array([0,0,1.]))@cer(Y(b)-Y(a),np.array([(.10 if y=='L' else -.10),0,1.])).T
                else: v=Y('Toe0')-Y('Foot'); an=np.arctan2(v[0],v[2]); C=np.array([[np.cos(-an),0,np.sin(-an)],[0,1,0],[-np.sin(-an),0,np.cos(-an)]])
            s.C[n]=C
        s.olc=YER[I('L Thigh')][1]/s.P[ix(esle['L Thigh'])][1]
    def al(s,klip):
        """Kare başına bütün kemiklerin genel dönüşü ve kalçanın yeri (yolu dâhil)."""
        v=s.i['clips'][klip]; R,P=mat(v['frames']); F=len(R); G=np.tile(np.eye(3),(F,NB,1,1)); ix=s.ad.index
        for n in KEM:
            if n in s.es: b=ix(s.es[n]); G[:,I(n)]=R[:,b]@s.R[b].T@s.C[n]
        if 'Spine1' not in s.es: # Göğüs ile bel arası
            for f in range(F): G[f,I('Spine1')]=ort(G[f,I('Spine')],G[f,I('Spine2')],.6)
        for i,n in enumerate(KEM):
            if n not in s.es and n!='Spine1': G[:,i]=G[:,ATA[i]]
        kal=P[:,ix(s.es['Pelvis'])]; bacak=(P[:,ix(s.es['L Thigh'])]+P[:,ix(s.es['R Thigh'])])/2
        # Uyluk eklemlerinin ortası ölçeklenir; kalça kemiği yerini ondan alır.
        orta=bacak*s.olc; yo=(YER[I('L Thigh')]+YER[I('R Thigh')])/2-YER[0]; yo[0]=0; H=orta-np.einsum('fij,j->fi',G[:,0],yo)
        ayak={y:P[:,ix(s.es[y+' Foot'])]*s.olc for y in 'LR'}
        for y in 'LR': ayak[y]=ayak[y]+[0,YER[I(y+' Foot')][1]-s.P[ix(s.es[y+' Foot'])][1]*s.olc,0]; ayak[y][:,0]+=.0
        return G,H,ayak,v['length']
def ort(A,B,t):
    M=A.T@B; a=np.arccos(np.clip((np.trace(M)-1)/2,-1,1))
    if a<2e-3 or np.pi-a<2e-3: return A
    if np.linalg.norm(M-M.T)<3e-4: return A
    x=np.array([M[2,1]-M[1,2],M[0,2]-M[2,0],M[1,0]-M[0,1]])/(2*np.sin(a)); return A@don(x,a*t)
def don(x,a): x=nor(np.asarray(x,float)); K=np.array([[0,-x[2],x[1]],[x[2],0,-x[0]],[-x[1],x[0],0]]); return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K
def zincir(G,H):
    """Genel yerler: kemik boyları yeni iskeletindir."""
    P=np.zeros((len(G),NB,3)); P[:,0]=H
    for i in range(1,NB): P[:,i]=P[:,ATA[i]]+np.einsum('fij,j->fi',G[:,ATA[i]],YER[i]-YER[ATA[i]])
    return P
def bacak(G,H,ayak,esik=.997):
    """İki kemikli bacak: bilek kaydın yerine gelsin, diz kaydın yönünde kalsın."""
    G=G.copy(); P=zincir(G,H)
    for y in 'LR':
        a,b,c,d=(I(y+' '+k) for k in ('Thigh','Calf','Foot','Toe0')); u=YER[b]-YER[a]; v=YER[c]-YER[b]; A,B=np.linalg.norm(u),np.linalg.norm(v)
        for f in range(len(G)):
            k=P[f,a]; h=ayak[y][f]-k; L=min(np.linalg.norm(h),(A+B)*esik); e=nor(h); diz=G[f,a]@u; yan=diz-e*(diz@e); duz=G[f,c]@[0,0,1.]; yan=nor(yan+.02*(duz-e*(duz@e))); x=(A*A-B*B+L*L)/(2*L); j=e*x+yan*np.sqrt(max(0,A*A-x*x)); 
            def koy(M,r,g): g0=M@r; ax=np.cross(nor(g0),nor(g)); s=np.linalg.norm(ax); return M if s<1e-7 else don(ax,np.arctan2(s,nor(g0)@nor(g)))@M
            G[f,a]=koy(G[f,a],u,j); G[f,b]=koy(G[f,b],v,e*L-j)
    return G
