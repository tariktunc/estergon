"""Hazır karakteri oyunun iskeletine giydirir: ağ oyunun dinlenme pozuna getirilir, kemik ağırlıkları oyunun kemiklerine aktarılır.
Önce kemik boyları kaynağın kendi pozunda eşitlenir, sonra kemikler döndürülür (ikili dördey karışımı: dönen eklem ezilmez)."""
from kaynak import *

OYUN = os.path.abspath(os.path.dirname(os.path.abspath(__file__)) + '/../../..').replace('\\', '/')


def iskelet():
    """Oyunun kemikleri: adlar, üst kemikler, dinlenme yerleri (dönüşler birimdir)."""
    g = Glb(OYUN + '/Varliklar/asker/asker.glb'); n = g.j['nodes']; jo = g.j['skins'][0]['joints']; par = {c: i for i, x in enumerate(n) for c in x.get('children', [])}
    def yer(i): return np.array(n[i].get('translation', [0, 0, 0]), float) + (yer(par[i]) if i in par else 0)
    return [n[i]['name'][6:] for i in jo], [jo.index(par[i]) if par.get(i) in jo else -1 for i in jo], np.array([yer(i) for i in jo])


KEM, ATA, YER = iskelet(); NB = len(KEM); I = KEM.index; G = dict(zip(KEM, YER))
GOVDE = ['Pelvis', 'Spine', 'Spine1', 'Spine2']


def yumus(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def birim(v): return v / np.linalg.norm(v)


def donus(a, b):
    """a yönünü b yönüne en kısa yoldan çeviren dönüş."""
    a, b = birim(a), birim(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)


def cerceve(x, y): x = birim(x); y = birim(y - x * (x @ y)); return np.stack([x, y, np.cross(x, y)], 1)


def dordey(R):
    w = np.sqrt(max(1e-12, 1 + np.trace(R))) / 2; return np.array([w, (R[2, 1] - R[1, 2]) / (4 * w), (R[0, 2] - R[2, 0]) / (4 * w), (R[1, 0] - R[0, 1]) / (4 * w)])


def carp(a, b):
    aw, ax, ay, az = np.moveaxis(a, -1, 0); bw, bx, by, bz = np.moveaxis(b, -1, 0)
    return np.stack([aw*bw-ax*bx-ay*by-az*bz, aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw], -1)


def esle(adlar, ata, esleme):
    """Kaynak kemiği -> oyun kemiği sırası (-1: gövde). Eşlenmeyen kemik (dizlik, cep, parmak ucu) üstündekine sayılır."""
    ters = {bul(adlar, b): a for a, b in esleme.items() if a in KEM and bul(adlar, b) >= 0}; out = []
    for i in range(len(adlar)):
        k = i
        while k >= 0 and k not in ters: k = ata[k]
        ad = ters.get(k); out.append(-1 if ad is None or ad == 'Pelvis' else I(ad))
    return np.array(out)


def agirlik(parcalar, es):
    """Köşe × (kemik + gövde) ağırlıkları; son sütun gövdenin bütünüdür. Ağırlığı eksik köşe, bağlı olduğu en yakın düzgün köşeden alır."""
    out = []
    for q in parcalar:
        W = np.zeros((len(q.P), NB + 1)); s = es[q.J]; s[s < 0] = NB
        for k in range(q.J.shape[1]): np.add.at(W, (np.arange(len(W)), s[:, k]), q.W[:, k])
        t = W.sum(1); bos = t < .5
        if bos.any() and not bos.all():
            d = np.where(~bos)[0]
            for i in np.where(bos)[0]: W[i] = W[d[((q.P[d] - q.P[i]) ** 2).sum(1).argmin()]]
        q.eksik = int(bos.sum()); out.append(W / W.sum(1, keepdims=True))
    return np.concatenate(out)


def komsular(P, F):
    """Aynı yerdeki köşeler birleşik sayılarak kenar listesi: (köşe -> yer sırası, kenarlar)."""
    _, m = np.unique(np.round(P * 2e4).astype(np.int64), axis=0, return_inverse=True); m = m.reshape(-1); f = m[F]
    e = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1); e = np.unique(e[e[:, 0] != e[:, 1]], axis=0); return m, e


def yumusat(W, m, e, tur, oran=.5):
    n = m.max() + 1; say = np.bincount(m, minlength=n); U = np.stack([np.bincount(m, W[:, k], n) for k in range(W.shape[1])], 1) / say[:, None]
    der = np.bincount(e.reshape(-1), minlength=n)[:, None]
    for _ in range(tur):
        T = np.zeros_like(U); np.add.at(T, e[:, 0], U[e[:, 1]]); np.add.at(T, e[:, 1], U[e[:, 0]]); U = U * (1 - oran) + np.where(der > 0, T / np.maximum(der, 1), U) * oran
    return U[m]


