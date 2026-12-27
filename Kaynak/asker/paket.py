"""Hareketleri oyunun okuduğu ikili dosyaya yazar: cikti/hareket.bin (özel kayıtlar) ve cikti/hareket_acik.bin (CC0)."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from hareket import *
import struct
g,J_,W_=agirliklar(); SEC=np.arange(0,len(g['P']),3); gs=dict(P=g['P'][SEC],N=g['N'][SEC]); Js,Ws=J_[SEC],W_[SEC]
def m2q(M):
    M=np.asarray(M); sh=M.shape[:-2]; M=M.reshape(-1,3,3); t=np.stack([1+M[:,0,0]-M[:,1,1]-M[:,2,2],1-M[:,0,0]+M[:,1,1]-M[:,2,2],1-M[:,0,0]-M[:,1,1]+M[:,2,2],1+M[:,0,0]+M[:,1,1]+M[:,2,2]],1); k=t.argmax(1); s=np.sqrt(np.maximum(t[np.arange(len(M)),k],1e-12))*2; a,b,c=M[:,2,1],M[:,0,2],M[:,1,0]; d,e,f=M[:,1,2],M[:,2,0],M[:,0,1]
    x=np.stack([np.stack([s/4,(f+c)/s,(b+e)/s,(a-d)/s],1),np.stack([(f+c)/s,s/4,(d+a)/s,(b-e)/s],1),np.stack([(b+e)/s,(d+a)/s,s/4,(c-f)/s],1),np.stack([(a-d)/s,(b-e)/s,(c-f)/s,s/4],1)]); o=x[k,np.arange(len(M))]; return (o/np.linalg.norm(o,axis=1,keepdims=True)).reshape(*sh,4)
def alcak(G,P): return np.array([giydir(gs,Js,Ws,G[f],P[f])[0][:,1].min() for f in range(len(G))])
def ornek(G,H,ayak,t):
    """Kesirli karelerde örnekler."""
    q=m2q(G); a=np.floor(t).astype(int); b=np.minimum(a+1,len(G)-1); k=(t-a)[:,None,None]; s=np.sign((q[a]*q[b]).sum(-1,keepdims=True)); s[s==0]=1; r=q[a]*(1-k)+q[b]*s*k; r/=np.linalg.norm(r,axis=-1,keepdims=True); v=lambda x: x[a]*(1-k[:,0])+x[b]*k[:,0]; return q2m(r),v(H),{y:v(ayak[y]) for y in 'LR'}
def yonv(d): d=np.radians(d); return np.array([np.sin(d),0,np.cos(d)])   # Derece, + sola (+X)
class Klip: pass
def bitir(ad,G,H,ayak,L,boy,dongu,yer='tek',basma=True):
    """yer: 'tek' bütün klip aynı kadar, 'kare' her kare ayrı kaldırılır."""
    G=bacak(G,H,ayak); P=zincir(G,H); al=alcak(G,P)
    if basma:
        if yer=='tek': kay=np.full(len(G),-al.min())
        else: kay=np.maximum(-al,0); kay=np.maximum(cv2.GaussianBlur(kay[None].astype(np.float32),(0,0),1.2,borderType=cv2.BORDER_REPLICATE)[0],kay)
        H=H+np.stack([0*kay,kay,0*kay],1); ayak={y:ayak[y]+np.stack([0*kay,kay,0*kay],1) for y in ayak}; G=bacak(G,H,ayak)
    k=Klip(); k.ad=ad; k.G=G; k.H=H; k.L=L; k.boy=boy; k.dongu=dongu; P=zincir(G,H); al=alcak(G,P); k.P=P
    print(f'  {ad:14} {len(G):3} kare {L:.2f} sn, adım {boy:.2f} m, hız {boy/L:.2f}, en alçak {al.min():.3f}..{al.max():.3f}, kalça {H[:,1].min():.2f}-{H[:,1].max():.2f}'); return k
def yuruyus(ad,s,kl,yon,N=32,boy=None):
    """Döngülü adım: yol çıkarılır, sol ayağın en önde olduğu an başa alınır."""
    G,H,ay,L=s.al(kl); F=len(G)-1; yol=H[-1]-H[0]; yol[1]=0; t=np.arange(F+1)/F; H=H-np.outer(t,yol); ay={y:ay[y]-np.outer(t,yol) for y in ay}; G,H,ay=G[:F],H[:F],{y:ay[y][:F] for y in ay}
    if boy is None: boy=np.linalg.norm(yol)
    return hizala(ad,G,H,ay,L,boy,yon,N)
def hizala(ad,G,H,ay,L,boy,yon,N=32):
    d=(ay['L']-ay['R'])@yonv(yon); f=np.fft.fft(d-d.mean())[1]; faz=(-np.angle(f)/(2*np.pi))%1; F=len(G); dn=lambda x: np.concatenate([x,x,x[:1]]); t=faz*F+np.arange(N)/N*F
    G,H,a=ornek(dn(G),dn(H),{y:dn(ay[y]) for y in ay},t); c=np.array([H[:,0].mean(),0,0]); H=H-c; a={y:a[y]-c for y in a}; k=bitir(ad,G,H,a,L,boy,True)
    v=[]; # Yere basan parmak ucunun geri gidişi, adım boyunu doğrular.
    for y in 'LR':
        p=k.P[:,I(y+' Toe0')]; yy=p[:,1]; ok=(yy<yy.min()+.02)&(np.roll(yy,-1)<yy.min()+.02); v+=list(-((np.roll(p,-1,0)-p)@yonv(yon))[ok]*N)
    if len(v): k.olculen=np.median(v); print(f'      ayaktan ölçülen adım {k.olculen:.2f}')
    return k
def yonlendir(G,H,ay,aci,en):
    """İleri adımı başka yöne çevirir: ayak yolu döner, gövde öne bakar kalır."""
    ters=abs(aci)>100; a=aci
    if ters: G,H,ay=G[::-1],H[::-1],{y:v[::-1] for y,v in ay.items()}; a=aci-180 if aci>0 else aci+180
    a=np.radians(a); out={}; G=G.copy(); K=np.array([[np.cos(a*.30),0,np.sin(a*.30)],[0,1,0],[-np.sin(a*.30),0,np.cos(a*.30)]]); c=(ay['L'][:,2].mean()+ay['R'][:,2].mean())/2; yan=abs(np.sin(a)); carp=1-(1-en)*yan
    for y,s in (('L',1),('R',-1)):
        p=ay[y]; z=(p[:,2]-c)*carp; x=p[:,0]*(1-yan)+s*(abs(p[:,0].mean())+.05)*yan; out[y]=np.stack([x+z*np.sin(a),p[:,1],c+z*np.cos(a)],1)
        for k in('Foot','Toe0','Thigh','Calf'): G[:,I(f'{y} {k}')]=K@G[:,I(f'{y} {k}')]
    G[:,0]=K@G[:,0]; return G,H,out,carp
YON=(0,45,90,135,180,-135,-90,-45); KYON=('Forward','ForwardLeft','Left','BackwardLeft','Backward','BackwardRight','Right','ForwardRight')
_v=giydir(gs,Js,Ws,np.repeat(np.eye(3)[None],len(KEM),0),YER)[0]; _b=Js[np.arange(len(Js)),Ws.argmax(1)]
TAB={y:[_v[_b==I(y+' '+n)]-YER[I(y+' '+n)] for n in('Foot','Toe0')] for y in 'LR'} # Ayak ve parmak köşeleri, eklemine göre
def comel(ad,s,kl,N=32):
    """Çömelerek sekiz yöne adım. Gövde, ayak eğimi ve ayak kalkışı kayıttan gelir; ayağın yolu yeniden kurulur:
    basan ayak tam askerin hızıyla geri gider (kaymaz), yan adımda ayaklar birbirini geçmez, açılıp kapanır."""
    G0,H0,ay0,L=s.al(kl); G0,H0,ay0=G0[:-1],H0[:-1],{y:v[:-1] for y,v in ay0.items()}; F=len(G0); out=[]
    for a in YON:
        r=np.radians(a); yan=abs(np.sin(r)); u=yonv(a); boy=1/np.hypot(np.cos(r)/(1.75 if abs(a)<100 else 1.5),np.sin(r)/.86); d=.53-.07*yan; G1,H1,A1=G0,H0,ay0
        if abs(a)>100: G1,H1,A1=G0[::-1],H0[::-1],{y:v[::-1] for y,v in ay0.items()}
        ph=np.arange(N)/N; dn=lambda x: np.concatenate([x,x[:1]]); src={}
        for y in 'LR': # Kayıtta ayağın bastığı aralık
            h=A1[y][:,1]; bas=h<h.min()+.02; i0=next(i for i in range(F) if bas[i] and not bas[i-1] and bas[(i+3)%F]); n=1
            while bas[(i0+n)%F]: n+=1
            src[y]=(i0,n/F)
        t=((ph-.03)*F+src['L'][0])%F; G,H,_=ornek(dn(G1),dn(H1),{y:dn(A1[y]) for y in 'LR'},t); ay={}; ta={}; c=(A1['L'][:,2].mean()+A1['R'][:,2].mean())/2
        fark={'L':0.,'R':.5+(-.16 if a>0 else .16)*(yan if 0<abs(a)<180 else 0)}; K=lambda q: np.array([[np.cos(q),0,np.sin(q)],[0,1,0],[-np.sin(q),0,np.cos(q)]])
        for y,sg in (('L',1),('R',-1)):
            p=(ph-.03-fark[y])%1; i0,d0=src[y]; ps=np.where(p<d,p/d*d0,d0+(p-d)/(1-d)*(1-d0)); g2,_,a2=ornek(dn(G1),dn(H1),{k:dn(A1[k]) for k in 'LR'},(i0+ps*F)%F)
            A=boy*d; q=(p-d)/(1-d); m=-boy*(1-d)*.55; yol=np.where(p<d,A/2-boy*p,(2*q**3-3*q**2+1)*-A/2+(q**3-2*q**2+q)*m+(-2*q**3+3*q**2)*A/2+(q**3-q**2)*m); ta[y]=yol
            dondur=K(np.sin(r)*(.22 if abs(a)<100 else -.22)+sg*.10*yan)
            for k in('Foot','Toe0','Thigh','Calf'): G[:,I(f'{y} {k}')]=dondur@g2[:,I(f'{y} {k}')]
            # Diz hep ayağın baktığı yöne bükülür; ayak kalçanın altından geçerken diz yana açılmaz.
            t_=I(y+' Thigh'); yb=YER[I(y+' Calf')]-YER[t_]; hd=nor(K(np.sin(r)*(.22 if abs(a)<100 else -.22)+sg*.16)@np.array([0,.05,1.]))
            for f in range(N):
                g0=nor(G[f,t_]@yb); ax=np.cross(g0,hd); n_=np.linalg.norm(ax)
                if n_>1e-6: G[f,t_]=don(ax/n_,np.arctan2(n_,g0@hd))@G[f,t_]
            # Yol parmak ucunundur: topuk kalkarken de basan nokta yerinde kalır.
            uc=np.einsum('fij,j->fi',G[:,I(y+' Foot')],YER[I(y+' Toe0')]-YER[I(y+' Foot')]); v=np.outer(yol,u); v[:,0]+=sg*.165; v[:,2]+=c+.10
            # Yükseklik tabanın en alt noktasından gelir: basarken taban tam yerde, adım atarken kayıttaki kadar havada.
            f_,t_=I(y+' Foot'),I(y+' Toe0'); alt=-np.minimum(np.einsum('fj,nj->fn',G[:,f_,1],TAB[y][0]).min(1),uc[:,1]+np.einsum('fj,nj->fn',G[:,t_,1],TAB[y][1]).min(1))
            ac=a2[y][:,1]-alt; kalk=np.maximum(.05*np.sin(np.pi*np.clip(q,0,1)),(ac-ac.min())*.72*(1-.25*yan))*np.clip(np.minimum(q,1-q)*6,0,1); v[:,1]=alt+uc[:,1]+np.where(p<d,0,kalk); ay[y]=v-uc
        G[:,0]=K(np.sin(r)*(.22 if abs(a)<100 else -.22))@G[:,0]; ek_=max(0,.17-(ay['L'][:,0]-ay['R'][:,0]).min())/2; ay['L'][:,0]+=ek_; ay['R'][:,0]-=ek_
        H=H-[H[:,0].mean(),.053+.025*yan,0]; k=bitir(f'{ad}{a}',G,H,ay,L,boy,True); kaydir(k,0,-.04); print(f'      ayak arası {(ay["L"][:,0]-ay["R"][:,0]).min():.2f}-{(ay["L"][:,0]-ay["R"][:,0]).max():.2f}'); out.append(k)
    return out
def yatistir(k,oran):
    """Düşerken yukarı savrulan kolları gevşetir: omuz üstüne çıkan kol gövdenin yanına çekilir."""
    G=k.G; P=zincir(G,k.H); F=len(G); C=I('Spine2'); dik=yumus(.18,.40,P[:,I('Neck'),1])
    for y,s in (('L',1),('R',-1)):
        rahat=don([0,0,1.],-s*.45)@don([1.,0,0],-.35); acik=yumus(-.42,-.05,P[:,I(y+' Hand'),1]-P[:,I(y+' UpperArm'),1])*dik*oran; w=cv2.GaussianBlur(cv2.dilate(acik[None].astype(np.float32),np.ones((1,5))),(0,0),2,borderType=cv2.BORDER_REPLICATE)[0]
        for i,n in enumerate(KEM):
            if n[:2]==y+' ' and n[2:] not in('Clavicle','Thigh','Calf','Foot','Toe0'):
                for f in range(F): G[f,i]=ort(G[f,i],G[f,C]@rahat,w[f])
    k.P=zincir(G,k.H); return k
def donder(ad,s,kl,L,boy,buyut,en,N=32,yuk=1):
    G0,H0,ay0,_=s.al(kl); G0,H0,ay0=G0[:-1],H0[:-1],{y:v[:-1] for y,v in ay0.items()}; out=[]
    for a in YON:
        c=(ay0['L'][:,2].mean()+ay0['R'][:,2].mean())/2; ay={y:np.stack([v[:,0],v[:,1]+(yuk-1)*np.maximum(v[:,1]-v[:,1].min()-.012,0),c+(v[:,2]-c)*buyut],1) for y,v in ay0.items()}; G,H,ay,cr=yonlendir(G0,H0,ay,a,en); out.append(hizala(f'{ad}{a}',G,H,ay,L,boy*buyut*cr,a,N))
    return out
def aynala(G,H):
    M=np.diag([-1.,1,1]); G2=G.copy()
    for i,n in enumerate(KEM): j=I(('R' if n[0]=='L' else 'L')+n[1:]) if n[:2] in('L ','R ') else i; G2[:,i]=M@G[:,j]@M
    return G2,H*[-1,1,1]
def yere(k):
    """Sırt çantası gövdeyi yerden kaldırınca kollar, bacaklar ve baş havada kalmasın: yere kadar iner."""
    G=k.G.copy(); P=zincir(G,k.H); bol={}; GR=np.array([KEM[j] for j in Js[np.arange(len(Js)),Ws.argmax(1)]]); uz=lambda f,m: giydir(dict(P=gs['P'][m],N=gs['N'][m]),Js[m],Ws[m],G[f],P[f])[0][:,1].min()
    M={y+u: np.isin(GR,[n for n in KEM if n[:2]==y+' ' and t(n)]) for y in 'LR' for u,t in (('b',lambda n:'Foot' in n or 'Toe' in n),('e',lambda n:'Hand' in n or 'Finger' in n))}; M['bas']=GR=='Head'
    alt=[n for y in 'LR' for n in KEM if n[:2]==y+' ']; F=len(G); yat=yumus(.62,.36,P[:,I('Neck'),1]) if P[0,I('Neck'),1]>.6 else np.ones(F)
    for f in range(F):
        if yat[f]<.01: continue
        for y in 'LR':
            for u,kok,uc in (('b','Thigh','Foot'),('e','UpperArm','Hand')):
                kol=[n for n in KEM if n[:2]==y+' ' and (n[2:] in('Thigh','Calf','Foot','Toe0') if u=='b' else n[2:] not in('Clavicle','Thigh','Calf','Foot','Toe0'))]
                for _ in range(4):
                    P[f]=zincir(G[f:f+1],k.H[f:f+1])[0]; d=uz(f,M[y+u])
                    if d<.004: break
                    v=P[f,I(y+' '+uc)]-P[f,I(y+' '+kok)]; L=np.hypot(v[0],v[2]); a=min(np.arctan2(d,max(L,.15)),.5)*yat[f]; ek_=np.cross(v,[0,-1.,0]); D_=don(ek_,a)
                    for n in kol: G[f,I(n)]=D_@G[f,I(n)]
                    if yat[f]<.99: break
        for tur in range(2):
          P[f]=zincir(G[f:f+1],k.H[f:f+1])[0]; d=uz(f,M['bas'])
          if d>.004: v=P[f,I('Head')]+[0,.1,0]-P[f,I('Neck')]; v=nor(np.array([P[f,I('Head')][0]-P[f,I('Spine2')][0],0,P[f,I('Head')][2]-P[f,I('Spine2')][2]])); a=min(np.arctan2(d,.30),.6 if tur==0 else .3)*yat[f]; D_=don(np.cross(v,[0,-1.,0]),a); G[f,I('Neck')]=don(np.cross(v,[0,-1.,0]),a*.6)@G[f,I('Neck')]; G[f,I('Head')]=D_@G[f,I('Head')]
    # Kareler arasında titremesin
    q=m2q(G)
    for f in range(1,F): s=np.sign((q[f]*q[f-1]).sum(-1,keepdims=True)); s[s==0]=1; q[f]*=s
    q2=q.copy()
    for _ in range(2): q2[1:-1]=(q2[:-2]+2*q2[1:-1]+q2[2:])/4
    G=q2m(q2/np.linalg.norm(q2,axis=-1,keepdims=True)); k.G=G; k.P=zincir(G,k.H); al=alcak(G,k.P); kay=np.maximum(-al,0); k.H=k.H+np.stack([0*kay,kay,0*kay],1); k.P=zincir(G,k.H); P=k.P; f=F-1; print(f'      son karede yerden: ayak {uz(f,M["Lb"]):.3f} {uz(f,M["Rb"]):.3f}, el {uz(f,M["Le"]):.3f} {uz(f,M["Re"]):.3f}, baş {uz(f,M["bas"]):.3f}, gövde {alcak(G[-1:],P[-1:])[0]:.3f}'); return k
def tekil(ad,s,kl,kare=None,L=None,ayna=False,yer='kare',dongu=False):
    G,H,ay,L0=s.al(kl)
    if kare is not None: G,H,ay=ornek(G,H,ay,np.asarray(kare,float))
    if ayna: G,H=aynala(G,H); ay={'L':ay['R']*[-1,1,1],'R':ay['L']*[-1,1,1]}
    return bitir(ad,G,H,ay,L or L0,0,dongu,yer)
def ek(ad,s,kl,carp,sure=None,L=None,silah=1.0):
    """Ek hareket: gövde, baş ve silahın duruştan farkı."""
    G,H,ay,L0=s.al(kl); P=zincir(G,H); F=len(G) if sure is None else int(sure*30)+1; k=Klip(); k.ad=ad; k.L=L or (F-1)/30; g0,h0,p0=G[0],H[0],P[0]; C=I('Spine2'); hd=I('R Hand'); kare=[]; e=np.eye(3); T=lambda M: M.T
    for f in range(F):
        c=carp*(min(1,(F-1-f)/4) if sure else 1); dg=ort(e,G[f,C]@T(g0[C]),c); ds=ort(e,G[f,0]@T(g0[0]),c); db=ort(e,G[f,I('Head')]@T(g0[I('Head')]),c); dr=ort(e,(T(G[f,C])@G[f,hd])@T(T(g0[C])@g0[hd]),c*silah); dp=(T(G[f,C])@(P[f,hd]-P[f,C])-T(g0[C])@(p0[hd]-p0[C]))*c*silah; kare.append(((H[f]-h0)*c,dp,m2q(np.stack([ds,dg,db,dr]))))
    k.kare=kare; k.ek=True; A=lambda i: max(np.degrees(2*np.arccos(np.clip(abs(x[2][i][3]),0,1))) for x in kare); print(f'  {ad:14} ek {F} kare {k.L:.2f} sn, gövde {A(1):.0f}°, baş {A(2):.0f}°, silah {max(np.linalg.norm(x[1]) for x in kare)*100:.0f} cm {A(3):.0f}°, kalça {max(np.linalg.norm(x[0]) for x in kare)*100:.0f} cm'); return k
def yaz_paket(yol,kl):
    with open(yol,'wb') as f:
        f.write(b'EHR1'); f.write(struct.pack('<2i',len(kl),len(ANA)))
        for k in kl:
            e=getattr(k,'ek',False); n=len(k.kare) if e else len(k.G); f.write(struct.pack('<2i2f',2 if e else int(k.dongu),n,k.L,0 if e else k.boy))
            if e:
                for h,p,q in k.kare: f.write(struct.pack('<6f',*h,*p)); f.write(np.round(q*32767).astype('<i2').tobytes())
            else:
                lo=np.stack([k.G[:,i] if ATA[i]<0 else np.einsum('fji,fjk->fik',k.G[:,ATA[i]],k.G[:,i]) for i in ANA],1); q=np.round(m2q(lo)*32767).astype('<i2')
                for i in range(n): f.write(struct.pack('<3f',*k.H[i])); f.write(q[i].tobytes())
    print(yol,os.path.getsize(yol)//1024,'KB',len(kl),'klip')
U=Kaynak('UAL1_Standard.glb',UA); UR=Kaynak('UAL1_Standard_RM.glb',UA)
def rm(kl): G,H,ay,L=UR.al(kl); return np.linalg.norm((H[-1]-H[0])[[0,2]]),L
def kaydir(k,y,z):
    """Vuruş kutusuna oturtur: gövdeyi alçaltır (ayaklar yerinde kalır), klibi öne arkaya kaydırır."""
    if y: ay={a:k.P[:,I(a+' Foot')].copy() for a in 'LR'}; k.H=k.H+[0,y,0]; k.G=bacak(k.G,k.H,ay)
    k.H=k.H+[0,0,z]; k.P=zincir(k.G,k.H); return k
def ortak():
    b,L=rm('Crouch_Fwd'); sp,Ls=rm('Sprint'); return kaydir(yuruyus('depar',U,'Sprint',0,boy=sp),0,-.13),kaydir(tekil('egil_dur',U,'Crouch_Idle',np.linspace(0,88,33)[:-1],yer='tek',dongu=True,L=2.93),-.05,0),comel('egil_yuru',U,'Crouch_Fwd')
def hava():
    G,H,ay,_=U.al('Jump_Start'); k=[6,8,10,13,16,20,24,28,31,34]; G,H,ay=ornek(G,H,ay,np.array(k,float)); H=H.copy()
    for f in range(len(k)):
        m=min(ay[y][f,1] for y in 'LR'); kal=max(0,.19-m)
        for y in 'LR': ay[y][f,1]+=kal*(1 if ay[y][f,1]-m<.15 else .4)
        H[f,1]=max(H[f,1],.93)
    c=H.mean(0)*[1,0,1]; return bitir('hava',G,H-c,{y:ay[y]-c for y in ay},1,0,False,basma=False)
if __name__=='__main__':
    de,ed,ey=ortak(); hv=hava(); inis=tekil('inis',U,'Jump_Land',np.arange(0,30),L=29/30)
    print('ÖZEL'); K=lambda a:(lambda s:(s,list(s.i['clips'])[0]))(Kaynak(a,KV)); s,kl=K('HumanM_AssaultRifle_Aim01.fbx'); dur=tekil('dur',s,kl,np.linspace(0,70,33)[:-1],yer='tek',dongu=True)
    ws=[yuruyus(f'yuru{a}',*K(f'HumanM_Walk01_{y}__RM_.fbx'),a) for y,a in zip(KYON,YON)]; rs=[yuruyus(f'kos{a}',*K(f'HumanM_Run01_{y}__RM_.fbx'),a) for y,a in zip(KYON,YON)]
    ol=[yere(yatistir(x,.8)) for x in (tekil('olum_geri',*K('HumanM_Death02.fbx')),tekil('olum_one',*K('HumanM_Death01.fbx')),tekil('olum_donerek',*K('HumanM_Death03.fbx')))]
    ek_=[ek('ates',*K('HumanM_AssaultRifle_Aim01_Shoot01.fbx'),.8,.30),ek('sarjor',*K('HumanM_AssaultRifle_Reload01.fbx'),.85),ek('vur1',*K('HumanM_Damage01.fbx'),.8,silah=0),ek('vur2',*K('HumanM_Damage02.fbx'),.8,silah=0)]
    A=[dur,*ws,*rs,de,ed,*ey,hv,inis,*ol,*ek_]; yaz_paket(D+'/cikti/hareket.bin',A)
    print('AÇIK'); b,L=rm('Walk'); w2=donder('yuru',U,'Walk',L,b,1.15,.6); b,L=rm('Jog_Fwd'); r2=donder('kos',U,'Jog_Fwd',L,b,.62,.6)
    # Açık kayıtta tüfek nişanı yoktur: ayakta duruş hafif yan döndürülüp ayaklar açılarak kurulur.
    G,H,ay,_=U.al('Idle'); Yd=lambda a: np.array([[np.cos(a),0,np.sin(a)],[0,1,0],[-np.sin(a),0,np.cos(a)]]); G,H,ay=ornek(G,H,ay,np.linspace(0,75,33)[:-1]); R1=Yd(-.45); G=np.einsum('ij,fbjk->fbik',R1,G); H=H@R1.T; ay={y:v@R1.T for y,v in ay.items()}
    for i,n in enumerate(KEM):
        if n in('Neck','Head'): G[:,i]=Yd(.45)@G[:,i]
        if n in('Spine','Spine1','Spine2'): G[:,i]=Yd(-.2)@don([1,0,0],-.12)@G[:,i]
    H[:,1]-=.03; ay['L'][:,2]+=.13; ay['R'][:,2]-=.06; dur2=bitir('dur',G,H,ay,2.5,0,True)
    o=[yere(x) for x in (tekil('olum_geri',U,'Death01'),tekil('olum_yan',U,'Death01',np.minimum(np.arange(0,73,1.25),72),L=1.9),tekil('olum_ayna',U,'Death01',ayna=True))]
    e2=[ek('ates',U,'Hit_Chest',.12),ek('sarjor',U,'Pistol_Reload',.5),ek('vur1',U,'Hit_Chest',.7,silah=.2),ek('vur2',U,'Hit_Head',.8,silah=.2)]
    B=[dur2,*w2,*r2,de,ed,*ey,hv,inis,*o,*e2]; yaz_paket(D+'/cikti/hareket_acik.bin',B)
