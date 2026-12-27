"""ALPAGUT ile BARLAS'ın siyah-beyaz robot giysisi.  python robot.py <çalışma klasörü> <karakter>...
Girdi, bu giysiden önceki dosyalardır: <çalışma>/<ad>.ham, _teget.f4, _f0-2.i4 (dok.gd yazar) ve <ad>_renk, _normal, _orm.jpg
(yap.py'nin çıktısı; depoda `git show 5f6902d:Varliklar/asker/<ad>_renk.jpg`, ağ için aynı yerdeki <ad>.res).
Çıktı <çalışma>/<ad>/cikti: kur.gd oyuna koyar. Desen dokuya değil gövdedeki yere çizilir, bu yüzden dikişlerde kesilmez."""
import sys, os, struct
import numpy as np, cv2

S = 2048
KENDI, BANT = 0, 255     # Orm'nin mavisi: kendi rengi, takım rengi (Kod/CharacterModels.cs)
SIYAH, GRI, BEYAZ, ACENTE = .014, .15, .56, .5   # Doğrusal açıklık: beyaz güneşte parlamaz, siyah gölgede kaybolmaz


def oku(yol):
    b = open(yol, 'rb').read(); nv, nf, _ = struct.unpack('<3i', b[:12]); o = 12; g = {}
    for k, t, w in (('P', '<f4', 3), ('N', '<f4', 3), ('T', '<f4', 2), ('J', 'u1', 4), ('W', '<f4', 4)): g[k] = np.frombuffer(b, t, nv * w, o).reshape(nv, w); o += g[k].nbytes
    return g


def kaynak(P): return np.unique(np.round(P * 20000).astype(np.int64), axis=0, return_inverse=True)[1].ravel()


def parcalar(m, F):
    """Köşelerin kopuk parça numarası (m: aynı yerdeki köşelerin ortak numarası)."""
    e = m[F]; no = np.arange(m.max() + 1)
    while True:
        k = no[e].min(1); y = no.copy(); [np.minimum.at(y, e[:, i], k) for i in range(3)]; y = y[y]
        if (y == no).all(): return no[m]
        no = y


def olcu(P, F, pc):
    """Her parçanın alanı ve ortası."""
    a = np.linalg.norm(np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]), axis=1) / 2 + 1e-12; q = pc[F[:, 0]]; t = np.bincount(q, a, len(P)); o = P[F].mean(1)
    return t, [np.bincount(q, a * o[:, i], len(P)) / np.maximum(t, 1e-12) for i in range(3)]


# Gizlenen parçalar: cepler, kayışlar, telsiz, uyluk çantası; BARLAS'ta çene ve diz kayışları, kol bandının tokaları, kaskın ön yuvası, bot bağcıkları da (parçanın alanı ve ortasına göre; metre)
def at_barlas(t, x, y, z): return (y > .95) & (y < 1.56) & (abs(x) < .205) & (t < .15) | (y > .95) & (y < 1.2) & (abs(x) < .26) & (t < .15) | (x > .13) & (y > .585) & (y < .95) & (t < .4) | (y > 1.55) & (y < 1.66) & (t < .006) | (y > 1.7) & (z > .17) & (t < .01) | (y > .4) & (y < .56) & ((z < .02) & (t < .03) | (t < .004)) | (y > .1) & (y < .21) & (t < .002) | (abs(x) > .24) & (abs(x) < .36) & (y > 1.2) & (y < 1.36) & (t < .004)
def at_alpagut(t, x, y, z): return (x < -.235) & (y > .68) & (y < .9) & (t < .15) | (x > .18) & (y > .86) & (y < 1.06) & (t < .035)


