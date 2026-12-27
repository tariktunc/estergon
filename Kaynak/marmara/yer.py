"""Oyun için hedef ve doğuş noktaları: model ölçüsünden (olc3.py) yükseklikleriyle. python -X utf8 yer.py"""
import io, contextlib
with contextlib.redirect_stdout(io.StringIO()): exec(open("olc3.py", encoding="utf-8").read())
P = [(-27, 5), (-28.4, -4), (-28.2, -10), (-27, -17.5), (-21.6, -22.6), (-13.8, -23.6), (-24.4, 14), (-27.4, 18.6), (-24.4, 23), (-15.5, 26.4), (-9, 28.6), (-3, 26.4), (-24, -2.8), (-17, -3.2), (-14, 0.6), (-10.6, 2.6), (-6, 1), (-3.4, -4.6), (4.6, 1.4), (6, -5), (1.4, 3.4),
     (6.8, 5.4), (7.1, 11), (7, 17.6), (6.6, 22.4), (13.2, 23), (2.2, 29.2), (9, 30.6), (16, 30), (21.6, 30.6), (28.4, 27), (28.6, 20.6), (28.2, 12), (28, 3), (22, -1), (22.6, 5), (22.4, 11.5), (19.6, 17.6),
     (-8.6, -10.2), (-9.6, -14), (-8.8, -18.6), (-3, -9), (2.4, -9.3), (-10.4, -28), (-3, -27.6), (-11.2, -21.6), (-3.6, -22), (3.6, -28.8), (10, -26.6), (18.6, -27), (26.4, -19.6), (22.4, -17), (14.6, -13), (14.4, -5.6), (10, -3.8), (25.6, -14), (22, -7), (30, -3.6)]
def bul(x, z):
    q = [(math.hypot(a, b), x + a, z + b) for a in np.arange(-1.5, 1.6, .125) for b in np.arange(-1.5, 1.6, .125)]
    q = [(d, a, b) for d, a, b in q if mes[hu(a, b)] > 0.75 and D0[h2(a, b)] < 1e8]; return min(q)[1:] if q else None
s = []
for p in P:
    r = bul(*p)
    if r is None: print("YOK", p); continue
    s.append(f"({r[0]:.1f}f, {kot[hu(*r)]:.2f}f, {r[1]:.1f}f)")
for i in range(0, len(s), 6): print("            " + ", ".join(s[i:i + 6]) + ",")
print(len(s)); print({t: sorted({round(float(kot[hu(*p)]), 2) for p in v}) for t, v in DOGUS.items()}, min(float(mes[hu(*p)]) for v in DOGUS.values() for p in v))
for ad, (x, z, r) in BOLGE.items(): print(ad, kot[hu(x, z)], [(round(float(kot[hu(x + a, z + b)]), 2), round(float(mes[hu(x + a, z + b)]), 2)) for a, b in ((3.6, 2.9), (-3.6, 2.9), (-3.6, -2.9), (3.6, -2.9))], np.unique(kot[(np.hypot(xx - x, zz - z) < r) & bos].round(1), return_counts=True))
