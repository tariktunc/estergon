"""Düzeni ızgaraya çevirir, yolları ve görüş hatlarını ölçer."""
import numpy as np, cv2, heapq, math
import duzen as d
S = 8                               # ölçüm ızgarası: metrede 8 kare
def px(p, s): return np.array([[(x + d.W / 2) * s, (z + d.D / 2) * s] for x, z in p])
def kutu(x, z, w, b, a):
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); return [(x + u * c - v * s, z + u * s + v * c) for u, v in ((-w/2, -b/2), (w/2, -b/2), (w/2, b/2), (-w/2, b/2))]
def doldur(m, p, s): cv2.fillPoly(m, [np.round(px(p, s) * 16).astype(np.int32)], 255, cv2.LINE_AA, 4)
def acik(s):
    m = np.zeros((d.D * s, d.W * s), np.uint8)
    for p in d.ACIK.values(): doldur(m, p, s)
    m = cv2.threshold(m, 127, 255, 0)[1]; r = int(d.R * s); k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * r + 1, 2 * r + 1)); q = cv2.copyMakeBorder(m, 3*r, 3*r, 3*r, 3*r, cv2.BORDER_CONSTANT, value=0)
    q = cv2.morphologyEx(cv2.morphologyEx(q, cv2.MORPH_CLOSE, k), cv2.MORPH_OPEN, k); return q[3*r:-3*r, 3*r:-3*r]
def kanat(a, b, w):
    v = np.array(b) - a; v = v / np.linalg.norm(v); n = np.array([-v[1], v[0]]) * w / 2; return [tuple(np.array(a) + n), tuple(np.array(b) + n), tuple(np.array(b) - n), tuple(np.array(a) - n)]
def engel(s, h):
    m = np.zeros((d.D * s, d.W * s), np.uint8)
    for a, b, w in d.KANAT: doldur(m, kanat(a, b, w), s)
    if h == 0:
        for a, b, w in d.KENAR: doldur(m, kanat(a, b, w), s)
    for a, b, *_ in d.KAPI:
        v = (np.array(b, float) - a) / math.dist(a, b)
        for c in (np.array(a) + v * .02, np.array(b) - v * .52): doldur(m, kanat(tuple(c), tuple(c + v * .5), .95), s)
    for q in d.SIPER:
        if q[6] >= h: doldur(m, kutu(*q[1:6]), s)
    return m > 127
A = acik(S) > 127; YURU = A & ~engel(S, 0)
r = 0.43 * S; K = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * round(r) + 1,) * 2)
q = cv2.erode(np.pad(YURU, 8).astype(np.uint8), K)[8:-8, 8:-8] > 0; GOR = A.copy()
for x0, z0, x1, z1 in d.PENCERE: GOR[int((z0 + d.D/2)*S):int((z1 + d.D/2)*S), int((x0 + d.W/2)*S):int((x1 + d.W/2)*S)] = True
GOR &= ~engel(S, 2.0)
def ij(p): return int((p[1] + d.D / 2) * S), int((p[0] + d.W / 2) * S)
def xy(n): return (n[1] + .5) / S - d.W / 2, (n[0] + .5) / S - d.D / 2
def bos(a, b, g):
    n = int(math.dist(a, b) * S * 1.5) + 2; t = np.linspace(0, 1, n); return g[((a[1] + (b[1]-a[1])*t + d.D/2) * S).astype(int).clip(0, d.D*S-1), ((a[0] + (b[0]-a[0])*t + d.W/2) * S).astype(int).clip(0, d.W*S-1)].all()