def kapat(P, F, m, silinen, en=.8):
    """Gizlenen parçaların arkasında kalan delikleri eldeki köşelerle kapatır."""
    e = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); w = m[e]; anahtar = lambda a: a[:, 0].astype(np.int64) * (m.max() + 1) + a[:, 1]; acik = ~np.isin(anahtar(w), anahtar(w[:, ::-1])); sonraki = {}
    for (a, b), (ka, kb) in zip(w[acik], e[acik]): sonraki.setdefault(b, []).append((a, kb))
    ek = []; yer = P[silinen]
    while sonraki:
        bas = next(iter(sonraki)); yol, gor, x = [], {}, bas
        while x in sonraki and x not in gor:
            gor[x] = len(yol); y, k = sonraki[x].pop(); yol.append(k)
            if not sonraki[x]: del sonraki[x]
            x = y
        if x not in gor: continue
        d = yol[gor[x]:]; p = P[d]; n = len(d); boy = np.linalg.norm(p - np.roll(p, 1, 0), axis=1).sum()
        if n < 3 or n > 120 or boy > en or np.mean([np.linalg.norm(yer - q, axis=1).min() < .06 for q in p]) < .5: continue
        # En küçük alanlı üçgenleme
        M = np.zeros((n, n)); B = np.zeros((n, n), int)
        for s in range(2, n):
            for i in range(n - s):
                j = i + s; k = np.arange(i + 1, j); c = M[i, k] + M[k, j] + np.linalg.norm(np.cross(p[k] - p[i], p[j] - p[i]), axis=1); b = c.argmin(); M[i, j] = c[b]; B[i, j] = k[b]
        yigin = [(0, n - 1)]
        while yigin:
            i, j = yigin.pop()
            if j - i < 2: continue
            k = B[i, j]; ek.append((d[i], d[k], d[j], d[0])); yigin += [(i, k), (k, j)]
    return np.array(ek, F.dtype).reshape(-1, 4)


def tasi(a, m):
    """Dolu gözleri ada dışına taşır (mip sızıntısı olmasın)."""
    _, l = cv2.distanceTransformWithLabels((~m).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); ix = np.zeros(l.max() + 1, np.int64); ix[l[m]] = np.flatnonzero(m); return a.reshape(S * S, -1)[ix[l]].reshape(a.shape)


def gozler(P, N, T, F):
    """Kaplamadaki her gözün üçgeni, gövdedeki yeri ve yönü."""
    yuz = np.full((S, S), -1, np.int32); t = T[F] * S
    for i, u in enumerate(np.round(t * 16).astype(np.int32)): cv2.fillConvexPoly(yuz, u - 8, i, shift=4)
    ok = yuz >= 0; f = yuz[ok]; yy, xx = np.nonzero(ok); g = np.stack([xx + .5, yy + .5], 1); a, b, c = t[f, 0], t[f, 1] - t[f, 0], t[f, 2] - t[f, 0]; e = g - a; d = b[:, 0] * c[:, 1] - b[:, 1] * c[:, 0]; d = np.where(abs(d) < 1e-9, 1e-9, d)
    u = ((e[:, 0] * c[:, 1] - e[:, 1] * c[:, 0]) / d).clip(0, 1)[:, None]; v = ((b[:, 0] * e[:, 1] - b[:, 1] * e[:, 0]) / d).clip(0, 1)[:, None]; k = lambda A: A[F[f, 0]] * (1 - u - v) + A[F[f, 1]] * u + A[F[f, 2]] * v
    n = k(N); return ok, f, k(P), n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-9)


