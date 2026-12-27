"""Her alan ağzının net açıklığını ve iki yanından geçilebildiğini denetler."""
import re, sys, io, contextlib
b = io.StringIO()
with contextlib.redirect_stdout(b): exec(open("olc3.py", encoding="utf-8").read())
s = open("arac/Sahne.csx", encoding="utf-8").read(); s = s[s.index("Agizlar =\n"):]; s = s[:s.index("];")]
for m in re.findall(r"P\((-?[\d.]+)f?, (-?[\d.]+)f?\), P\((-?[\d.]+)f?, (-?[\d.]+)f?\)", s):
    x0, z0, x1, z1 = map(float, m); L = math.hypot(x1 - x0, z1 - z0); ac = en = 0; n = int(L / .05); ux, uz = (x1 - x0) / L, (z1 - z0) / L
    for i in range(n + 1):
        c = hu(x0 + ux * i * .05, z0 + uz * i * .05); ac = 0 if engel[c] else ac + .05; en = max(en, ac)
    mx, mz = (x0 + x1) / 2, (z0 + z1) / 2; yan = []
    for q in (-1.5, 1.5):
        M = np.hypot(X2 - (mx - uz * q), Z2 - (mz + ux * q)) < .8; yan.append(bool((D0[M] < 1e8).any()))
    print(f"({mx:.0f},{mz:.0f}) açıklık {en:.1f} m, iki yanı da ulaşılır: {all(yan)}")