def giydir(k, P, N, W, olcek=1., bas=1., bas_don=0., el=1., ayak_en=1., ayak_ic=0.):
    """k: kaynağın eklemleri. P, N: köşeler. W: köşe × (kemik + gövde). Dönüş: oyunun dinlenme pozundaki köşeler ve normaller."""
    n = len(P); K = {a: v.copy() for a, v in k.items()}
    # 1. Boylar. Gövde yüksekliğe göre esner; kollar ve bacaklar kendi doğrultularında.
    ys = np.array([-1, (K['L Thigh'][1] + K['R Thigh'][1]) / 2, (K['L UpperArm'][1] + K['R UpperArm'][1]) / 2, K['Neck'][1], K['Head'][1], K['Head'][1] + 1])
    yo = np.array([0, G['L Thigh'][1], G['L UpperArm'][1], G['Neck'][1], G['Head'][1], 0]); yo[0] = yo[1] - (ys[1] - ys[0]) * olcek; yo[5] = yo[4] + olcek
    genis = lambda a: abs(G['L ' + a][0] - G['R ' + a][0]) / abs(K['L ' + a][0] - K['R ' + a][0])
    kalca, omuz = np.clip(genis('Thigh'), .88 * olcek, 1.12 * olcek), np.clip(genis('UpperArm'), .88 * olcek, 1.12 * olcek)
    zk = [G[a][2] - K[a][2] * olcek for a in ('L Thigh', 'L UpperArm', 'Neck', 'Head')]
    def govde(p):
        y = np.interp(p[:, 1], ys, yo); sx = np.interp(p[:, 1], ys[1:3], [kalca, omuz]); z = p[:, 2] * olcek + np.interp(p[:, 1], ys[1:5], zk); return np.stack([p[:, 0] * sx, y, z], 1)
    Y1 = np.zeros((NB + 1, 3)); S = np.tile(np.eye(3), (NB + 1, 1, 1)); R = np.tile(np.eye(3), (NB + 1, 1, 1)); T0 = np.zeros((NB + 1, 3)); T0[:NB] = YER; K0 = np.zeros((NB + 1, 3)); Y1[NB] = T0[NB] = 0
    def koy(ad, y1, s): i = I(ad); Y1[i] = y1; S[i] = s; K0[i] = K[ad]
    def uzat(d, boy, en): d = birim(d); return np.eye(3) * en + np.outer(d, d) * (boy - en)
    boy = lambda a, b, X: np.linalg.norm(X[b] - X[a])
    koy('Neck', govde(K['Neck'][None])[0], np.eye(3) * olcek); koy('Head', govde(K['Head'][None])[0], np.eye(3) * olcek * bas); a = np.radians(bas_don); R[I('Head')] = [[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]
    for y in 'LR':
        c = f'{y} Clavicle'; u, f, h = f'{y} UpperArm', f'{y} Forearm', f'{y} Hand'; t, b, a, p = f'{y} Thigh', f'{y} Calf', f'{y} Foot', f'{y} Toe0'
        zincir = lambda i, j, o: Y1[I(i)] + (K[j] - K[i]) * o
        koy(c, govde(K[c][None])[0], np.eye(3) * olcek); koy(u, govde(K[u][None])[0], np.eye(3))
        for i, j in ((u, f), (f, h)): o = boy(i, j, G) / boy(i, j, K); S[I(i)] = uzat(K[j] - K[i], o, olcek); koy(j, zincir(i, j, o), np.eye(3))
        koy(t, govde(K[t][None])[0], np.eye(3))
        for i, j in ((t, b), (b, a)): o = boy(i, j, G) / boy(i, j, K); S[I(i)] = uzat(K[j] - K[i], o, olcek); koy(j, zincir(i, j, o), np.eye(3))
        # Ayak: taban yerde kalsın, ayak ucu oyununkiyle aynı uzaklıkta.
        yat = lambda X: np.array([X[p][0] - X[a][0], 0, X[p][2] - X[a][2]]); od = np.clip(np.linalg.norm(yat(G)) / np.linalg.norm(yat(K)), .85, 1.15)
        S[I(a)] = S[I(p)] = np.diag([olcek * ayak_en, G[a][1] / K[a][1], olcek]); Y1[I(p)] = Y1[I(a)] + S[I(a)] @ (K[p] - K[a]); K0[I(p)] = K[p]; ic = np.array([np.sign(K[a][0]) * ayak_ic, 0, 0]); K0[I(a)] = K[a] + ic; K0[I(p)] = K[p] + ic   # Taşan bot içeri alınır.
        dy = np.arctan2(*yat(G)[[0, 2]]) - np.arctan2(*yat(K)[[0, 2]]); R[I(a)] = R[I(p)] = [[np.cos(dy), 0, np.sin(dy)], [0, 1, 0], [-np.sin(dy), 0, np.cos(dy)]]
        T0[I(p)] = G[a] + R[I(a)] @ (Y1[I(p)] - Y1[I(a)])
        # El: parmak köklerinin yönü ve genişliği çerçeveyi verir.
        eb = np.mean([boy(h, f'{y} Finger{i}', G) for i in range(1, 5)]) / np.mean([boy(h, f'{y} Finger{i}', K) for i in range(1, 5)]) * el
        S[I(h)] = np.eye(3) * eb
        for i in range(5):
            for q in range(3):
                n1 = f'{y} Finger{i}{q or ""}'; ust = h if q == 0 else f'{y} Finger{i}{(q - 1) or ""}'; koy(n1, Y1[I(ust)] + S[I(ust)] @ (K[n1] - K[ust]), np.eye(3))
                if q < 2: n2 = f'{y} Finger{i}{q + 1}'; S[I(n1)] = uzat(K[n2] - K[n1], np.clip(boy(n1, n2, G) / boy(n1, n2, K), .8 * eb, 1.25 * eb), eb)
                else: S[I(n1)] = S[I(ust)]
        # 2. Dönüşler
        yon = lambda i, j: (Y1[I(j)] - Y1[I(i)], G[j] - G[i])
        R[I(c)] = donus(*yon(c, u))
        for ust, i, j in ((c, u, f), (u, f, h)): v, w = yon(i, j); R[I(i)] = donus(R[I(ust)] @ v, w) @ R[I(ust)]
        for i, j in ((t, b), (b, a)): v, w = yon(i, j); R[I(i)] = donus(v, w)
        cer = lambda X: cerceve(np.mean([X(f'{y} Finger{i}') for i in range(1, 5)], 0) - X(h), X(f'{y} Finger1') - X(f'{y} Finger4')); R[I(h)] = cer(G.get) @ cer(lambda a: Y1[I(a)]).T
        for i in range(5):
            for q in range(3):
                n1 = f'{y} Finger{i}{q or ""}'; ust = h if q == 0 else f'{y} Finger{i}{(q - 1) or ""}'
                if q < 2: v, w = yon(n1, f'{y} Finger{i}{q + 1}'); R[I(n1)] = donus(R[I(ust)] @ v, w) @ R[I(ust)]
                else: R[I(n1)] = R[I(ust)]
        # Bileğin burulması ön kola yayılır: ForeTwist sütunu elin burulmasını taşır.
        e = birim(G[h] - G[f]); r = R[I(h)] @ R[I(f)].T; q = dordey(r); bur = 2 * np.arctan2(q[1:] @ e, q[0]); bur = (bur + np.pi) % (2 * np.pi) - np.pi; X = np.array([[0, -e[2], e[1]], [e[2], 0, -e[0]], [-e[1], e[0], 0]])
        i = I(f'{y} ForeTwist'); R[i] = (np.eye(3) + np.sin(bur) * X + (1 - np.cos(bur)) * X @ X) @ R[I(f)]; S[i] = S[I(f)]; K0[i] = K[f]; Y1[i] = Y1[I(f)]; T0[i] = G[f]
        s = (P - K[f]) @ (K[h] - K[f]) / ((K[h] - K[f]) @ (K[h] - K[f])); o = yumus(.1, .95, s); W = W.copy(); W[:, i] = W[:, I(f)] * o; W[:, I(f)] *= 1 - o
        print(f'  {y}: bilek burulması {np.degrees(bur):.0f}°, el {eb:.2f}, ayak {od:.2f}')
    P1 = W[:, NB:] * govde(P); N1 = W[:, NB:] * N
    for i in range(NB):
        a = W[:, i] > 0
        if a.any(): P1[a] += W[a, i:i+1] * (Y1[i] + (P[a] - K0[i]) @ S[i].T); m = N[a] @ np.linalg.inv(S[i]); N1[a] += W[a, i:i+1] * m / np.linalg.norm(m, axis=1, keepdims=True)
    Q = np.array([dordey(r) for r in R]); t = T0 - np.einsum('bij,bj->bi', R, Y1); D2 = .5 * carp(np.concatenate([np.zeros((NB + 1, 1)), t], 1), Q)
    isaret = np.sign(Q @ Q.T); isaret[isaret == 0] = 1; w = W * isaret[W.argmax(1)]; q = w @ Q; d = w @ D2; b = np.linalg.norm(q, axis=1, keepdims=True); q /= b; d /= b
    es = q * [1, -1, -1, -1]; don = lambda v: carp(carp(q, np.concatenate([np.zeros((n, 1)), v], 1)), es)[:, 1:]
    N1 = don(N1); return don(P1) + 2 * carp(d, es)[:, 1:], N1 / (np.linalg.norm(N1, axis=1, keepdims=True) + 1e-12)
