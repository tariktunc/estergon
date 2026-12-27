"""MARMARA 2. plan: iki bölge (A, B), orta meydan, asimetrik, en çok 70 x 75 m. Yerleşim, ölçüm ve çizim tek dosyada.
python -X utf8 plan2.py  ->  resimler/plan2.jpg, plan2.json. Eksenler: x doğu, z güney (deniz), birim metre."""
import json, math, heapq, pathlib, numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont, ImageFilter
KOK = pathlib.Path(__file__).parent
X0, X1, Z0, Z1 = -35.0, 35.0, -37.0, 38.0; M = 40; G = 0.25   # M: çizimde metre başına nokta, G: ölçüm ızgarası
KOSU, DEPAR = 5.6, 7.8                                        # oyundaki gerçek hızlar (m/sn)
UST = 3.0; TERAS = 2.0
NX, NZ = int((X1 - X0) * M), int((Z1 - Z0) * M)
q = lambda x, z: (int(round((x - X0) * M)), int(round((z - Z0) * M)))

# --- YERLEŞİM: her parça = ad, biçim, kot. Kot sayı ya da (başlangıç noktası, kotu, bitiş noktası, kotu)
def dik(x0, x1, z0, z1): return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
YUR = 1.2; AK = 1.0      # ortadaki yürüyüş yolunun ve A bölgesinin kotu
PARCA = [
    # Orta: geniş, açık meydan. Doğu ucu kapalıdır, üslerden doğrudan girilmez
    ("orta", [(-12, -6.5), (3, -11.2), (8, -10.4), (8, -7.2), (16.6, -7.8), (16.6, 3.4), (9, 5.4), (-12, 5.8)], 0),
    ("yuruyus", [(-13, -10.0), (2.0, -11.2), (2.0, -8.0), (-13, -6.4)], YUR),
    ("yuruyus_basamak", [(1.9, -11.2), (4.6, -11.2), (4.6, -7.6), (1.9, -8.0)], ((1.9, 0), YUR, (4.6, 0), 0)),
    ("seyir", dik(-20, -13, -9.6, 1.6), TERAS),
    ("seyir_yan", dik(-13.1, -11.6, -9.8, -6.6), ((-13.1, 0), TERAS, (-11.6, 0), YUR)),
    ("seyir_basamak", dik(-13.1, -9.9, -2.4, 1.6), ((-13.1, 0), TERAS, (-9.9, 0), 0)),
    ("seyir_rampa", dik(-25, -19.9, -5.8, -0.8), ((-25, 0), 0, (-19.9, 0), TERAS)),
    # Mavi üs (batı) ve yolları
    ("mavi_us", dik(-31, -21.5, 4.0, 19), 0),
    ("carsi", ([(-27.4, 6), (-27.4, -14), (-24, -21.4), (-16, -23.6)], 6.2), 0),
    ("sahil", ([(-26, 12), (-25, 22), (-19, 27.4), (-4, 27.4)], 7.0), 0),
    # B (kuzeybatı)
    ("B", [(-17, -32), (0, -32.4), (0.6, -17.6), (-17, -16.4)], 0),
    ("kisa", ([(-9.6, -8), (-9.6, -14)], 5.8), YUR),
    ("kisa_basamak", dik(-12.5, -6.7, -17.6, -13.9), ((0, -13.9), YUR, (0, -17.6), 0)),
    # Kırmızı üs (doğu) ve yolları
    ("kirmizi_us", dik(19.6, 32.4, -16.0, 1.0), UST),
    ("mahalle", ([(26.6, -11), (26.2, -21), (20, -27.4), (6.4, -27.4)], 5.6), UST),
    ("mahalle_basamak", dik(0.4, 5.6, -30.2, -24.6), ((5.6, 0), UST, (0.4, 0), 0)),
    ("yan_sokak", dik(11.8, 26, -20.6, -15.8), UST),
    ("yan_rampa", dik(11.8, 17.2, -15.9, -7.4), ((0, -15.9), UST, (0, -7.4), 0)),
    # A (güneydoğu)
    ("A", [(-3, 16.5), (14, 15.8), (15, 18), (15, 32.8), (-3, 32.8)], AK),
    ("sahil_basamak", dik(-6.6, -2.9, 23.6, 31.0), ((-6.6, 0), 0, (-2.9, 0), AK)),
    ("rampa_alt", ([(22.6, 12), (21, 17.6), (13, 20.4)], 6.2), AK),
    ("rampa", dik(19.6, 25.6, 0.9, 13), ((0, 0.9), UST, (0, 13), AK)),
    ("teras", ([(28.5, -1), (28.5, 22.3), (25.4, 28.2), (19.6, 29.2)], 6.0), UST),
    ("teras_basamak", dik(14.9, 19.7, 26.2, 32.3), ((19.7, 0), UST, (14.9, 0), AK)),
    ("baglanti", ([(7.0, 2), (7.2, 13.4)], 5.6), 0),
    ("baglanti_basamak", dik(4.4, 10.0, 13.2, 16.6), ((0, 13.2), 0, (0, 16.6), AK)),
    ("merdiven_on", dik(-1.8, 5, 7.2, 10.2), 0),
    ("merdiven", dik(-1.8, 1.4, 10.1, 13.4), ((0, 10.3), 0, (0, 13.6), AK)),
    ("kose", dik(-1.8, 1.4, 13.3, 17), AK),
]
BOLGE = {"A": (5.8, 24.4, 5.5), "B": (-6.8, -24.4, 5.0)}
DOGUS = {"mavi": [(x, z) for z in (6.9, 9.7, 12.5, 15.3) for x in (-29.8, -27.6, -25.4, -23.2)], "kirmizi": [(x, z) for z in (-13.4, -10.8, -8.2, -5.6) for x in (21.4, 24.0, 26.6, 29.2)]}
US = {"mavi": (-26.6, 11.0), "kirmizi": (25.6, -9.6)}
# Siperler: tür, x, z, en, boy, yükseklik, dönüklük
SIPER = [
    ("dalga", -2.2, -0.8, 7.0, 0.7, 4.0, -38), ("saksi", 3.4, -4.8, 3.0, 1.7, 1.2, -10), ("kule", 10.5, 0.2, 3.0, 3.0, 5.0, 0), ("dolap", 13.1, 0.3, 2.3, 1.6, 2.6, -4), ("araba", 15.25, 0.5, 1.9, 1.2, 1.2, 0), ("kasa", 9.2, -1.75, 1.7, 1.3, 1.2, 20), ("dolap", -9.3, 4.8, 1.5, 1.7, 2.3, 0),
    ("yelken", 4.5, 26.3, 7.2, 0.7, 4.2, 62), ("yigin", 0.2, 22.1, 2.7, 2.8, 2.8, 12), ("dolap", 10.9, 28.6, 2.2, 2.2, 2.6, -6), ("kasa", 10.8, 26.75, 1.7, 1.4, 1.2, -6), ("dolap", 1.4, 31.95, 1.8, 1.5, 2.3, 0), ("kasa", 3.1, 32.0, 1.5, 1.3, 1.2, 0), ("yigin", 16.0, 16.75, 4.4, 1.35, 2.3, 14), ("cit", 11.2, 20.5, 2.6, 1.9, 2.9, 8), ("sutun", -7.4, 24.3, 1.2, 1.2, 2.3, 0), ("sutun", -7.4, 30.4, 1.2, 1.2, 2.3, 0),
    ("kosk", -6.8, -24.4, 4.0, 4.0, 4.6, 0), ("van", -2.75, -18.95, 5.2, 2.1, 2.6, 0), ("set", -0.15, -22.6, 1.2, 3.2, 1.2, 0), ("kasa", -0.2, -20.5, 1.1, 0.95, 1.95, 0), ("kapi", -17.3, -20.4, 0.6, 0.45, 3.3, 0), ("kapi", -17.3, -23.95, 0.6, 0.45, 3.3, 0), ("pencere", -17.3, -25.6, 0.6, 3.0, 1.15, 0), ("duvar", -13.9, -30.3, 3.0, 0.56, 2.3, 0), ("dolap", -14.3, -17.75, 1.9, 1.8, 2.3, 0), ("totem", -9.6, -17.95, 0.55, 0.6, 3.2, 0),
    ("bufe", -26.0, -11.0, 3.2, 3.2, 3.0, 0), ("dolap", -29.15, -15.6, 2.7, 1.6, 2.3, 0), ("bufe", -18.6, 27.4, 3.2, 3.2, 3.0, 0), ("dolap", 9.6, -29.2, 2.0, 1.9, 2.3, 0), ("pano", 30.1, 8.0, 2.8, 0.6, 2.6, 0), ("sutun", 30.8, 16.2, 1.2, 1.2, 2.3, 0), ("sutun", 25.8, 24.3, 1.2, 1.2, 2.3, 0), ("cit", 26.1, 16.1, 0.9, 11.2, 2.6, 0), ("pano", 20.4, 30.8, 0.6, 3.1, 2.6, 0),
    ("cit", 26.0, -3.2, 6.5, 1.0, 2.7, 0), ("pano", 24.0, -20.6, 3.6, 0.6, 2.7, 0), ("cit", -24.0, 18.6, 4.4, 0.9, 2.6, 0), ("otomobil", -29.3, 1.2, 2.0, 4.6, 1.2, 0),
]
YOL = [
    ("Rampa", (214, 72, 62), [(21.2, -4.6), (21.4, -1), (22.6, 5), (22.4, 11.5), (19.6, 17.4), (13.2, 22.8)], (22.4, 9), "A", "kirmizi"),
    ("Teras yolu", (232, 138, 40), [(30.0, -4.8), (29.8, -1.6), (28.2, 3), (27.2, 8), (28.6, 14.6), (28.2, 21.5), (25, 28.4), (20.6, 31.1), (15, 30.2), (12.8, 25.8)], (28.4, 14), "A", "kirmizi"),
    ("Bağlantı", (196, 160, 30), [(6.8, 4.6), (7.1, 11), (7.0, 18.6)], (7.1, 11), "A", None),
    ("Sahil yolu", (36, 120, 200), [(-27.0, 13.6), (-27.4, 18.4), (-24.6, 22.9), (-18.6, 24.6), (-10, 26.6), (0.2, 25.4)], (-14, 27.4), "A", "mavi"),
    ("Mahalle yolu", (150, 84, 176), [(26.8, -11.6), (27.0, -20), (20.6, -27), (10, -27.4), (-3.2, -26.2)], (16, -27.4), "B", "kirmizi"),
    ("Kısa yol", (84, 150, 62), [(4.4, -9.2), (-3, -8.8), (-8.4, -10.4), (-9.6, -14), (-8.8, -19.4)], (-9.6, -12), "B", None),
    ("Çarşı yolu", (200, 62, 132), [(-27.6, 5.4), (-28.6, -4), (-28.8, -11), (-26.4, -18), (-21.6, -22.0), (-13.8, -23.4)], (-26.4, -18), "B", "mavi"),
    ("Yan sokak", (110, 120, 132), [(25.4, -13.4), (22.4, -17), (16.6, -17), (14.5, -13), (13.8, -7), (9.4, -3.6)], (14.5, -10), None, "kirmizi"),
    ("Seyir terası", (92, 112, 196), [(-26.0, 1.4), (-24.2, -2.8), (-17, -3.2), (-12, -0.6), (-6, 0.4)], (-17, -3), None, "mavi"),
]

