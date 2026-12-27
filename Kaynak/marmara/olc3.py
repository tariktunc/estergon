"""Bitmiş modeli ölçer: cikti/carpisma.json'daki gerçek çarpışma kutularıyla varış, denge, görüş hattı, geçiş genişliği. python -X utf8 olc3.py"""
import json, math, heapq, pathlib, ast, re, numpy as np, cv2
KOK = pathlib.Path(__file__).parent; G = 0.125; X0, X1, Z0, Z1 = -35.0, 35.0, -36.0, 34.0; nx, nz = int((X1 - X0) / G), int((Z1 - Z0) / G)
kay = (KOK / "plan2.py").read_text(encoding="utf-8"); al = lambda ad: ast.literal_eval(re.search(rf"^{ad} = (\[.*?^\]|\{{.*?\}})$", kay, re.S | re.M).group(1))
YOL = al("YOL"); BOLGE = al("BOLGE"); d_ = json.loads((KOK / "plan2.json").read_text(encoding="utf-8")); DOGUS = d_["dogus"]; DOGUS["kirmizi"] = [[x, z - 0.8] for x, z in DOGUS["kirmizi"]]
xx, zz = np.meshgrid((np.arange(nx) + .5) * G + X0, (np.arange(nz) + .5) * G + Z0); kot = np.full((nz, nx), -5.0); kutu = json.loads((KOK / "cikti/carpisma.json").read_text(encoding="utf-8"))
def coz(k): c, b, e = np.array(k["merkez"]), np.array(k["boyut"]) / 2, np.array(k["eksenler"]).reshape(3, 3); return c, b, e, xx - c[0], zz - c[2]
for k in kutu:
    if k["ad"] == "Zemin": c, b, e, dx, dz = coz(k); ic = (abs(dx * e[0, 0] + dz * e[0, 2]) <= b[0]) & (abs(dx * e[2, 0] + dz * e[2, 2]) <= b[2]); kot = np.where(ic, np.maximum(kot, c[1] + b[1]), kot)
for k in kutu:
    if k["ad"] == "Rampa":   # eğik düzlemin üst yüzü
        c, b, e, dx, dz = coz(k); u = e[1]; p = c + u * b[1]; y = p[1] - ((xx - p[0]) * u[0] + (zz - p[2]) * u[2]) / u[1]; q = np.stack([xx - p[0], y - p[1], zz - p[2]], -1); ic = (abs(q @ e[0]) <= b[0]) & (abs(q @ e[2]) <= b[2]); kot = np.where(ic, np.maximum(kot, y), kot)
engel = kot < -1; ust = np.where(kot < -1, -1.3, kot)
for k in kutu:
    if k["ad"] in ("Zemin", "Rampa"): continue
    c, b, e, dx, dz = coz(k); ic = (abs(dx * e[0, 0] + dz * e[0, 2]) <= b[0]) & (abs(dx * e[2, 0] + dz * e[2, 2]) <= b[2]); y0, y1 = c[1] - b[1], c[1] + b[1]; engel |= ic & (y1 > kot + 0.3) & (y0 < kot + 2.1)
    if k["ad"] not in ("Sinir", "Korkuluk", "Direk", "Cam"): ust = np.where(ic, np.maximum(ust, y1), ust)
mes = cv2.distanceTransform((~engel).astype(np.uint8), cv2.DIST_L2, 5) * G; bos = mes > 0.45; hu = lambda x, z: (int((z - Z0) / G), int((x - X0) / G))
s2 = 2; B_ = bos[::s2, ::s2]; H_ = kot[::s2, ::s2]; g2 = G * s2; hz, hx = B_.shape; h2 = lambda x, z: (int((z - Z0) / g2), int((x - X0) / g2)); KOM = [(a, b, math.hypot(a, b) * g2) for a in range(-2, 3) for b in range(-2, 3) if (a or b) and math.gcd(a, b) == 1]
def alan(kay):
    D = np.full((hz, hx), 1e9).tolist(); y = [(0.0, *c) for c in kay]; B, H = B_.tolist(), H_.tolist()
    for c in kay: D[c[0]][c[1]] = 0
    heapq.heapify(y)
    while y:
        w, i, j = heapq.heappop(y)
        if w > D[i][j]: continue
        for a, b, l in KOM:
            u, v = i + a, j + b
            if 0 <= u < hz and 0 <= v < hx and B[u][v] and abs(H[u][v] - H[i][j]) < 0.75 * l + 0.05 and w + l < D[u][v] - 1e-9: D[u][v] = w + l; heapq.heappush(y, (w + l, u, v))
    return np.array(D)
