"""Zemin resminde boşluk arar: üstünde durulan ya da yanından bakılan her karede çizilen bir döşeme olmalı. python -X utf8 delik.py"""
import io, contextlib
with contextlib.redirect_stdout(io.StringIO()): exec(open("olc3.py", encoding="utf-8").read())
b = open("cikti/kent.bin", "rb").read(); H = np.full((nz, nx), -9.0, np.float32)
for l in open("cikti/kent.txt", encoding="utf-8"):
    v = l.strip().split(";")
    if v[0] != "yuzey": continue
    n, m, a = int(v[4]), int(v[5]), int(v[6]); P = np.frombuffer(b, np.float32, n * 3, a).reshape(-1, 3); I = np.frombuffer(b, np.int32, m, a + n * 52).reshape(-1, 3); T = P[I]; ny = np.cross(T[:, 2] - T[:, 0], T[:, 1] - T[:, 0])[:, 1]
    for A, B2, C in T[(ny > 1e-7) & (T[:, :, 1].min(1) < 3.6)]:
        lo = np.minimum(np.minimum(A, B2), C); hi = np.maximum(np.maximum(A, B2), C); j0, j1 = max(0, int((lo[0] - X0) / G)), min(nx, int((hi[0] - X0) / G) + 1); i0, i1 = max(0, int((lo[2] - Z0) / G)), min(nz, int((hi[2] - Z0) / G) + 1)
        if j0 >= j1 or i0 >= i1: continue
        x, z = xx[i0:i1, j0:j1], zz[i0:i1, j0:j1]; d = (B2[0] - A[0]) * (C[2] - A[2]) - (B2[2] - A[2]) * (C[0] - A[0]); u = ((x - A[0]) * (C[2] - A[2]) - (z - A[2]) * (C[0] - A[0])) / d; w = ((B2[0] - A[0]) * (z - A[2]) - (B2[2] - A[2]) * (x - A[0])) / d
        y = A[1] + u * (B2[1] - A[1]) + w * (C[1] - A[1]); k = (u >= -.02) & (w >= -.02) & (u + w <= 1.02) & (y < kot[i0:i1, j0:j1] + 0.3); H[i0:i1, j0:j1][k] = np.maximum(H[i0:i1, j0:j1][k], y[k])
kapali = cv2.morphologyEx(kot.astype(np.float32), cv2.MORPH_CLOSE, np.ones((7, 7))); acik = cv2.dilate((mes > 0.5).astype(np.uint8), np.ones((13, 13))) > 0
kotu = ~engel & acik & (kot > -1) & ((H < kot - 0.12) | (kapali - kot > 0.4)); s, et, st, ce = cv2.connectedComponentsWithStats(kotu.astype(np.uint8))
print("boş", int(kotu.sum()), "kare"); [print((round(X0 + ce[i][0] * G, 1), round(Z0 + ce[i][1] * G, 1)), "kare", st[i, 4], "döşeme", round(float(H[et == i].mean()), 2), "kot", round(float(kot[et == i].mean()), 2)) for i in range(1, s) if st[i, 4] > 1]