# --- MASKELER VE KOT
def maske(b):
    m = np.zeros((NZ, NX), np.uint8)
    if isinstance(b, tuple): p, w = b; pts = np.array([q(*v) for v in egri(p, 24)], np.int32); cv2.polylines(m, [pts], False, 255, int(w * M)) if False else [cv2.line(m, tuple(map(int, a)), tuple(map(int, c)), 255, int(w * M)) for a, c in zip(pts[:-1], pts[1:])]
    else: cv2.fillPoly(m, [np.array([q(*v) for v in b], np.int32)], 255)
    return m > 0
def egri(p, n=16):
    p = [p[0]] + list(p) + [p[-1]]; o = []
    for i in range(1, len(p) - 2):
        a, b, c, f = map(np.array, p[i - 1:i + 3]); son = i == len(p) - 3
        for t in np.linspace(0, 1, n, endpoint=son): o.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - f) * t * t + (3 * b - a - 3 * c + f) * t ** 3)))
    return o
el = lambda r: cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (int(2 * r * M) | 1,) * 2)
XX, ZZ = np.meshgrid((np.arange(NX) + .5) / M + X0, (np.arange(NZ) + .5) / M + Z0)
yer = np.zeros((NZ, NX), bool); kot = np.zeros((NZ, NX), np.float32); tur = {}
for ad, b, k in PARCA:
    m = maske(b); tur[ad] = m; yer |= m
    if isinstance(k, tuple): (ax, az), h0, (bx, bz), h1 = k; L = (bx - ax) ** 2 + (bz - az) ** 2; v = np.clip(((XX - ax) * (bx - ax) + (ZZ - az) * (bz - az)) / L, 0, 1) * (h1 - h0) + h0; kot[m] = v[m]
    else: kot[m] = k