def golge(P, F, yer, yon, adet=96, B=420):
    """Kuytu gölgesi: her yönden derinlik resmi çekilir, gözün önü kapalıysa o yönden ışık almaz."""
    i = np.arange(adet) + .5; h = np.arccos(1 - 2 * i / adet); a = np.pi * (1 + 5 ** .5) * i; D = np.stack([np.cos(a) * np.sin(h), np.cos(h), np.sin(a) * np.sin(h)], 1); al = np.zeros(len(yer)); top = np.zeros(len(yer)); orta = (P.max(0) + P.min(0)) / 2; ol = B / 2.05
    for d in D:
        s = np.cross(d, [0, 1, 0]); s /= np.linalg.norm(s); u = np.cross(s, d); xy = lambda p: np.stack([(p - orta) @ s, (p - orta) @ u], 1) * ol + B / 2; q, z = np.round(xy(P)[F] * 16).astype(np.int32), P @ d; zb = np.full((B, B), -9, np.float32); zu = z[F].mean(1)
        for j in np.argsort(zu): cv2.fillConvexPoly(zb, q[j], float(zu[j]), shift=4)
        w = yon @ d; m = w > .05; g = np.clip(xy(yer[m] + yon[m] * .012).astype(int), 0, B - 1); acik = zb[g[:, 1], g[:, 0]] < yer[m] @ d + .03; al[m] += w[m] * acik; top[m] += w[m]
    return al / np.maximum(top, 1e-6)


def bulut(p, hucre, tohum):
    """Yerden okunan yumuşak gürültü (0-1)."""
    r = np.random.RandomState(tohum).rand(32, 32, 32); q = p / hucre + 16; i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f); t = 0
    for a in range(8): k = [(a >> b) & 1 for b in range(3)]; t = t + np.prod([f[:, b] if k[b] else 1 - f[:, b] for b in range(3)], 0) * r[tuple((i[:, b] + k[b]) % 32 for b in range(3))]
    return t


def kirik(p, boy=.125, tohum=7):
    """ALPAGUT: düz kenarlı büyük kırıklar."""
    R, _ = cv2.Rodrigues(np.array([.5, .35, .75])); q = (p @ R.T) / (boy * np.array([.8, 1.7, 1.])); r = np.random.RandomState(tohum); kay = r.rand(32, 32, 32, 3); ton = r.permutation(np.linspace(0, 1, 32 ** 3)).reshape(32, 32, 32); i = np.floor(q).astype(int); en = np.full(len(q), 9.); c = np.zeros(len(q))
    for k in np.ndindex(3, 3, 3):
        h = i + np.array(k) - 1; ix = tuple((h % 32).T); d = np.linalg.norm(h + .1 + .8 * kay[ix] - q, axis=1); m = d < en; en[m] = d[m]; c[m] = ton[ix][m]
    return np.select([c < .46, c < .62], [SIYAH, GRI], BEYAZ)


def akis(p):
    """BARLAS: gövdeyi çapraz saran geniş, yumuşak şeritler."""
    e = np.stack([bulut(p, .30, t) for t in (3, 5)], 1) - .5; f = p @ np.array([.55, 1., .40]) / .36 + e[:, 0] * 1.5 + .12 * np.sin(p[:, 0] * 11 + e[:, 1] * 8) + .15; f = f - np.floor(f)
    return np.select([f < .40, f < .52], [SIYAH, GRI], BEYAZ)


def kol_bandi(x, y):
    """BARLAS'ın kolunu dik saran bant: kol boyunca yeri (metre)."""
    s = (x - .22) * .61 + (1.40 - y) * .79; return (x > .19) & (s > .055) & (s < .205) & ((x - .22) * .79 - (1.40 - y) * .61 > -.16)


def giydir_barlas(p, n, t, o, r, parca, cam):
    x, y, z = p.T; X, Y, Z = o; kol = kol_bandi(abs(x), y) & (t < 1.1); c = np.full(len(p), SIYAH); pr = np.full(len(p), 210.)
    kumas = (t > 1.0) & (y < 1.485); c[kumas] = akis(p[kumas]); pr[kumas] = 215
    kask = (Y > 1.60) & (r == 1) & (y > 1.70) & (t > .05); pr[kask] = 150                    # Kask takım renginde, yüz ve kulaklık siyah
    plak = (t > .15) & (t < .3) & (Y > 1.2) & (Y < 1.35); c[plak] = BEYAZ; pr[plak] = 150        # Göğüs plakası
    diz = (Y > .44) & (Y < .5) & (Z > .115) & (t > .015); c[diz] = BEYAZ; pr[diz] = 150
    taban = (Y < .06) & (y < .035); c[taban] = BEYAZ
    c[cam] = .014; pr[cam] = 60
    takim = kol | (abs(X) > .20) & (abs(X) < .40) & (Y > 1.15) & (Y < 1.42) & (t < .06) | kask | kumas & (y > 1.30) & (y < 1.39) & (abs(x) < .135) & (z < -.02) | plak & (y > 1.33) & (y < 1.42) & (abs(x) < .11) & (z > .1)
    return c, pr, takim, kumas


