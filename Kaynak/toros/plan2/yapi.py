"""TOROS'un yapı çizgileri: /usr/bin/python3 yapi.py > plan.txt   Doğu yarısı yazılır, batı birebir aynasıdır (x -> -x).
Satırlar: yapi;ad;üst;yüzey;iç taban;iç derinlik;saçak;x,z,r ... | siper;tür;x;z;en;boy;yükseklik | kanat;x0;z0;x1;z1;kalın | kapi;x0;z0;x1;z1;kot"""
import duzen as d
D, Y = .06, 1.1  # komşuya dayanan köşe, yuvarlak köşe
YARI = [  # ad, üst, yüzey, iç taban, iç derinlik, saçak, köşeler
 ("Gar", 6.6, "beyaz", .1, 3, .7, [(34.4,-17.5,Y),(43,-17.5,Y),(43,-10.5,.24),(42.5,-10.5,.24),(42.5,2.3,D),(34.4,2.3,D)]),
 ("Bilet Evi", 6, "kum", 0, 0, .5, [(40,2.3,D),(42.5,2.3,D),(42.5,10.5,.24),(43,10.5,.24),(43,18.8,Y),(40,18.8,Y)]),
 ("Tren Ucu", 4.6, "tren", 0, 0, 0, [(24.4,-2.2,2),(36.4,-2.2,D),(36.4,2.2,D),(24.4,2.2,2)]),  # arkası garın içine girer; yüzü garınkiyle çakışmaz
 ("Yamaç Evi", 6.4, "kum", .1, 3, .6, [(21.5,10.2,Y),(34,10.2,Y),(34,25,D),(21.5,25,D)]),
 ("Güney Dolgu", 5.4, "kum", 0, 0, .3, [(11.6,20.3,Y),(15.5,20.3,Y),(15.5,22,Y),(21.5,22,D),(21.5,25,D),(11.6,25,D)]),
 ("Çarşı Ucu", 5.4, "kum", 0, 0, .5, [(11.6,2.3,D),(17,2.3,D),(17,5,Y),(15.5,5,Y),(15.5,15.5,Y),(11.6,15.5,Y)]),
 ("Bekleme Evi", 5.4, "beyaz", 1, 1.5, .5, [(11,-10,Y),(16,-10,Y),(16,-2.3,D),(11,-2.3,D)]),
 ("Kuzey Evi", 6.6, "beyaz", .1, 3, .7, [(11,-25.5,D),(26,-25.5,D),(26,-13.5,Y),(17,-13.5,Y),(17,-15,Y),(11,-15,Y)]),
 ("Kuzey Köşe", 6, "beyaz", 0, 0, .3, [(51,-25.5,D),(54.5,-25.5,D),(54.5,-10.5,D),(51,-10.5,Y)]),
 ("Güney Köşe", 6, "kum", 0, 0, .3, [(49.5,10.5,Y),(54.5,10.5,D),(54.5,25,D),(49.5,25,D)]),
 ("Yan Duvar", 6, "beyaz", 0, 0, .3, [(54.5,-25.5,D),(56,-25.5,D),(56,25,D),(54.5,25,D)]),
 ("Kuzey Duvarı İç", 6, "beyaz", 0, 0, .3, [(0,-27,D),(28,-27,D),(28,-25.5,D),(0,-25.5,D)]),
 ("Kuzey Duvarı Dış", 6, "beyaz", 0, 0, .3, [(28,-27,D),(56,-27,D),(56,-25.5,D),(28,-25.5,D)]),
 ("Güney Duvarı İç", 6, "kum", 0, 0, .3, [(0,25,D),(28,25,D),(28,27,D),(0,27,D)]),
 ("Güney Duvarı Dış", 6, "kum", 0, 0, .3, [(28,25,D),(56,25,D),(56,27,D),(28,27,D)]),
]
ORTA = [
 ("Tren Orta", 4.6, "tren", 0, 0, 0, [(-20,-2.3,2),(20,-2.3,2),(20,2.3,2),(-20,2.3,2)]),
 ("Çarşı", 5.4, "kum", .1, 1.4, .6, [(-11.6,2.3,D),(11.6,2.3,D),(11.6,8.5,D),(-11.6,8.5,D)]),
 ("Kuzey Orta", 6.6, "beyaz", 0, 0, .6, [(-11,-25.5,D),(11,-25.5,D),(11,-22.5,D),(-11,-22.5,D)]),
]
def yaz(ad, q, p): print(f"yapi;{ad};{q[0]:g};{q[1]};{q[2]:g};{q[3]:g};{q[4]:g};" + " ".join(f"{x:g},{z:g},{r:g}" for x, z, r in p))
for ad, *q, p in YARI: yaz(ad + " Doğu", q, p); yaz(ad + " Batı", q, [(-x, z, r) for x, z, r in p][::-1])
for ad, *q, p in ORTA: yaz(ad, q, p)
for q in d.SIPER: print("siper;%s;%g;%g;%g;%g;%g" % (q[7], q[1], q[2], q[3], q[4], q[6]))
for a, c, w in d.KANAT: print("kanat;%g;%g;%g;%g;%g" % (*a, *c, w))
for a, c, k, _ in d.KAPI: print("kapi;%g;%g;%g;%g;%g" % (*a, *c, k))