# Yapı köşeleri yuvarlanır: yürünen alan "kapatılır" (dış köşe), sonra "açılır" (iç köşe)
kapat = cv2.morphologyEx(yer.astype(np.uint8), cv2.MORPH_CLOSE, el(0.9)) > 0; ek = kapat & ~yer
if ek.any():
    _, et = cv2.distanceTransformWithLabels((~yer).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); yy, xx_ = np.where(yer); ara = np.zeros(et.max() + 1, np.float32); ara[et[yy, xx_]] = kot[yy, xx_]; kot[ek] = ara[et[ek]]
yer = kapat
KIYI = [(-35, 33.0), (-20, 32.4), (-9, 33.2), (12, 33.4), (24, 33.4), (31, 30.0), (35, 29.0)]
deniz = np.zeros((NZ, NX), np.uint8); cv2.fillPoly(deniz, [np.array([q(*v) for v in egri(KIYI, 20)] + [q(X1, Z1), q(X0, Z1)], np.int32)], 1); deniz = (deniz > 0) & ~yer
def siper_kose(s): t, x, z, w, d, h, a = s; a = math.radians(a); return [(x + u * w / 2 * math.cos(a) - v * d / 2 * math.sin(a), z + u * w / 2 * math.sin(a) + v * d / 2 * math.cos(a)) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
def siper_maske(s):
    m = np.zeros((NZ, NX), np.uint8)
    if s[0] in ("bufe", "kosk", "kule"): cv2.circle(m, q(s[1], s[2]), int(s[3] / 2 * M), 1, -1)
    else: cv2.fillPoly(m, [np.array([q(*v) for v in siper_kose(s)], np.int32)], 1)
    return m > 0

# --- ÖLÇÜM (0,25 m ızgara)
A_ = int(G * M); al = lambda m: m[A_ // 2::A_, A_ // 2::A_]
gy, gk = al(yer), al(kot).copy(); ustu = np.where(gy, gk, 99.0); engel = ~gy
for s in SIPER: m = al(siper_maske(s)); engel |= m; ustu = np.where(m & gy, gk + s[5], ustu)
if (dn := al(deniz)).any(): ustu[dn] = -2.0
bos = cv2.dilate(engel.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5))) == 0   # asker yarıçapı ~0,45 m
hz, hx = gy.shape; hucre = lambda x, z: (int((z - Z0) / G), int((x - X0) / G))
KOM = [(a, b, math.hypot(a, b) * G) for a in range(-2, 3) for b in range(-2, 3) if (a or b) and math.gcd(a, b) == 1]
def alan(kaynak):
    d = np.full((hz, hx), 1e9); y = []
    for c in kaynak: d[c] = 0; y.append((0.0, *c))
    heapq.heapify(y); D = d.tolist(); B = bos.tolist(); H = gk.tolist()
    while y:
        w, i, j = heapq.heappop(y)
        if w > D[i][j]: continue
        for a, b, l in KOM:
            u, v = i + a, j + b
            if 0 <= u < hz and 0 <= v < hx and B[u][v] and abs(H[u][v] - H[i][j]) < 0.75 * l + 0.03 and w + l < D[u][v] - 1e-9: D[u][v] = w + l; heapq.heappush(y, (w + l, u, v))
    return np.array(D)