def giydir_alpagut(p, n, t, o, r, parca, cam):
    x, y, z = p.T; X, Y, Z = o; c = np.full(len(p), SIYAH); pr = np.full(len(p), 205.); govde = t > 1
    kumas = govde & (y > .27) & (abs(x) < .50); c[kumas] = kirik(p[kumas]); pr[kumas] = 215
    # El, bot, kemer ve uyluk plakası siyah kalır; omuzluk takım rengindedir
    yan = (t > .03) & (t < .05) & (Y > 1.0); c[yan] = BEYAZ
    kol = (abs(x) > .17) & ((abs(x) - .22) * .61 + (1.40 - y) * .79 < .165) & ((y > 1.30) | (abs(x) > .26))   # Omuz ve üst kol; gövdenin yanı girmez
    takim = govde & kol | govde & (abs(x) < .040) & (y > 1.12) & (y < 1.45) & (z < 0) & (n[:, 2] < -.3)
    return c, pr, takim, np.zeros(len(p), bool)


GIYSI = {'barlas': (at_barlas, giydir_barlas), 'alpagut': (at_alpagut, giydir_alpagut)}


def uret(C, ad):
    print(ad); at, giydir = GIYSI[ad]; g = oku(f'{C}/{ad}.ham'); tg = np.fromfile(f'{C}/{ad}_teget.f4', '<f4').reshape(-1, 4); FF = [np.fromfile(f'{C}/{ad}_f{i}.i4', '<i4').reshape(-1, 3) for i in range(3)]; P = g['P'] = g['P'].copy(); m = kaynak(P); pc = parcalar(m, FF[0]); t, o = olcu(P, FF[0], pc)
    if ad == 'barlas':   # Göğüs plakasının arkasındaki kumaş geri çekilir: cepler gidince plakanın önüne taşıyordu
        x, y, z = P.T; ic = (t[pc] > 1) & (abs(x) < .14) & (z > .09); P[ic, 2] -= (.03 * np.clip((z - .09) / .05, 0, 1) * np.clip((y - 1.035) / .03, 0, 1) * np.clip((1.36 - y) / .04, 0, 1))[ic]
    sil = at(t, *o)[pc] & (t[pc] > 0); FF = [F[~sil[F].any(1)] for F in FF]; EK = [kapat(P, F, m, np.flatnonzero(sil)) for F in FF]; print('    kapanan delik üçgeni', [len(e) for e in EK])
    F = FF[0]; ok, f, yer, yon = gozler(P, g['N'], g['T'], F); k = pc[F[f, 0]]; im = {d: cv2.imread(f'{C}/{ad}_{d}.jpg') for d in ('renk', 'normal', 'orm')}; orm = cv2.resize(im['orm'], (S, S), interpolation=cv2.INTER_NEAREST)[ok].astype(int)
    r = (orm[:, 0] + 42) // 85; cam = (orm[:, 1] < 95) & (o[1][k] > 1.6) & (ad == 'barlas'); c, pr, takim, kumas = giydir(yer, yon, t[k], [q[k] for q in o], r, k, cam); ao = golge(P, np.concatenate([F, EK[0][:, :3]]), yer, yon)
    # Panel çizgileri normal dokusundan: beyazda koyu, siyahta açık. Buruşuk kumaş düzleşir.
    nm = im['normal'].astype(np.float32); nd = nm[ok]; nd[kumas] = 128 + (nd[kumas] - 128) * .45; egim = np.clip((248 - nd[:, 0]) / 90, 0, 1) * ~kumas; c = np.where(c > .1, c * (1 - .7 * egim), c + .035 * egim); c = c * (.72 + .28 * np.clip(ao * 1.3, 0, 1))
    b = np.zeros((S, S), np.uint8); b[ok] = takim; kenar = (cv2.dilate(b, np.ones((9, 9), np.uint8))[ok] > 0) & ~takim; c[kenar] = SIYAH   # Takım renginin çevresinde ince siyah şerit
    c = np.where(takim, ACENTE * (.8 + .2 * np.clip(ao * 1.3, 0, 1)), c)[:, None] * np.ones(3)
    if ad == 'alpagut':   # Mekanik baş kendi ayrıntısıyla, nötr koyu metal
        bas = (o[1][k] > 1.45) & (t[k] < 1); L = (im['renk'][ok][bas].astype(np.float32) / 255) ** 2.2 @ np.float32([.07, .72, .21]); c[bas] = np.clip(L * 2.0 + .035 * egim[bas], .012, .30)[:, None]; pr[bas] = np.clip(orm[bas, 1], 110, 170)
    c = np.where((c < .1) & ~takim[:, None], c * np.array([1.3, 1.05, .85]), c)   # Sıcak güneşte kahverengiye dönmesin diye siyah hafif soğuktur
    os.makedirs(f'{C}/{ad}/cikti', exist_ok=True); yol = f'{C}/{ad}/cikti/{ad}'

    def yaz(d, a, kal, boy=S):
        b = np.zeros((S, S, 3), np.float32); b[ok] = a; b = tasi(b, ok)
        if d == 'renk': b = cv2.GaussianBlur(b, (0, 0), .7); b = np.where(b <= .0031308, b * 12.92, 1.055 * np.maximum(b, 1e-6) ** (1 / 2.4) - .055) * 255
        if boy != S: mavi = b[::2, ::2, 0]; b = cv2.resize(b, (boy, boy), interpolation=cv2.INTER_AREA); b[..., 0] = mavi   # Bölge numarası küçülürken karışmaz
        cv2.imwrite(f'{yol}_{d}.jpg', b.clip(0, 255).round().astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, kal, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])
    yaz('renk', c, 94); yaz('normal', nd, 95); yaz('orm', np.stack([np.where(takim, BANT, KENDI), pr, np.clip(ao * 1.25, .35, 1) * 255], 1), 95, S // 2)
    # Kapatan üçgenler kaplamada yer tutmaz: her delik, kenarındaki tek noktanın rengini alır.
    for i, e in enumerate(EK):
        u = np.repeat(e[:, 3:], 3, 1).ravel(); b = e[:, :3].ravel(); FF[i] = np.concatenate([FF[i], len(g['P']) + np.arange(len(b), dtype=np.int32).reshape(-1, 3)]); g = {a: np.concatenate([g[a], g[a][u if a == 'T' else b]]) for a in 'PNTJW'}; tg = np.concatenate([tg, tg[b]])
    P, F = g['P'], FF[0]; kul = np.unique(np.concatenate(FF)); yeni = np.zeros(len(P), np.int32); yeni[kul] = np.arange(len(kul))
    with open(yol + '.ham', 'wb') as d:
        d.write(struct.pack('<3i', len(kul), len(F), 1)); [d.write(g[a][kul].tobytes()) for a in 'PNTJW']; d.write(yeni[F].tobytes())
    tg[kul].tofile(yol + '_teget.f4'); [yeni[u].astype('<i4').tofile(f'{yol}_f{i}.i4') for i, u in enumerate(FF)]
    print(f'    {len(P)} -> {len(kul)} köşe, üçgen {[len(u) for u in FF]}, takım rengi %{100 * takim.mean():.1f}')


for ad in sys.argv[2:]: uret(os.path.abspath(sys.argv[1]), ad)
