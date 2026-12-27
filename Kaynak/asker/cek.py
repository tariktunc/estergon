"""Hareketli önizleme: bölümleri çizer, Türkçe başlıkla kareleri yazar."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from film import *
from PIL import Image,ImageDraw,ImageFont
tuf,S=film(); g,J,W=agirliklar(); fo=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',30)
B=[('kosu',0,'Yürüme hızından koşuya, sonra depar',(3.4,1.5,-2.6),0,120),('yan',3,'Nişan alarak yana ve geriye yürüyüş',(2.0,1.5,-3.8),0,138),('zipla',1,'Koşarken ve yerinde zıplama',(4.6,1.6,-2.6),18,126),('comel',2,'Çömelme ve çömelerek yürüme',(3.0,1.3,-2.6),6,144),('kayma',0,'Depardan kayma',(3.8,1.3,-1.8),6,78),('ates',3,'Ateş ve şarjör değiştirme',(3.0,1.6,-2.7),6,120),('don',1,'Dönme, yukarı ve aşağı bakma',(2.6,1.5,-2.6),0,90),('olum1',2,'Ölüm: önden vurulma',(4.2,2.1,-2.6),4,62),('olum2',0,'Ölüm: arkadan vurulma',(4.2,2.1,-2.6),10,76),('olum3',3,'Ölüm: yandan vurulma',(4.2,2.1,-2.8),4,62)]
Wd,Hg=640,600; n=int(sys.argv[2]) if len(sys.argv)>2 else 0; os.makedirs(D+'/kare',exist_ok=True)
for ad,dk,yz,goz,f0,f1 in B:
    k,Bn,Gn,Mg=S[ad]; f1=min(f1,len(Bn)); yer=Bn[:,0,:,3].copy(); yer[:,1]=np.maximum(yer[:,1]-1.0,0)*.55 if ad=='zipla' else 0; ker=np.hanning(13); ker/=ker.sum(); yer=np.stack([np.convolve(np.pad(yer[:,i],6,'edge'),ker,'valid') for i in range(3)],1); fs=list(range(f0,f1))
    if ad.startswith('olum'): yer[:]=yer[min(24,len(yer)-1)]*.6+yer*.4
    for p in range(0,len(fs),20):
        kr=[]
        for f in fs[p:p+20]:
            a=f'{D}/gecici/c{f-fs[p]}'; P,N=giydir(g,J,W,Bn[f,:,:,:3],Bn[f,:,:,3]); b,m=tuf[k][:2]; q=np.concatenate([uy(Gn[f],b),uy(Mg[f],m)]); yaz(a+'.ham',P,N,g['T'],g['F']); yaz(a+'s.ham',q,duz(q),np.zeros((len(q),2)),np.arange(len(q)).reshape(-1,3)); c=yer[f]; kr.append(dict(ag=[dict(yol=a+'.ham',doku=dk),dict(yol=a+'s.ham',renk=(52,53,56))],goz=tuple(c+goz),hedef=tuple(c+[0,.62 if ad.startswith('olum') else 1.02 if ad!='kayma' else .9,0]),fov=36,gunes=(.5,.8,-.5)))
        for x in sahne(kr,DK,Wd,Hg,ad='c'):
            i=Image.fromarray(x[...,::-1]); d=ImageDraw.Draw(i); d.rectangle((0,Hg-52,Wd,Hg),fill=(24,26,30)); d.text((20,Hg-46),yz,font=fo,fill=(240,240,240)); i.save(f'{D}/kare/{n:05}.jpg',quality=93); n+=1
    print(ad,n,flush=True)