gx, gz = np.meshgrid((np.arange(hx) + .5) * G + X0, (np.arange(hz) + .5) * G + Z0)
us_alan = {k: alan([hucre(*v)]) for k, v in US.items()}
bol_mask = {k: (np.hypot(gx - x, gz - z) < r) & bos for k, (x, z, r) in BOLGE.items()}; bol_alan = {k: alan(list(zip(*map(lambda a: a.tolist(), np.where(m))))) for k, m in bol_mask.items()}
ort = lambda d, t: float(np.mean([d[hucre(*p)] for p in DOGUS[t]]))
rapor = {}
for b in BOLGE: rapor[b] = {t: ort(bol_alan[b], t) for t in US}
_o = alan([hucre(1.0, 3.0)]); orta = {t: ort(_o, t) for t in US}; yol = {}
for ad, _, _, g, b, t in YOL:
    if b is None: continue
    c = hucre(*g); _g = alan([c]); yol[ad] = {k: ort(_g, k) + float(bol_alan[b][c]) for k in US}
fark = {b: abs(v["mavi"] - v["kirmizi"]) / max(v.values()) * 100 for b, v in rapor.items()}
# Görüş: göz 2,0 m, hedef başı 1,9 m; kot ve alçak siperler hesaba katılır
nok = [(i, j) for i in range(1, hz, 4) for j in range(1, hx, 4) if bos[i, j]]; Q = np.array(nok); u = np.linspace(0, 1, 200)[None]; hat = []
def gorur(a, C):
    b = Q[C]; I = np.round(a[0] + (b[:, :1] - a[0]) * u).astype(int); J = np.round(a[1] + (b[:, 1:] - a[1]) * u).astype(int); h = gk[a[0], a[1]] + 2.0 + (gk[b[:, 0], b[:, 1]] + 1.9 - gk[a[0], a[1]] - 2.0)[:, None] * u; return (ustu[I, J] < h).all(1)