X2, Z2 = xx[::s2, ::s2], zz[::s2, ::s2]; ort = lambda D, t: float(np.mean([D[h2(*p)] for p in DOGUS[t]])); sonuc = {}
for ad, (x, z, r) in BOLGE.items(): D = alan(list(zip(*map(lambda a: a.tolist(), np.where((np.hypot(X2 - x, Z2 - z) < r) & B_))))); sonuc[ad + " bölgesi"] = {t: ort(D, t) for t in DOGUS}; D0 = D
D = alan([h2(1.0, 3.0)]); sonuc["Orta meydan"] = {t: ort(D, t) for t in DOGUS}
for k, v in sonuc.items(): a, b = v["mavi"], v["kirmizi"]; print(f"{k}: mavi {a:.1f} m {a/5.6:.1f} sn, kırmızı {b:.1f} m {b/5.6:.1f} sn, fark %{abs(a-b)/max(a,b)*100:.1f}")
print("doğuş açık", {t: sum(bool(B_[h2(*p)]) for p in v) for t, v in DOGUS.items()}, "yürünen m2", round((~engel & (D[np.minimum(np.arange(nz) // s2, hz - 1)][:, np.minimum(np.arange(nx) // s2, hx - 1)] < 1e8)).sum() * G * G)); erisilmez = B_ & (D > 1e8); n, et, st, ce = cv2.connectedComponentsWithStats(erisilmez.astype(np.uint8))
for i in range(1, n):
    if st[i, 4] * g2 * g2 > 1: print("  ulaşılmayan", round(st[i, 4] * g2 * g2, 1), "m2", (round(X0 + ce[i][0] * g2, 1), round(Z0 + ce[i][1] * g2, 1)))
def egri(p, n=20):
    p = [p[0]] + list(p) + [p[-1]]; o = []
    for i in range(1, len(p) - 2):
        a, b, c, f = map(np.array, p[i - 1:i + 3])
        for t in np.linspace(0, 1, n, endpoint=i == len(p) - 3): o.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - f) * t * t + (3 * b - a - 3 * c + f) * t ** 3)))
    return o
gen = {}   # her yolun en dar yeri: yol çizgisinin 3,6 m çevresinde en geniş koridor
for ad, _, p, *_ in YOL:
    e = egri(p); L = np.ones((nz, nx), np.uint8); [cv2.line(L, hu(*a)[::-1], hu(*b)[::-1], 0, 1) for a, b in zip(e[:-1], e[1:])]; kor = cv2.distanceTransform(L, cv2.DIST_L2, 5) * G < 3.6; m = np.where(kor, mes, 0); yakin = lambda q: (lambda M: np.unravel_index(np.argmax(M), M.shape))(np.where(np.hypot(xx - q[0], zz - q[1]) < 2.6, m, 0)); a, b = yakin(e[0]), yakin(e[-1]); D = {a: m[a]}; y = [(-m[a], a)]; ata = {}
    while y:
        w, c = heapq.heappop(y); w = -w
        if c == b: break
        for i, j in ((0, 1), (1, 0), (0, -1), (-1, 0)):
            u = (c[0] + i, c[1] + j)
            if 0 <= u[0] < nz and 0 <= u[1] < nx and m[u] > 0.2 and abs(kot[u] - kot[c]) < 0.3 and min(w, m[u]) > D.get(u, 0): D[u] = min(w, m[u]); ata[u] = c; heapq.heappush(y, (-D[u], u))
    c = b; dar = (9, None)
    while c in ata: dar = min(dar, (float(m[c]), c)); c = ata[c]
    gen[ad] = 2 * dar[0]; ad == "Çarşı yolu" and cv2.imwrite(str(KOK / "cikti/_kor.png"), (m * 60).clip(0, 255).astype(np.uint8)); print(f"  {ad}: en dar {2*dar[0]:.1f} m", (round(X0 + dar[1][1] * G, 1), round(Z0 + dar[1][0] * G, 1)) if dar[1] else "YOL YOK")
# Görüş hatları: göz 2,0, hedef 1,9 m; cam korkuluk görüşü kesmez
q = 8; er = D0[np.minimum(np.arange(nz) // s2, hz - 1)][:, np.minimum(np.arange(nx) // s2, hx - 1)] < 1e8; Q = np.array([(i, j) for i in range(2, nz, q) for j in range(2, nx, q) if bos[i, j] and er[i, j]]); u = np.linspace(0, 1, 420)[None]; hat = []
def gorur(a, C): I = np.round(a[0] + (C[:, :1] - a[0]) * u).astype(int); J = np.round(a[1] + (C[:, 1:] - a[1]) * u).astype(int); h = kot[a[0], a[1]] + 2 + (kot[C[:, 0], C[:, 1]] + 1.9 - kot[a[0], a[1]] - 2)[:, None] * u; return (ust[I, J] < h).all(1)
for i, a in enumerate(Q):
    k = i + 1 + np.where(np.hypot(*(Q[i + 1:] - a).T) * G > 34)[0]
    if len(k): g = gorur(a, Q[k]); hat += [(float(np.hypot(*(Q[c] - a)) * G), i, int(c)) for c in k[g]]
hat.sort(reverse=True); sec = []; f = lambda i: (float(X0 + Q[i][1] * G), float(Z0 + Q[i][0] * G))
for d, a, b in hat:
    p, r = np.array(f(a)), np.array(f(b))
    if all(min(np.hypot(*(p - c)) + np.hypot(*(r - e)), np.hypot(*(p - e)) + np.hypot(*(r - c))) > 14 for _, c, e in sec): sec.append((d, p, r))
    if len(sec) > 9: break
for d, a, b in sec: print(f"  görüş {d:.1f} m: ({a[0]:.0f},{a[1]:.0f}) - ({b[0]:.0f},{b[1]:.0f})")
g = sum(int(gorur(np.array(hu(*p)), np.array([hu(*r) for r in DOGUS["kirmizi"]])).sum()) for p in DOGUS["mavi"]); print("birbirini gören doğuş", g); (KOK / "olcum3.json").write_text(json.dumps(dict(varis=sonuc, genislik=gen, hat=[(d, a.tolist(), b.tolist()) for d, a, b in sec], gorus=g), ensure_ascii=False), encoding="utf-8")
im = np.full((nz, nx, 3), 90, np.uint8); m = ~engel; im[m] = np.stack([200 + 18 * kot[m], 215 - 8 * kot[m], 235 - 38 * kot[m]], 1).clip(0, 255); im = cv2.resize(im[..., ::-1], None, fx=2, fy=2, interpolation=cv2.INTER_NEAREST)
for d, a, b in sec: cv2.line(im, tuple(int(2 * v) for v in hu(*a)[::-1]), tuple(int(2 * v) for v in hu(*b)[::-1]), (40, 40, 220), 1)
cv2.imwrite(str(KOK / "cikti/olc3.png"), im)