N = [(a, b, math.hypot(a, b)) for a in range(-2, 3) for b in range(-2, 3) if math.gcd(a, b) == 1]
def yol(a, b, yasak=None):
    g = q.copy()
    for y in yasak or []: g[ij((y[0], y[1]))[0]:ij((y[2], y[3]))[0], ij((y[0], y[1]))[1]:ij((y[2], y[3]))[1]] = False
    s, e = ij(a), ij(b); D = np.full(g.shape, 1e9); P = {}; D[s] = 0; h = [(0, s)]
    while h:
        v, n = heapq.heappop(h)
        if n == e: break
        if v > D[n]: continue
        for u, w, l in N:
            m = (n[0] + u, n[1] + w)
            if 0 <= m[0] < g.shape[0] and 0 <= m[1] < g.shape[1] and g[m] and g[n[0] + (u + (u > 0)) // 2, n[1] + (w + (w > 0)) // 2] and v + l < D[m]: D[m] = v + l; P[m] = n; heapq.heappush(h, (v + l, m))
    if D[e] > 1e8: return None, []
    c = [e]
    while c[-1] != s: c.append(P[c[-1]])
    c = [xy(n) for n in c[::-1]]; o = [c[0]]; i = 0        # ip çekme
    while i < len(c) - 1:
        j = len(c) - 1
        while j > i + 1 and not bos(c[i], c[j], g): j = max(i + 1, j - max(1, (j - i) // 12))
        o.append(c[j]); i = j
    return sum(math.dist(x, y) for x, y in zip(o, o[1:])), o
def hatlar(adim=1.0, alt=30):
    P = [(x, z) for x in np.arange(1 - d.W / 2, d.W / 2 - .9, adim) for z in np.arange(1 - d.D / 2, d.D / 2 - .9, adim) if q[ij((x, z))]]
    P = np.array(P); i, j = np.triu_indices(len(P), 1); L = np.hypot(*(P[i] - P[j]).T); k = L > alt; i, j, L = i[k], j[k], L[k]; t = np.linspace(0, 1, 400)[None]; iyi = []
    for a in range(0, len(i), 20000):
        p, r_ = P[i[a:a+20000]], P[j[a:a+20000]]; X = p[:, :1] + (r_[:, :1] - p[:, :1]) * t; Z = p[:, 1:] + (r_[:, 1:] - p[:, 1:]) * t; iyi.append(GOR[((Z + d.D/2) * S).astype(int), ((X + d.W/2) * S).astype(int)].all(1))
    iyi = np.concatenate(iyi); o = sorted(zip(L[iyi], map(tuple, P[i[iyi]]), map(tuple, P[j[iyi]])), key=lambda v: -v[0]); return o, len(P) * adim * adim
def uzun(p): return p[0] > 21 and p[1] > -14.5
def merkez(b): return d.VARIS[b]
def yollar():
    o = []
    for ad, t, b, u in d.YOLLAR:
        n = [d.US[t], *u, merkez(b)]; L, C = 0, []
        for a, c in zip(n, n[1:]): l, p = yol(a, c); L += l; C += p
        o.append((ad, t, b, L, C))
    return o
def yerinde(C, m):
    for a, b in zip(C, C[1:]):
        l = math.dist(a, b)
        if m <= l: return a[0] + (b[0]-a[0])*m/max(l, 1e-6), a[1] + (b[1]-a[1])*m/max(l, 1e-6)
        m -= l
    return C[-1]
def temas(C1, C2, hiz=7.8):
    """İki yolda aynı anda deparla koşanların birbirini ilk gördüğü an ve yerleri"""
    for i in range(400):
        a, b = yerinde(C1, i * .05 * hiz), yerinde(C2, i * .05 * hiz)
        if bos(a, b, GOR): return i * .05, a, b
if __name__ == "__main__":
    Y = yollar()
    for y in Y: print("  %-10s %s > %s %.1f m, depar %.1f sn, koşu %.1f sn" % (*y[:4], y[3]/7.8, y[3]/5.6))
    for a in Y:
        for b in Y:
            if a[1] == "kirmizi" and b[1] == "mavi": t = temas(a[4], b[4]); print("  temas", a[0], "-", b[0], t and ("%.1f sn" % t[0], [tuple(round(float(c)) for c in p) for p in t[1:]]))
    for b, (x, z, _) in d.BOLGE.items():
        c = merkez(b)
        R_ = {t: yol(u, c)[0] for t, u in d.US.items()}; m, k = R_["mavi"], R_["kirmizi"]
        print(b, "kırmızı %.1f m %.1f/%.1f sn, mavi %.1f m %.1f/%.1f sn, fark %%%.1f" % (k, k/7.8, k/5.6, m, m/7.8, m/5.6, abs(m-k)/max(m, k)*100))
    o, al = hatlar(); print("yürünen alan %.0f m2" % al); g = []
    for v in o:
        if all(math.dist(v[1], w[1]) + math.dist(v[2], w[2]) > 14 for w in g): g.append(v)
        if len(g) > 9: break
    for v in g: print("  hat %.1f m %s - %s %s" % (v[0], *[tuple(float(round(c, 1)) for c in p) for p in v[1:]], "UZUN" if uzun(v[1]) and uzun(v[2]) else ""))
    print("doğuşta", [sum(bool(q[ij(p)]) for p in d.DOGUS[t]) for t in d.DOGUS], "birbirini gören", sum(bos(a, b, GOR) for a in d.DOGUS["kirmizi"] for b in d.DOGUS["mavi"]))
    for g_ in (2.6, 2.8, 3.0):                                              # yolların en dar yeri: çapı g olan daire geçiyor mu
        e = cv2.erode(np.pad(YURU, 8).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * int((g_ - .12) / 2 * S) + 1,) * 2))[8:-8, 8:-8]; n, lab = cv2.connectedComponents(e)
        print("genişlik %.1f m:" % g_, [int((lab == i).sum() / S / S) for i in range(1, n) if (lab == i).sum() > 3 * S * S])
    l, p = yol(d.VARIS["A"], d.VARIS["B"]); print("A - B arkadan %.1f m, depar %.1f sn" % (l, l / 7.8))
    for a, b, k, ad in d.KAPI:                                               # her kapıdan geçebilen en büyük daire
        c = (np.array(a) + b) / 2; v = np.array(b, float) - a; n_ = np.array([-v[1], v[0]]) / np.linalg.norm(v); g1, g2 = tuple(c + n_ * 2.6), tuple(c - n_ * 2.6); en = 0; pad = np.pad(YURU, 8).astype(np.uint8)
        for w in np.arange(2.0, 5.2, .1):
            e = cv2.erode(pad, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * round((w - .12) / 2 * S) + 1,) * 2))[8:-8, 8:-8]; kutu_ = np.zeros_like(e); cv2.circle(kutu_, ij(c)[::-1], int(6.5 * S), 1, -1); n, lab = cv2.connectedComponents(e * kutu_)
            def yakin(t): i, j = ij(t); R_ = int(2.2 * S); z = lab[max(i-R_, 0):i+R_, max(j-R_, 0):j+R_]; return set(np.unique(z)) - {0}
            if yakin(g1) & yakin(g2): en = w
            else: break
        print("  kapı %-14s en dar %.1f m" % (ad, en))
    n, lab = cv2.connectedComponents(q.astype(np.uint8)); print("ayrı parça", [int((lab == i).sum() / S / S) for i in range(1, n)])
    im = np.full((*A.shape, 3), 205, np.uint8); im[A] = (215, 230, 240); im[engel(S, 0)] = (90, 140, 170); im[engel(S, 2)] = (80, 70, 60)
    for t in d.DOGUS:
        for p in d.DOGUS[t]: cv2.circle(im, ij(p)[::-1], 3, (40, 40, 200) if t == "kirmizi" else (180, 80, 30), -1)
    for v in g[:3]: cv2.line(im, ij(v[1])[::-1], ij(v[2])[::-1], (0, 0, 0), 1, cv2.LINE_AA)
    for i in range(0, 120, 10): cv2.putText(im, str(i-60), (i*S, 9), 0, .33, (0, 0, 0))
    for i in range(7, 54, 10): cv2.putText(im, str(i-27), (0, i*S), 0, .33, (0, 0, 0))
    for a, b, w in d.KENAR: cv2.line(im, ij(a)[::-1], ij(b)[::-1], (60, 160, 60), 2)
    for y in Y: cv2.polylines(im, [np.array([ij(p)[::-1] for p in y[4]])], False, (200, 60, 160), 1, cv2.LINE_AA)
    cv2.imwrite("p2.png", cv2.resize(im, None, fx=1.5, fy=1.5))