for i, a in enumerate(Q):
    k = i + 1 + np.where(np.hypot(*(Q[i + 1:] - a).T) * G > 30)[0]
    if len(k): g = gorur(a, k); hat += [(float(np.hypot(*(Q[c] - a)) * G), i, int(c)) for c in k[g]]
hat.sort(reverse=True); secme = []; nk = lambda i: (float(X0 + (Q[i][1] + .5) * G), float(Z0 + (Q[i][0] + .5) * G))
for d, a, b in hat:
    p, r = np.array(nk(a)), np.array(nk(b))
    if all(min(np.hypot(*(p - c)) + np.hypot(*(r - e)), np.hypot(*(p - e)) + np.hypot(*(r - c))) > 16 for _, c, e in secme): secme.append((d, p, r))
    if len(secme) > 7: break
# Doğuş: her üste 16 nokta (en az 1,7 m ara); iki takımın doğuşları birbirini görmemeli
ici = {t: sum(bool(bos[hucre(*p)]) for p in v) for t, v in DOGUS.items()}; gor = 0; us_g = 0
for t, o in (("mavi", "kirmizi"),):
    for p in DOGUS[t]:
        for r in DOGUS[o]:
            a, b = hucre(*p), hucre(*r); L = np.linspace(0, 1, 260); I = np.round(a[0] + (b[0] - a[0]) * L).astype(int); J = np.round(a[1] + (b[1] - a[1]) * L).astype(int); gor += bool((ustu[I, J] < gk[a] + 2 + (gk[b] - .1 - gk[a]) * L).all())
