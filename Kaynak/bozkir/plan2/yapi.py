"""Plandan yapı çizgilerini çıkarır: python -X utf8 yapi.py plan.txt [bak.png]
Satırlar: yapi;ad;üst;yüzey;iç taban;iç derinlik;saçak;x,z,r ... | siper;tür;x;z;en;boy;yükseklik | kanat;x0;z0;x1;z1;kalın"""
import sys, math, numpy as np, cv2
import duzen as d, olc
S = 20; HX, HZ = d.W / 2, d.D / 2
m = np.zeros((d.D * S, d.W * S), np.uint8)
for p in d.ACIK.values(): cv2.fillPoly(m, [np.round(olc.px(p, S)).astype(np.int32)], 255)
b = 40; q = cv2.copyMakeBorder(m, b, b, b, b, cv2.BORDER_CONSTANT, value=0); k = np.ones((37, 37), np.uint8); m = cv2.morphologyEx(q, cv2.MORPH_CLOSE, k)[b:-b, b:-b]; dolu = m == 0
# ad, kesim dikdörtgeni (x0, z0, x1, z1), üst kot, yüzey, iç taban, iç derinlik, saçak
PARCA = [
 ("Veri Merkezi", (-35, -37, -3.5, -10.9), 5.4, "kum", .1, 3.0, .7), ("B Batı Duvarı", (-35, -11.5, -32.3, 13), 5.4, "kum", 0, 0, .3), ("Konut", (-35, 13, -18, 35), 6.0, "kum", 1.0, 2.4, .6), ("Güney Duvarı", (-35, 35, 12, 37), 5.0, "beyaz", 0, 0, .3),
 ("Laboratuvar", (12, 27.5, 35, 37), 6.0, "beyaz", 1.0, 2.6, .6), ("Doğu Duvarı", (33.4, -13, 35, 27.5), 6.7, "serin", 0, 0, .3), ("Rüzgâr Evi", (13, -37, 35, -13), 7.4, "serin", 1.0, 3.0, .7), ("Kuzey Duvarı", (-3.5, -37, 13, -35), 5.0, "beyaz", 0, 0, .3),
 ("B Duvarı Kuzey", (-17.1, -10.9, -14, -8.6), 5.0, "kum", 0, 0, .3), ("B Duvarı Orta", (-17.1, -6.4, -14, -2), 5.0, "kum", 0, 0, .3),
 ("Araştırma Merkezi", (-4.3, -30, 18, -1), 6.2, "beyaz", .1, 3.2, .7), ("Güneş Evi", (6, -7.2, 16.3, 1.6), 6.6, "serin", 2.0, 2.2, .6), ("Enerji Merkezi", (6.6, 4, 26.3, 24.6), 6.6, "serin", 1.0, 3.4, .7),
 ("Seramik Atölyesi", (-19.2, 14, 0.2, 29.7), 6.0, "kum", 1.0, 2.8, .6), ("Tohum Evi", (-28, -6, 0.2, 15.6), 5.7, "kum", 1.0, 2.0, .6)]
satir = []; bak = np.full((*m.shape, 3), 235, np.uint8); kalan = dolu.copy(); rng = np.random.default_rng(3)
for ad, (x0, z0, x1, z1), ust, yuz, ic, der, sac in PARCA:
    w = np.zeros_like(m); a0, a1, c0, c1 = [int(round(v)) for v in ((z0 + HZ) * S, (z1 + HZ) * S, (x0 + HX) * S, (x1 + HX) * S)]; w[max(a0, 0):a1, max(c0, 0):c1] = dolu[max(a0, 0):a1, max(c0, 0):c1]
    n, lab, st, _ = cv2.connectedComponentsWithStats(w, connectivity=4)
    if n < 2: print("BOŞ", ad); continue
    w = (lab == 1 + int(np.argmax(st[1:, 4]))).astype(np.uint8); kalan &= w == 0
    c = max(cv2.findContours(w, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea); c = cv2.approxPolyDP(c, 3.2, True)[:, 0]; P = [((x + .5) / S - HX, (y + .5) / S - HZ) for x, y in c]
    alan = sum(p[0] * r[1] - r[0] * p[1] for p, r in zip(P, P[1:] + P[:1])); o = []
    for i, p in enumerate(P):
        u, v = P[i - 1], P[(i + 1) % len(P)]; cr = ((p[0]-u[0])*(v[1]-p[1]) - (p[1]-u[1])*(v[0]-p[0])) * (1 if alan > 0 else -1); kenar = abs(p[0]) > HX - .3 or abs(p[1]) > HZ - .3
        # kesim çizgisi üstündeki köşe komşuya yaslanır, yuvarlanmaz
        yy, xx = int((p[1] + HZ) * S), int((p[0] + HX) * S); R = 18; w2 = dolu[max(yy-R, 0):yy+R, max(xx-R, 0):xx+R]; w1 = w[max(yy-R, 0):yy+R, max(xx-R, 0):xx+R] > 0; komsu = (w2 & ~w1).sum() > .10 * R * R * 4
        o.append((p[0], p[1], .06 if kenar or komsu else 1.1))
    cv2.fillPoly(bak, [c], tuple(int(v) for v in rng.integers(120, 220, 3))); [cv2.circle(bak, tuple(int(v) for v in c[i]), 6, (0, 0, 255) if o[i][2] > 1 else (0, 0, 0), -1) for i in range(len(c))]
    satir.append(f"yapi;{ad};{ust};{yuz};{ic};{der};{sac};" + " ".join(f"{x:.2f},{z:.2f},{r}" for x, z, r in o))
for q in d.SIPER: satir.append("siper;%s;%g;%g;%g;%g;%g" % (q[7], q[1], q[2], q[3], q[4], q[6]))
for a, c, w in d.KANAT: satir.append("kanat;%g;%g;%g;%g;%g" % (*a, *c, w))
for a, c, k, _ in d.KAPI: satir.append("kapi;%g;%g;%g;%g;%g" % (*a, *c, k))
satir += [f"us;{t};{x};{z}" for t, (x, z) in d.US.items()] + [f"varis;{t};{x};{z}" for t, (x, z) in d.VARIS.items()]
open(sys.argv[1], "w", encoding="utf8", newline="\n").write("\n".join(satir) + "\n")
n, lab, st, _ = cv2.connectedComponentsWithStats(kalan.astype(np.uint8), connectivity=4)
for i in range(1, n):
    if st[i, 4] > 60: x, y, w, h, al = st[i]; print("AÇIKTA KALAN dolu yer x %.1f z %.1f, %.1f x %.1f m, alan %.2f" % (x/S-HX, y/S-HZ, w/S, h/S, al/S/S))
bak[kalan] = (0, 0, 255); cv2.imwrite("../../../is/yapi.png", cv2.resize(bak, None, fx=.7, fy=.7, interpolation=cv2.INTER_AREA)); print(len(satir), "satır")
