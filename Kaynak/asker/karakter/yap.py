"""Hazır karakteri oyuna hazırlar.  python -I yap.py <karakter> <ham klasör> <çalışma klasörü> [adımlar: poz atlas boya ag]
Çalışma klasöründe arac/cikti/arac.exe bulunur. Çıktı: <çalışma>/<karakter>/cikti (renk, normal, orm, ağ dosyaları); ağı oyuna kur.gd yazar."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from poz import *; from karakterler import KARAKTER
import json, subprocess, struct

AD, HAM, CAL = sys.argv[1], sys.argv[2], os.path.abspath(sys.argv[3]).replace('\\', '/'); ADIM = sys.argv[4:] or ['poz', 'atlas', 'boya', 'ag']
D = f'{CAL}/{AD}'; os.makedirs(D + '/cikti', exist_ok=True); K = KARAKTER[AD]; S = 2048
AYRINTI = ((21500, .006), (8800, .03), (2500, .07))   # Yakın, orta, uzak: üçgen sayısı ve silinen kopuk parçanın boyu (metre)
# Gövde ağırlığının yüksekliğe göre omurgaya dağılımı (şimdiki askerden ölçüldü)
OMURGA = np.array([(.86, 1, 0, 0, 0), (.98, .85, .13, .02, 0), (1.06, .5, .43, .07, 0), (1.14, .32, .51, .17, 0), (1.22, .16, .53, .31, 0), (1.30, .04, .49, .44, .03), (1.38, 0, .16, .47, .37), (1.42, 0, .03, .34, .63), (1.46, 0, 0, 0, 1)])


def arac(*a):
    r = subprocess.run([CAL + '/arac/cikti/arac.exe', *map(str, a)], capture_output=True); t = r.stdout.decode('utf8', 'ignore') + r.stderr.decode('utf8', 'ignore'); print('  ' + t.strip().replace('\n', '\n  '))
    if r.returncode: raise SystemExit(a[0] + ' olmadı')


def ag_yaz(yol, P, N, T, F, J=None, W=None):
    with open(yol, 'wb') as f:
        f.write(struct.pack('<3i', len(P), len(F), int(J is not None))); [f.write(np.asarray(a, '<f4').tobytes()) for a in (P, N, T)]
        if J is not None: f.write(np.asarray(J, 'u1').tobytes()); f.write(np.asarray(W, '<f4').tobytes())
        f.write(np.asarray(F, '<i4').tobytes())


def ag_oku(yol):
    b = open(yol, 'rb').read(); nv, nf, sk = struct.unpack('<3i', b[:12]); o = 12; g = {}
    for k, w in (('P', 3), ('N', 3), ('T', 2)): g[k] = np.frombuffer(b, '<f4', nv * w, o).reshape(nv, w); o += nv * w * 4
    if sk: g['J'] = np.frombuffer(b, 'u1', nv * 4, o).reshape(nv, 4); o += nv * 4; g['W'] = np.frombuffer(b, '<f4', nv * 4, o).reshape(nv, 4); o += nv * 16
    g['F'] = np.frombuffer(b, '<i4', nf * 3, o).reshape(nf, 3); return g


def dort(W):
    s = np.argsort(-W, axis=1)[:, :4]; w = np.take_along_axis(W, s, 1); w[w < .02] = 0; w /= w.sum(1, keepdims=True); return np.where(w > 0, s, 0).astype('u1'), w.astype('f4')


def son_agirlik(P, W, ayaksiz):
    """Dinlenme pozundaki köşelerin oyun kemiklerine ağırlığı: omurga, burulma kemikleri ve ayak ucu burada dağıtılır."""
    W = W.copy(); g = W[:, NB]; y = np.clip(P[:, 1], OMURGA[0, 0], OMURGA[-1, 0]); d = np.stack([np.interp(y, OMURGA[:, 0], OMURGA[:, k + 1]) for k in range(4)], 1); d /= d.sum(1, keepdims=True)
    for k, n in enumerate(GOVDE): W[:, I(n)] += g * d[:, k]
    for y in 'LR':
        boy = lambda a, b: (P - G[a]) @ (G[b] - G[a]) / ((G[b] - G[a]) @ (G[b] - G[a]))
        i, j = I(y + ' Forearm'), I(y + ' ForeTwist'); f = W[:, i] + W[:, j]; t = yumus(.2, .9, boy(y + ' Forearm', y + ' Hand')); W[:, j] = f * t; W[:, i] = f * (1 - t)
        i, j = I(y + ' UpperArm'), I(y + ' UpperArmTwist'); f = W[:, i] + W[:, j]; t = 1 - yumus(.1, .75, boy(y + ' UpperArm', y + ' Forearm')); W[:, j] = f * t; W[:, i] = f * (1 - t)
        if ayaksiz: i, j = I(y + ' Foot'), I(y + ' Toe0'); v = G[y + ' Toe0'] - G[y + ' Foot']; v[1] = 0; q = (P - G[y + ' Toe0']) @ birim(v); f = W[:, i] + W[:, j]; t = yumus(-.03, .03, q) * yumus(.16, .10, P[:, 1]); W[:, j] = f * t; W[:, i] = f * (1 - t)
    return W[:, :NB]


def ucgende(T, F, mal, m, x, y):
    """Kaplamadaki noktayı içine alan üçgenler."""
    t = T[F]; a, b, c = t[:, 0], t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]; d = b[:, 0] * c[:, 1] - b[:, 1] * c[:, 0] + 1e-20; o = np.array([x, y]) - a; u = (o[:, 0] * c[:, 1] - o[:, 1] * c[:, 0]) / d; v = (b[:, 0] * o[:, 1] - b[:, 1] * o[:, 0]) / d
    i = np.where((mal == m) & (u >= 0) & (v >= 0) & (u + v <= 1))[0]; print(*([] if len(i) else ['  UYARI: kaplamada nokta bulunamadı', m, x, y]), end='' if len(i) else '\n'); return i


def parcalar(P, F):
    """Üçgenlerin kopuk parça numarası (aynı yerdeki köşeler bir sayılır)."""
    m = np.unique(np.round(P * 20000).astype(np.int64), axis=0, return_inverse=True)[1].ravel(); e = m[F]; no = np.arange(m.max() + 1)
    while True:
        k = no[e].min(1); y = no.copy(); [np.minimum.at(y, e[:, i], k) for i in range(3)]; y = y[y]
        if (y == no).all(): return np.unique(no[e[:, 0]], return_inverse=True)[1].ravel()
        no = y


def uzaklastir(P, F, pc, T, mal, liste):
    """Altındaki kumaşa giren zırh parçasını kolundan dışarı kaydırır (metre)."""
    P = P.copy()
    for mm, x, y, boy in liste:
        for q in set(pc[ucgende(T, F, mal, mm, x, y)]):
            v = np.unique(F[pc == q]); c = P[v].mean(0); s = 'L' if c[0] > 0 else 'R'; a, d = G[s + ' UpperArm'], birim(G[s + ' Forearm'] - G[s + ' UpperArm']); r = c - a - d * ((c - a) @ d); P[v] += birim(r) * boy
    return P


def sar(P, F, pc, W):
    """Dizlik ve kayışı altındaki pantolonun ağırlığını alır: diz bükülünce bacaktan ayrılmaz."""
    W = W.copy(); n = pc.max() + 1; f = np.repeat(pc, 3); v = F.reshape(-1); en, cok = np.full((n, 3), 9.), np.full((n, 3), -9.); np.minimum.at(en, f, P[v]); np.maximum.at(cok, f, P[v]); orta, boy = (en + cok) / 2, cok - en; say = 0
    kendi = np.zeros(len(P), int); kendi[v] = f; bacak = W[:, [I(y + ' ' + a) for y in 'LR' for a in ('Thigh', 'Calf')]].sum(1) > .5; alt = np.where((boy[kendi, 1] > .5) & bacak)[0]
    for y in 'LR':
        q = np.where((np.linalg.norm(orta - G[y + ' Calf'], axis=1) < .14) & (boy.max(1) < .30))[0]; ix = np.where(np.isin(kendi, q))[0]; s = alt[(np.linalg.norm(P[alt] - G[y + ' Calf'], axis=1) < .3) & (P[alt, 0] * G[y + ' Calf'][0] > 0)]
        if not len(ix) or len(s) < 8: continue
        for a in range(0, len(ix), 500):
            u = ((P[ix[a:a+500], None] - P[s][None]) ** 2).sum(2); k = np.argpartition(u, 7, 1)[:, :8]; g = 1 / (np.take_along_axis(u, k, 1) + 1e-5); W[ix[a:a+500]] = (W[s[k]] * g[..., None]).sum(1) / g.sum(1)[:, None]
        say += len(q)
    print(f'  bacağa sarılan parça {say}'); return W


def bol(P, N, T, F, mal, W, esik, r=.17):
    """Seyrek örülmüş diz, dirsek ve kasık çevresinde uzun kenarları yuvarlatarak böler; ağırlık geçişini yumuşatır (bükülünce köşe yapmasın)."""
    ek = np.array([G[y + ' ' + a] for y in 'LR' for a in ('Calf', 'Forearm', 'Thigh')]); yakin = lambda p: np.linalg.norm(p[:, None] - ek[None], axis=2).min(1); birimler = lambda v: v / (np.linalg.norm(v, axis=1, keepdims=True) + 1e-12); once = len(F)
    for tur in range(2):
        m = np.unique(np.round(P * 20000).astype(np.int64), axis=0, return_inverse=True)[1].ravel(); n = np.zeros((m.max() + 1, 3)); np.add.at(n, m, N); n = birimler(n)[m]
        kn = np.sort(np.concatenate([F[:, [i, (i + 1) % 3]] for i in range(3)]), 1); u, ters = np.unique(kn, axis=0, return_inverse=True); ters = ters.ravel().reshape(3, -1).T; a, b = u.T; o = (P[a] + P[b]) / 2
        kes = (np.linalg.norm(P[a] - P[b], axis=1) > esik) & (yakin(o) < r); d = lambda i: o - n[i] * ((o - P[i]) * n[i]).sum(1)[:, None]; o = o * .4 + (d(a) + d(b)) * .3; no = np.full(len(u), -1); no[kes] = len(P) + np.arange(kes.sum())
        P, N, T, W = np.concatenate([P, o[kes]]), np.concatenate([N, birimler(N[a] + N[b])[kes]]), np.concatenate([T, ((T[a] + T[b]) / 2)[kes]]), np.concatenate([W, ((W[a] + W[b]) / 2)[kes]]); yf, ym = [], []
        for f, e, mm in zip(F.tolist(), no[ters].tolist(), mal.tolist()):   # e[i]: i. ile sonraki köşenin arası
            s = [i for i in range(3) if e[i] >= 0]
            if not s: y = [f]
            elif len(s) == 3: y = [[f[0], e[0], e[2]], [e[0], f[1], e[1]], [e[2], e[1], f[2]], [e[0], e[1], e[2]]]
            elif len(s) == 1: i = s[0]; y = [[f[i], e[i], f[i - 1]], [e[i], f[(i + 1) % 3], f[i - 1]]]
            else: i = next(i for i in range(3) if e[i] < 0); a_, b_, c_ = f[i], f[(i + 1) % 3], f[i - 1]; y = [[a_, b_, e[(i + 1) % 3]], [a_, e[(i + 1) % 3], e[i - 1]], [e[i - 1], e[(i + 1) % 3], c_]]
            yf += y; ym += [mm] * len(y)
        F, mal = np.array(yf), np.array(ym, np.int32)
    m, kn = komsular(P, F); u = yumus(r, r * .6, yakin(P))[:, None]; W = W * (1 - u) + yumusat(W, m, kn, 6) * u; print(f'  eklem çevresinde {once} üçgen {len(F)} oldu'); return P, N, T, F, mal, W, m


def kaynak():
    """FBX karakter önce fbx.gd ile <çalışma>/glb klasörüne çevrilmiş olmalı."""
    return f'{CAL}/glb/{AD}.glb' if K['kok'] is None else f"{HAM}/{K['dosya']}"


def poz():
    g, adl, ata, yer, pr = oku(kaynak(), K['kok'], K.get('atla', ())); pr = [q for q in pr if q.mal not in K.get('at', ())]; e = K['iskelet'](); k, _ = dogrult(adl, yer, pr, e)
    s0 = G['L UpperArm'][1] / k['L UpperArm'][1]; k = {a: v * s0 for a, v in k.items()}
    for y in 'LR': k[y + ' Hand'] = k[y + ' Hand'] + birim(k[y + ' Finger2'] - k[y + ' Hand']) * K.get('bilek', 0)
    W = agirlik([q for q in pr], esle(adl, ata, e)); print(f'  ölçek {s0:.3f}, eksik ağırlık {sum(q.eksik for q in pr)}')
    for q in pr: q.P = q.P * s0; kay, ol, orta = K.get('tasi', {}).get(q.mal, (0, 1, 0)); q.P = (q.P + kay - orta) * ol + orta
    P, N, T = [np.concatenate([getattr(q, a) for q in pr]) for a in 'PNT']; o = np.cumsum([0] + [len(q.P) for q in pr]); F = np.concatenate([q.F + a for q, a in zip(pr, o)]); mal = np.concatenate([np.full(len(q.F), q.mal, np.int32) for q in pr])
    m, kn = komsular(P, F); W = yumusat(W, m, kn, 2); ayaksiz = 'L Toe0' not in k
    if ayaksiz: # Ayak ucu kemiği yok: yeri tabandan bulunur.
        for y in 'LR': f = P[W[:, I(y + ' Foot')] > .5]; uc = f[:, 2].max(); b = k[y + ' Foot']; k[y + ' Toe0'] = np.array([f[f[:, 2] > uc - .04, 0].mean(), .035, b[2] + (uc - b[2]) * .58])
    P, N = giydir(k, P, N, W, **K.get('ayar', {}))
    if 'sirt' in K: z, o = K['sirt']; a = (np.abs(P[:, 0]) < .3) & (P[:, 1] > .85) & (P[:, 1] < 1.45) & (P[:, 2] < z); P[a, 2] = z + (P[a, 2] - z) * o   # Çanta sırta yaklaşır
    if 'bol' in K: P, N, T, F, mal, W, m = bol(P, N, T, F, mal, W, K['bol'])
    pc = parcalar(P, F); P = uzaklastir(P, F, pc, T, mal, K.get('uzak', ())); W = son_agirlik(P, sar(P, F, pc, W), ayaksiz); at = [pc[ucgende(T, F, mal, *z)] for z in K.get('cikar', ())]; kal = ~np.isin(pc, np.concatenate(at) if at else []); F, mal = F[kal], mal[kal]; print('  sınırlar', P.min(0).round(3), P.max(0).round(3), len(F), 'üçgen')
    J, w = dort(W); ag_yaz(D + '/tam.ham', P, N, T % 1 if (T < -.01).any() or (T > 1.01).any() else T, F, J, w); mal.tofile(D + '/tam_mal.i4'); arac('aciklik', D + '/tam.ham', D + '/tam_acik.f4', 96)
    # Hiç görünmeyen üçgenler atılır; görünenin komşusu kalır (hareket ederken açılabilir).
    a = np.fromfile(D + '/tam_acik.f4', '<f4'); gor = np.zeros(m.max() + 1, bool); gor[m[F[a > .002]]] = True; kal = gor[m[F]].any(1); F, mal, a = F[kal], mal[kal], a[kal]; print(f'  gizli {int((~kal).sum())} üçgen atıldı, kalan {len(F)}')
    ku, ters = np.unique(F, return_inverse=True); ag_yaz(D + '/poz.ham', P[ku], N[ku], (T % 1 if (T < -.01).any() or (T > 1.01).any() else T)[ku], ters.reshape(-1, 3), J[ku], w[ku]); mal.tofile(D + '/poz_mal.i4'); a.tofile(D + '/poz_acik.f4')


def atlas():
    """Kaplamalar tek 2K kareye toplanır; yazı ve amblemler önce kaynağında kapatılır."""
    g = Glb(kaynak()); q = ag_oku(D + '/poz.ham'); mal = np.fromfile(D + '/poz_mal.i4', '<i4'); acik = np.fromfile(D + '/poz_acik.f4', '<f4'); ms = sorted(set(mal.tolist())); dk = []
    for m in ms:
        a = g.j['materials'][m]; p = a.get('pbrMetallicRoughness', {}); ix = {n: d.get(k, {}).get('index') for n, d, k in (('renk', p, 'baseColorTexture'), ('normal', a, 'normalTexture'), ('orm', p, 'metallicRoughnessTexture'))}; e = {}
        hz = K.get('doku', {}).get(a.get('name'))
        if hz: ix = kaplama(HAM, hz)
        ka = a.get('occlusionTexture', {}).get('index'); maske = None
        if ix['renk'] is None: c = np.array(p.get('baseColorFactor', [.05, .05, .05, 1])[:3]); im = np.zeros((64, 64, 3), np.uint8) + np.uint8(np.clip(c[::-1] ** (1 / 2.2) * 255, 0, 255)); im.tofile(f'{D}/m{m}_renk.bgr'); dk.append(dict(renk=f'{D}/m{m}_renk.bgr', w=64, h=64)); continue
        for n, i in ix.items():
            if i is None: continue
            im = i if hz else resim(g, i); b = im.shape[0]
            if n == 'orm' and not hz and ka != i: im = im.copy(); im[..., 2] = 255 if ka is None else resim(g, ka, b)[..., 2]
            for z in K.get('sil', ()):
                if z[0] != m: continue
                x0, y0, x1, y1 = [int(v * b) for v in z[1:]]; pay = 40; o = np.s_[max(0, y0 - pay):y1 + pay, max(0, x0 - pay):x1 + pay]; mk = np.zeros((b, b), np.uint8); mk[y0:y1, x0:x1] = 255; im = im.copy(); im[o] = cv2.inpaint(im[o], mk[o], 9, cv2.INPAINT_TELEA)
            im.tofile(f'{D}/m{m}_{n}.bgr'); e[n] = f'{D}/m{m}_{n}.bgr'; e['w'] = e['h'] = b
        dk.append(e)
    m_ = np.array([ms.index(v) for v in mal], np.int32); m_.tofile(D + '/atlas_mal.i4'); P = q['P'][q['F']].mean(1); W = np.zeros((len(q['P']), NB)); [np.add.at(W, (np.arange(len(W)), q['J'][:, k]), q['W'][:, k]) for k in range(4)]; wb = lambda *a: W[:, [I(n) for n in a]].sum(1)[q['F']].mean(1)
    n = np.cross(q['P'][q['F'][:, 1]] - q['P'][q['F'][:, 0]], q['P'][q['F'][:, 2]] - q['P'][q['F'][:, 0]]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
    om = 1 + .5 * (wb('Head') > .5) + .15 * (P[:, 1] > 1.1) - .15 * (P[:, 1] < .8); om = np.where((P[:, 1] < .03) & (np.abs(n[:, 1]) > .7), .35, om) * (.35 + .65 * np.clip(acik / .08, 0, 1)); om.astype('<f4').tofile(D + '/atlas_onem.f4')
    json.dump(dict(ag=D + '/poz.ham', mal=D + '/atlas_mal.i4', onem=D + '/atlas_onem.f4', doku=dk, s=S, cikti=D + '/atlas'), open(D + '/atlas.json', 'w')); arac('atlas', D + '/atlas.json'); arac('ao', D + '/atlas.ham', D + '/atlas_yuz.i4', S, D + '/atlas_ao.g')
    for f in os.listdir(D):
        if f.endswith('.bgr') and f[0] == 'm': os.remove(f'{D}/{f}')


def lin(c): c = np.asarray(c, np.float32) / 255; return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055) * 255


def tasi(a, m):
    """Dolu gözleri ada dışına taşır (mip sızıntısı olmasın)."""
    _, l = cv2.distanceTransformWithLabels((~m).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); ix = np.zeros(l.max() + 1, np.int64); ix[l[m]] = np.flatnonzero(m); return a.reshape(S * S, -1)[ix[l]].reshape(a.shape)


# Kaplamadaki bölge numarası (orm dokusunun mavisi, dörtte bir adımlarla): takım rengini oyundaki gölgelendirici bununla verir.
KENDI, ZIRH, KUMAS, BANT = 0, 1, 2, 3
# Kumaşın parlaklık sırasına göre açıklığı (0 koyu leke, 1 açık leke): şimdiki askerin kamuflajındaki dağılım
LEKE = ((0, 0), (.22, .06), (.45, .24), (.62, .46), (.85, .86), (1, 1))


def bulut(P, hucre, tohum):
    """Yerden okunan yumuşak gürültü (0-1): dokunun dikişinde kesilmez."""
    r = np.random.RandomState(tohum).rand(64, 64, 64).astype(np.float32); q = P / hucre + 32; i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f); t = 0
    for a in range(8):
        k = [(a >> b) & 1 for b in range(3)]; t = t + np.prod([f[..., b] if k[b] else 1 - f[..., b] for b in range(3)], 0) * r[tuple((i[..., b] + k[b]) % 64 for b in range(3))]
    return t


def boya():
    """Kumaş kendi kamuflajıyla koyu-açık arası yazılır, yelek ve kask koyu takım tonuna, iki kola parlak banda ayrılır; renklerini oyun verir.
    Öbür parçalar nötr koyudur. Kir ve büyük lekeler bastırılır."""
    q = ag_oku(D + '/atlas.ham'); kay = np.fromfile(D + '/atlas_kaynak.i4', '<i4'); ada = np.fromfile(D + '/atlas_ada.i4', '<i4'); yuz = np.fromfile(D + '/atlas_yuz.i4', '<i4').reshape(S, S); dolu = np.fromfile(D + '/atlas_maske.g', np.uint8).reshape(S, S) > 0; ok = yuz >= 0; F = q['F']
    renk, normal, orm = [np.fromfile(f'{D}/atlas_{n}.bgr', np.uint8).reshape(S, S, 3) for n in ('renk', 'normal', 'orm')]; ao = np.fromfile(D + '/atlas_ao.g', np.uint8).reshape(S, S); mal = np.fromfile(D + '/poz_mal.i4', '<i4'); p0 = ag_oku(D + '/poz.ham'); T0, F0 = p0['T'], p0['F']; T = T0[kay][F]
    def adalar(noktalar):
        out = np.zeros(ada.max() + 1, bool)
        for m, x, y in noktalar:
            i = ucgende(T0, F0, mal, m, x, y)
            out[ada[i]] = True
        return out
    pc = parcalar(p0['P'], F0); butun = lambda noktalar: np.isin(pc, [n for z in noktalar for n in pc[ucgende(T0, F0, mal, *z)]])   # Noktanın bağlı olduğu parçanın tamamı
    # Her gözün dinlenme pozundaki yeri (kol bandı buna göre çizilir)
    yz = tasi(yuz, ok); A = ada[yz]; t = q['T'][F][yz].astype(np.float32); g = np.stack(np.meshgrid(np.arange(S) + .5, np.arange(S) + .5), -1).astype(np.float32) / S; e1, e2, e = t[:, :, 1] - t[:, :, 0], t[:, :, 2] - t[:, :, 0], g - t[:, :, 0]; d = e1[..., 0] * e2[..., 1] - e1[..., 1] * e2[..., 0]; d = np.where(np.abs(d) < 1e-12, 1e-12, d); u = np.clip((e[..., 0] * e2[..., 1] - e[..., 1] * e2[..., 0]) / d, 0, 1); v = np.clip((e1[..., 0] * e[..., 1] - e1[..., 1] * e[..., 0]) / d, 0, 1); p = q['P'][F][yz]; yer = p[:, :, 0] + (p[:, :, 1] - p[:, :, 0]) * u[..., None] + (p[:, :, 2] - p[:, :, 0]) * v[..., None]; t = T[yz]; ilk = t[:, :, 0] + (t[:, :, 1] - t[:, :, 0]) * u[..., None] + (t[:, :, 2] - t[:, :, 0]) * v[..., None]; del t, g, e1, e2, e, p
    W = np.zeros((len(q['P']), NB)); [np.add.at(W, (np.arange(len(W)), q['J'][:, k]), q['W'][:, k]) for k in range(4)]; w = lambda *a: W[:, [I(n) for n in a]].sum(1)[F].mean(1)
    P = q['P'][F]; alan = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) / 2; tp = np.bincount(ada, alan) + 1e-12; ort = lambda x: np.bincount(ada, alan * x) / tp
    ks, ts = adalar(K['kumas']), adalar(K.get('ten', ())); by, bz, wb, wg = ort(P.mean(1)[:, 1]), ort(P.mean(1)[:, 2]), ort(w('Head')), ort(w(*GOVDE, 'Neck', 'L Clavicle', 'R Clavicle'))
    zs = ~ks & ~ts & (tp > .004) & ((wb > .5) & (by > K.get('kask', 1.62)) | (wg > .5) & (by > K.get('yelek', 1.22))); zs &= np.isin(mal[np.unique(ada, return_index=True)[1]], K.get('zirh_mal', range(99))); kl = butun(K.get('kolluk', ())); zf = (zs[ada] | butun(K.get('zirh', ())) | kl) & ~butun(K.get('notr', ()))
    kum, ten, zirh, kl = ks[A], ts[A], zf[yz], kl[yz]; cam = np.isin(mal[yz], K.get('cam', ())); bant = np.zeros((S, S), bool); kenar = np.ones((S, S), np.float32); kol = {y: w(*[f'{y} {n}' for n in ('UpperArm', 'UpperArmTwist', 'Forearm', 'ForeTwist')])[yz] for y in 'LR'}; b0, b1 = K.get('bant', (.36, .60))
    kat = np.ones((S, S), np.float32); hz = mal[yz]   # Kaplamadaki bölgeler: sonraki öncekini örter
    for m, tur, k, *cok in K.get('bolge', ()):
        b = hz == m
        if cok: mk = np.zeros((1024, 1024), np.uint8); cv2.fillPoly(mk, [np.round(np.array(c) * 1024).astype(np.int32) for c in cok], 1); i = np.clip((ilk * 1024).astype(int), 0, 1023); b &= mk[i[..., 1], i[..., 0]] > 0
        kum, zirh, ten = [np.where(b, tur == n, x) for n, x in (('kumas', kum), ('zirh', zirh), ('ten', ten))]; kat = np.where(b, k, kat)
    for y in 'LR':
        a, d = G[y + ' UpperArm'], G[y + ' Forearm'] - G[y + ' UpperArm']; r = (yer - a) @ d / (d @ d); m = (kol[y] > K.get('bant_kol', .08)) & (np.linalg.norm(yer - a - r[..., None] * d, axis=-1) < .125) & (r > b0) & (r < b1) & (kum | kl); bant |= m; kenar = np.where(m, .62 + .38 * yumus(0, .035, np.minimum(r - b0, b1 - r)), kenar)
    kum &= ~bant; zirh &= ~bant; bol = np.where(bant, BANT, np.where(kum, KUMAS, np.where(zirh, ZIRH, KENDI))).astype(np.float32); Y = lin(renk) @ np.float32([.0722, .7152, .2126]); L = np.log(np.maximum(Y, .0015)); nk = K.get('nokta', 0); L = np.minimum(L, cv2.morphologyEx(L.astype(np.float32), cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (nk, nk))) + .1) if nk else L; gen = lambda a, s: cv2.GaussianBlur(a.astype(np.float32), (0, 0), s)
    def dag(m, leke, ince, dip, s=11):
        """Büyük lekeler 'leke' oranında, ince doku 'ince' oranında kalır; ortası 0."""
        x = L[m & ok]; o = np.median(x) if len(x) else 0; l = np.maximum(L, o - dip); a = (m & dolu) + 1e-5; h = gen(l * a, s) / gen(a, s); return (l - h) * ince + (h - o) * leke
    ko = kum | bant; k = K.get('desen', 1); L_ = gen(L, .8); L_ = L_ - K.get('duz', .5) * (gen(L_ * (ko & dolu), 50) / (gen(ko & dolu, 50) + 1e-4) - np.median(L_[ko & ok])); x = L_[ko & ok]; x = x[x > np.median(x) - 1.2]; sira = np.interp(L_, np.quantile(x, np.linspace(0, 1, 201)), np.linspace(0, 1, 201)); duz = np.clip(.52 + dag(ko, .3, .5, 1.6), 0, 1); oy = gen(L_ * L_ * (ko & dolu), 22) / (gen(ko & dolu, 22) + 1e-4) - (gen(L_ * (ko & dolu), 22) / (gen(ko & dolu, 22) + 1e-4)) ** 2; k = k * yumus(.05, .13, np.sqrt(np.maximum(oy, 0)))   # Desensiz kumaş (yelek altı gömleği) orta tonda düz kalır
    km = np.isin(hz, K.get('kamuflaj', ())) & ko   # Düz kumaşa kareli kamuflaj çizilir
    if km.any(): q_ = np.floor(yer / .011) * .011; b = bulut(q_, .062, 3) * .65 + bulut(q_, .027, 5) * .35; b = np.interp(b, np.quantile(b[km & ok], np.linspace(0, 1, 101)), np.linspace(0, 1, 101)); sira = np.where(km, np.choose(np.digitize(b, (.30, .62, .86)), (.10, .36, .60, .84)), sira); k = np.where(km, .9, k)
    al = np.interp(sira * k + duz * (1 - k), *zip(*LEKE)).astype(np.float32)[..., None] * kat[..., None]
    tk = lambda m, leke, ince, a, b: np.exp(np.clip(dag(m, leke, ince, 1.8), a, b))[..., None]; c = lin(renk); c = c @ np.float32([.0722, .7152, .2126])[:, None] * np.float32([1.03, 1, .97]) if K.get('gri') else c; oz = ~ko & ~zirh & ~ten
    al = np.where(bant[..., None], .5 * tk(ko, .12, .55, -1.2, .4) * kenar[..., None], al); al = np.where(zirh[..., None], .5 * tk(zirh, .2, .7, -1.1, .5), al); al = np.where(oz[..., None], tk(oz, .42, .8, -1.0, 1.3) * np.float32([.0165, .0130, .0110]), al); al = al * np.ones(3, np.float32); al = np.where(ten[..., None], c * .8 * kat[..., None], al); al = np.where(cam[..., None], np.float32([.016, .012, .010]), al)
    if K.get('ten_kapali'): al = np.where(ten[..., None], np.float32([.012, .010, .009]) * tk(ten, .3, .8, -1, 1), al)
    ow = lambda y, a, k: cv2.imwrite(f'{D}/cikti/{AD}_{y}.jpg', np.clip(a, 0, 255).round().astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, k, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])
    ow('renk', srgb(tasi(al, dolu)), 94); ow('normal', tasi(normal, dolu).astype(np.float32), 95)
    pr = np.where(ko, np.clip(orm[..., 1], 205, 245), np.clip(orm[..., 1], 150, 235)); pr = np.where(cam, 70, pr); pr = np.where(ten, np.clip(pr, 125, 200), pr); kg = np.minimum(np.clip(orm[..., 2].astype(np.float32), 90, 255), np.clip(gen(ao, 1.2), 45, 255))
    # Bölge numarası küçültülürken karışmaz: en yakın göz alınır.
    o = np.stack([cv2.resize(bol, (S // 2, S // 2), interpolation=cv2.INTER_NEAREST) * 85] + [cv2.resize(tasi(x.astype(np.float32), dolu), (S // 2, S // 2), interpolation=cv2.INTER_AREA) for x in (pr, kg)], -1); ow('orm', o, 95)
    print(f"  gözlerin payı: kumaş %{100 * kum[ok].mean():.0f}, zırh %{100 * zirh[ok].mean():.0f}, bant %{100 * bant[ok].mean():.1f}")
    if 'dok' in ADIM:
        for i in np.argsort(-tp)[:40]: x = T[ada == i].reshape(-1, 2).mean(0); r = renk[(A == i) & ok]; print(f"    ada {i} malzeme {mal[ada == i][0]} alan {tp[i]:.3f} yer {x.round(2)} yükseklik {by[i]:.2f} ileri {bz[i]:.2f} renk {np.median(r, 0)[::-1].astype(int) if len(r) else '-'} {'KUMAŞ' if ks[i] else 'ZIRH' if zf[ada == i][0] else 'TEN' if ts[i] else ''}")


def dok(): pass


def ag():
    q = ag_oku(D + '/atlas.ham'); W = np.zeros((len(q['P']), NB)); [np.add.at(W, (np.arange(len(W)), q['J'][:, k]), q['W'][:, k]) for k in range(4)]; w = lambda *a: W[:, [I(n) for n in a]].sum(1)
    om = 1 + 2.5 * (w('L Hand', 'R Hand', *[n for n in KEM if 'Finger' in n]) > .5) + .6 * (w('Head') > .5)
    for n in ('L Forearm', 'R Forearm', 'L Calf', 'R Calf', 'L UpperArm', 'R UpperArm', 'L Thigh', 'R Thigh'): om += 2 * (np.linalg.norm(q['P'] - G[n], axis=1) < .11)
    om.astype('<f4').tofile(D + '/ag_onem.f4'); arac('azalt', D + '/atlas.ham', D + '/atlas_ada.i4', D + '/ag_onem.f4', open(D + '/atlas_siklik.txt').read(), S, f'{D}/cikti/{AD}', *[f'{a}:{b}' for a, b in AYRINTI])


for a in ADIM: print(f'{AD}: {a}'); globals()[a]()