um = {"mavi": [i for i, c in enumerate(nok) if al(tur["mavi_us"])[c]], "kirmizi": [i for i, c in enumerate(nok) if al(tur["kirmizi_us"])[c]]}
for i in um["mavi"]: us_g += int(gorur(Q[i], np.array(um["kirmizi"])).sum())
ulas = np.isfinite(us_alan["mavi"]) & (us_alan["mavi"] < 1e8); print("bölge", {k: {t: round(v, 1) for t, v in r.items()} for k, r in rapor.items()}, "fark %", {k: round(v, 1) for k, v in fark.items()}); print("orta", {k: round(v, 1) for k, v in orta.items()})
for k, v in yol.items(): print(f"  {k}: mavi {v['mavi']:.1f} m, kırmızı {v['kirmizi']:.1f} m")
for d, a, b in secme: print(f"  görüş {d:.1f} m: ({a[0]:.0f},{a[1]:.0f}) - ({b[0]:.0f},{b[1]:.0f})")
print("doğuş noktası", ici, "birbirini gören doğuş", gor, "üs alanları arası görüş", us_g, "| ulaşılmayan boş alan m2", round((bos & ~ulas).sum() * G * G, 1), "| yürünen", round(gy.sum() * G * G))
json.dump(dict(parca=[(a, b, k) for a, b, k in PARCA], siper=SIPER, bolge=BOLGE, us=US, dogus=DOGUS, olcum=dict(bolge=rapor, fark=fark, orta=orta, yol=yol, hat=[(d, a.tolist(), b.tolist()) for d, a, b in secme])), open(KOK / "plan2.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
if "ham" in __import__("sys").argv:   # hızlı bakış: kot, siper, görüş hatları
    h = np.where(gy, gk, -1); im = np.zeros((hz, hx, 3), np.uint8); im[:] = 90; im[gy] = np.stack([200 + 18 * gk[gy], 215 - 8 * gk[gy], 235 - 38 * gk[gy]], 1).clip(0, 255); im[engel & gy] = (40, 60, 80); im[al(deniz)] = (90, 160, 200); im = cv2.resize(im, None, fx=4, fy=4, interpolation=cv2.INTER_NEAREST); k = lambda p: (int((p[0] - X0) * 16), int((p[1] - Z0) * 16))
    for d, a, b in secme: cv2.line(im, k(a), k(b), (220, 40, 40), 1)
    for v in DOGUS.values(): [cv2.circle(im, k(p), 4, (0, 0, 0), -1) for p in v]
    for x, z, r in BOLGE.values(): cv2.circle(im, k((x, z)), int(r * 16), (0, 120, 0), 2)
    Image.fromarray(im).save(KOK / "cikti/plan2_ham.png")

if "olc" in __import__("sys").argv: raise SystemExit
# --- ÇİZİM
W, H, S = 2240, 1700, 20; OX, OY = 40, 150; KS = M // S
f_ = lambda b, k=True: ImageFont.truetype("C:/Windows/Fonts/" + ("seguisb.ttf" if k else "segoeui.ttf"), b * KS)
p_ = lambda x, z: ((x - X0) * M, (z - Z0) * M)
im = np.full((NZ, NX, 3), (246, 247, 248), np.float32); cer = np.zeros((NZ, NX), np.uint8); cv2.rectangle(cer, q(-34.6, -36.4), q(34.6, 36), 1, -1); cer = cv2.morphologyEx(cer, cv2.MORPH_OPEN, cv2.resize(el(2.5), None, fx=1, fy=1)) > 0
yapi = cer & ~yer & ~deniz; im[deniz] = (150, 205, 228)
RK = np.array([(0, 255, 255, 255), (1, 250, 244, 232), (1.2, 249, 240, 224), (2, 248, 230, 204), (3, 246, 216, 178)], np.float32)
for c in range(3): im[..., c][yer] = np.interp(kot[yer], RK[:, 0], RK[:, c + 1])
g = cv2.GaussianBlur(np.roll(yapi.astype(np.float32), (14, 10), (0, 1)), (0, 0), 14)[..., None] * 0.30; im = np.where(yer[..., None], im * (1 - g) + np.array((110, 125, 140)) * g, im)
n, et = cv2.connectedComponents(yapi.astype(np.uint8)); im[yapi] = (208, 214, 220); renkli = et == et[q(5, -14)[1], q(5, -14)[0]]; im[renkli & yapi] = (38, 172, 166)
ic = cv2.erode(yapi.astype(np.uint8), el(0.55)) > 0; im[ic & yapi] = (222, 227, 232); im[ic & renkli] = (64, 190, 184)
ks = np.zeros((NZ, NX), np.uint8); d0 = np.abs(np.diff(kot, axis=0)) > .25; d1 = np.abs(np.diff(kot, axis=1)) > .25; ks[:-1] |= (d0 & yer[1:] & yer[:-1]); ks[:, :-1] |= (d1 & yer[:, 1:] & yer[:, :-1]); im[cv2.dilate(ks, el(0.09)) > 0] = (150, 112, 70)
im = Image.fromarray(im.clip(0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
for ad, b, k in PARCA:   # basamak çizgileri ve rampa okları
    if not isinstance(k, tuple) or ad == "yan_rampa_": continue
    (ax, az), h0, (bx, bz), h1 = k; xs, zs = [v[0] for v in b], [v[1] for v in b]; x0, x1, z0, z1 = min(xs), max(xs), min(zs), max(zs); yat = abs(bx - ax) > abs(bz - az)
    if "rampa" in ad:
        for i in range(3):
            u = (i + 1) / 4; as_ = 1 if h1 < h0 else -1
            if yat: cx, cz = x0 + (x1 - x0) * u, (z0 + z1) / 2; s = as_ * (1 if bx > ax else -1); L = [(cx - s * .5, cz - 1.3), (cx + s * .5, cz), (cx - s * .5, cz + 1.3)]
            else: cx, cz = (x0 + x1) / 2, z0 + (z1 - z0) * u; s = as_ * (1 if bz > az else -1); L = [(cx - 1.3, cz - s * .5), (cx, cz + s * .5), (cx + 1.3, cz - s * .5)]
            d.line([p_(*v) for v in L], fill=(196, 160, 116), width=7, joint="curve")
    else:
        e = np.arange((x0 if yat else z0) + .25, x1 if yat else z1, .5)
        for v in e: d.line([p_(v, z0 + .1), p_(v, z1 - .1)] if yat else [p_(x0 + .1, v), p_(x1 - .1, v)], fill=(178, 146, 108), width=4)
for v, c in zip((DOGUS["mavi"], DOGUS["kirmizi"]), ((36, 92, 176), (196, 44, 44))):
    for x, z in v: a, b = p_(x, z); d.ellipse([a - 9, b - 9, a + 9, b + 9], fill=c)
kat = Image.new("RGBA", im.size, (0, 0, 0, 0)); e = ImageDraw.Draw(kat)
for (ad, (x, z, r)), c in zip(BOLGE.items(), ((228, 120, 30), (228, 120, 30))): a, b = p_(x, z); R = r * M; e.ellipse([a - R, b - R, a + R, b + R], fill=c + (50,), outline=c + (255,), width=8)
def yol_ciz(c, p, w=.85):
    v = [p_(*k) for k in egri(p, 26)]; w *= M
    for k in v: e.ellipse([k[0] - w / 2, k[1] - w / 2, k[0] + w / 2, k[1] + w / 2], fill=c + (225,))
    e.line(v, fill=c + (225,), width=int(w), joint="curve"); (x0, y0), (x1, y1) = v[-8], v[-1]; L = math.hypot(x1 - x0, y1 - y0); ux, uy = (x1 - x0) / L, (y1 - y0) / L; e.polygon([(x1 + ux * 44, y1 + uy * 44), (x1 - uy * 38, y1 + ux * 38), (x1 + uy * 38, y1 - ux * 38)], fill=c + (255,))
for ad, c, p, *_ in YOL: yol_ciz(c, p)
im = Image.alpha_composite(im.convert("RGBA"), kat).convert("RGB"); d = ImageDraw.Draw(im)
for s in SIPER:
    t_, x, z, w, h_, h, a = s; c = (48, 62, 78) if h > 2 else (106, 156, 96) if t_ == "saksi" else (120, 190, 220)
    if t_ in ("bufe", "kosk", "kule"): a_, b_ = p_(x, z); R = w / 2 * M; d.ellipse([a_ - R, b_ - R, a_ + R, b_ + R], fill=c)
    else: d.polygon([p_(*v) for v in siper_kose(s)], fill=c)
D, a, b = secme[0]; N = 34
for i in range(0, N, 2): u, v = i / N, (i + 1) / N; d.line([p_(*(a + (b - a) * u)), p_(*(a + (b - a) * v))], fill=(20, 24, 32), width=7)
for k in (a, b): x, y = p_(*k); d.ellipse([x - 13, y - 13, x + 13, y + 13], fill=(20, 24, 32))
def et(x, z, s, b=17, c=(44, 58, 72), zemin=(255, 255, 255), kalin=True):
    k = d.textbbox(p_(x, z), s, font=f_(b, kalin), anchor="mm")
    if zemin: d.rounded_rectangle([k[0] - 14, k[1] - 8, k[2] + 14, k[3] + 8], 14, fill=zemin)
    d.text(p_(x, z), s, font=f_(b, kalin), fill=c, anchor="mm")
tr = lambda v, n=1: f"{v:.{n}f}".replace(".", ",")
def yuvarlak(x, z, s, c, r=1.15, b=26): a_, b_ = p_(x, z); R = r * M; d.ellipse([a_ - R, b_ - R, a_ + R, b_ + R], fill=c, outline="white", width=7); d.text((a_, b_ - 2), s, font=f_(b), fill="white", anchor="mm")
NO = {"Rampa": (22.5, 7), "Teras yolu": (28.6, 19.6), "Bağlantı": (7.1, 8.6), "Sahil yolu": (-14.0, 26.0), "Mahalle yolu": (17.2, -27.4), "Kısa yol": (-9.6, -12.4), "Çarşı yolu": (-28.6, -4.6), "Yan sokak": (17.6, -17.2), "Seyir terası": (-17.4, -3.2)}
for i, (ad, c, *_) in enumerate(YOL): yuvarlak(*NO[ad], str(i + 1), c)
yuvarlak(-0.4, 29.0, "A", (228, 120, 30), 1.9, 46); yuvarlak(-13.6, -28.6, "B", (228, 120, 30), 1.9, 46)
et(-3.8, 3.9, "ORTA MEYDAN", 20); et(-26.2, 4.9, "MAVİ ÜS", 20, (255, 255, 255), (36, 92, 176)); et(25.3, -15.2, "KIRMIZI ÜS", 20, (255, 255, 255), (196, 44, 44))
et(5.0, -15.2, "Renkli yapı", 16, (255, 255, 255), None); et(5.0, -14.0, "(yön bulmak için)", 14, (255, 255, 255), None, False); et(12, 34.6, "MARMARA DENİZİ", 24, (30, 96, 130), None)
for x, z, s in ((-29.6, 1.6, "0"), (14.6, -4.4, "0"), (-2.2, -17.0 - 12.6, "0"), (-17.4, -8.4, "+2"), (-5.0, -8.9, "+1,2"), (8.0, 31.2, "+1"), (24.4, -0.6, "+3"), (29.6, 11.6, "+3"), (11.4, -28.9, "+3"), (13.4, -18.7, "+3")): et(x, z, s, 15, (140, 92, 40), (255, 250, 240))
m = a * .5 + b * .5; et(m[0] + 0.4, m[1] - 1.5, f"en uzun hat {tr(D, 0)} m", 15, (255, 255, 255), (20, 24, 32))
son = Image.new("RGB", (W, H), (246, 247, 248)); son.paste(im.resize((NX // KS, NZ // KS), Image.LANCZOS), (OX, OY)); d = ImageDraw.Draw(son)
F = lambda b, k=True: ImageFont.truetype("C:/Windows/Fonts/" + ("seguisb.ttf" if k else "segoeui.ttf"), b); K1, K2 = (30, 44, 58), (92, 106, 120)
d.text((60, 30), "MARMARA", font=F(58), fill=K1); d.text((400, 38), "2045 kıyı mahallesi, yeni plan", font=F(28), fill=K1); d.text((400, 74), "70 x 70 m (deniz hariç) · iki bölge · bütün yollar üstü açık", font=F(23, False), fill=K2)
x = 1490; y = 40; d.text((x, y), "Bölgeye varış (koşarak)", font=F(30), fill=K1); y += 50
for i, s in enumerate(("Mavi üs", "Kırmızı üs", "Fark")): d.text((x + 300 + i * 140, y), s, font=F(21), fill=((36, 92, 176), (196, 44, 44), K2)[i], anchor="ma")
for ad, v, fr in (("A bölgesi", rapor["A"], fark["A"]), ("B bölgesi", rapor["B"], fark["B"]), ("Orta meydan", orta, abs(orta["mavi"] - orta["kirmizi"]) / max(orta.values()) * 100)):
    y += 38; d.text((x, y), ad, font=F(24), fill=K1)
    for i, s in enumerate((f"{tr(v['mavi'] / KOSU)} sn", f"{tr(v['kirmizi'] / KOSU)} sn", f"%{tr(fr)}")): d.text((x + 300 + i * 140, y), s, font=F(24, False), fill=K1, anchor="ma")
y += 44; d.text((x, y), f"Koşu {tr(KOSU)} m/sn. Deparla süreler yaklaşık %28 kısalır.", font=F(19, False), fill=K2); y += 50; d.text((x, y), "Yollar", font=F(30), fill=K1); y += 50
ACIK = {"Rampa": ("A'nın ana girişi. Geniş, açık iniş.",), "Teras yolu": ("Rampanın yanında, bir kat yukarıda. Üstü açık;", "balkondan A'ya bakar, basamakla iner."), "Bağlantı": ("Ortadan A'ya kısa yol. Yanındaki merdiven", "A'yı gören bakış köşesine çıkar."), "Sahil yolu": ("Deniz kenarından A'ya, sonunda geniş basamak.",), "Mahalle yolu": ("Uzun ve dar sokak. B'ye yüksek setten iner.",), "Kısa yol": ("Ortanın kenarındaki yüksek yürüyüş yolundan", "B'ye; ağzında iki açıklık var."), "Çarşı yolu": ("Dükkânlı sokak. B'ye bir kapıdan girer,", "yanında bölgeyi gören pencere var."), "Yan sokak": ("Kırmızı üsten ortaya dolanarak iner.",), "Seyir terası": ("Mavi üsten ortaya; bütün meydanı görür.",)}
for i, (ad, c, _, _, bol, tk) in enumerate(YOL):
    d.ellipse([x, y, x + 40, y + 40], fill=c); d.text((x + 20, y + 18), str(i + 1), font=F(23), fill="white", anchor="mm"); d.text((x + 54, y + 2), ad, font=F(25), fill=K1)
    if bol: s = " / ".join(f"{'mavi' if t == 'mavi' else 'kırmızı'} {tr(yol[ad][t] / KOSU)} sn" for t in ([tk] if tk else US)) + f" → {bol}"; d.text((W - 40, y + 5), s, font=F(20), fill=K2, anchor="ra")
    y += 38
    for s in ACIK[ad]: d.text((x + 54, y), s, font=F(21, False), fill=K2); y += 27
    y += 17
y += 6; d.text((x, y), "İşaretler", font=F(30), fill=K1); y += 50
for i, (c, s) in enumerate((((48, 62, 78), "boydan siper"), ((106, 156, 96), "alçak yeşil siper"), ((120, 190, 220), "pencere açıklığı"), ((178, 146, 108), "basamak / rampa"), ((20, 24, 32), f"en uzun nişan hattı: {tr(D, 0)} m"), ((228, 120, 30), "ele geçirme bölgesi"))):
    a_, b_ = x + (i % 2) * 340, y + (i // 2) * 38; d.rounded_rectangle([a_, b_ + 4, a_ + 32, b_ + 24], 6, fill=c); d.text((a_ + 44, b_ - 1), s, font=F(21, False), fill=K1)
y += 122; d.text((x, y), "+1, +2, +3: zeminden yükseklik (metre). Noktalar: 16'şar doğuş yeri;", font=F(19, False), fill=K2); d.text((x, y + 26), "iki takımın doğuş yerleri birbirini görmez.", font=F(19, False), fill=K2)
d.line([OX + 40, OY + 1512, OX + 40 + 200, OY + 1512], fill=K1, width=4); d.text((OX + 254, OY + 1512), "10 m", font=F(20), fill=K1, anchor="lm"); d.text((OX + 340, OY + 1512), "Kuzey yukarıda", font=F(20, False), fill=K1, anchor="lm")
son.save(KOK.parent / "resimler/plan2.jpg", quality=93)
