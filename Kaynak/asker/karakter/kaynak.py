"""Hazır karakter dosyasını okur: bütün parçalar tek düzene gelir (metre, +Y yukarı, +Z ileri, sol +X; dokunun çizildiği poz)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from glb import *
import cv2

PARMAK = {'0': 'Thumb', '1': 'Index', '2': 'Middle', '3': 'Ring', '4': 'Pinky'}


def mixamo():
    """Oyunun kemiği -> kaynağın kemiği."""
    e = {'Pelvis': 'Hips', 'Neck': 'Neck', 'Head': 'Head'}
    for y, u in (('L', 'Left'), ('R', 'Right')):
        e.update({f'{y} Clavicle': u + 'Shoulder', f'{y} UpperArm': u + 'Arm', f'{y} Forearm': u + 'ForeArm', f'{y} Hand': u + 'Hand',
                  f'{y} Thigh': u + 'UpLeg', f'{y} Calf': u + 'Leg', f'{y} Foot': u + 'Foot', f'{y} Toe0': u + 'ToeBase'})
        for f, n in PARMAK.items():
            for k in range(4): e[f'{y} Finger{f}{k or ""}'] = f'{u}Hand{n}{k + 1}'
    return {a: 'mixamorig:' + b for a, b in e.items()}


def numarali():
    """'Bone.001' adlı iskelet: parmaklarda bir de el tarağı kemiği vardır."""
    n = lambda i: f'Bone.{i:03}'
    e = {'Pelvis': n(1), 'Neck': n(4), 'Head': n(5)}
    for y, bacak, kol, bas, tarak in (('L', 7, (6, 13, 14, 15), 16, 19), ('R', 10, (35, 36, 37, 38), 39, 42)):
        e.update(dict(zip([f'{y} {k}' for k in ('Thigh', 'Calf', 'Foot')], map(n, range(bacak, bacak + 3)))))
        e.update(dict(zip([f'{y} {k}' for k in ('Clavicle', 'UpperArm', 'Forearm', 'Hand')], map(n, kol))))
        for k in range(3): e[f'{y} Finger0{k or ""}'] = n(bas + k)
        for f in range(4):
            for k in range(3): e[f'{y} Finger{f + 1}{k or ""}'] = n(tarak + f + 4 * (k + 1))
    return e


def ue():
    """Unreal düzenindeki iskelet: burulma ve düzeltme kemikleri üstündekine sayılır."""
    e = {'Pelvis': 'pelvis', 'Neck': 'neck_01', 'Head': 'head'}
    for y in 'LR':
        e.update({f'{y} {a}': f'{b}_{y.lower()}' for a, b in dict(Clavicle='clavicle', UpperArm='upperarm', Forearm='lowerarm', Hand='hand', Thigh='thigh', Calf='calf', Foot='foot', Toe0='ball').items()})
        for f, n in PARMAK.items():
            for k in range(3): e[f'{y} Finger{f}{k or ""}'] = f'{n.lower()}_0{k + 1}_{y.lower()}'
    return e


class Parca:
    """Bir ağ parçası: P, N, T (doku), F, J ve W (kaynak kemiği sırası ve ağırlığı), mal (malzeme sırası), ad."""


def oku(yol, kok='', atla=()):
    """kok: dosyada birkaç karakter varsa bunun kemik ve ağ adlarının başı ya da sonu; None: FBX'ten çevrilen, her parçasının ayrı derisi olan dosya.
    atla: alınmayan parçaların adları."""
    g = Glb(yol); j = g.j; dug = j['nodes']; par = {c: i for i, n in enumerate(dug) for c in n.get('children', [])}
    def yerel(n):
        if 'matrix' in n: return np.array(n['matrix'], float).reshape(4, 4).T
        x, y, z, w = n.get('rotation', [0, 0, 0, 1]); M = np.eye(4)
        M[:3, :3] = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]) * n.get('scale', [1, 1, 1])
        M[:3, 3] = n.get('translation', [0, 0, 0]); return M
    def dunya(i): return (dunya(par[i]) if i in par else np.eye(4)) @ yerel(dug[i])
    if kok is None: return g, *cok_derili(g, dug, par, dunya, atla)
    skin = next(s for s in j['skins'] if not kok or any(kok in dug[k]['name'] for k in s['joints'])); si = j['skins'].index(skin)
    IB = g.acc(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float); B = np.linalg.inv(IB); jo = skin['joints']; adlar = [dug[k]['name'] for k in jo]
    ata = []
    for k in jo: # İskeletteki üst kemik (arada kemik olmayan düğüm olabilir)
        u = par.get(k, -1)
        while u >= 0 and u not in jo: u = par.get(u, -1)
        ata.append(jo.index(u) if u >= 0 else -1)
    parcalar = []
    for i, n in enumerate(dug):
        if 'mesh' not in n: continue
        deri = n.get('skin'); kemik = None
        if deri is None: # İskelete bağlı değil: üstündeki kemikle birlikte, dokunun çizildiği poza taşınır.
            u = i
            while u in par and u not in jo: u = par[u]
            if u not in jo: continue
            kemik = jo.index(u); T = B[kemik] @ np.linalg.inv(dunya(u)) @ dunya(i)
        elif deri != si: continue
        for p in j['meshes'][n['mesh']]['primitives']:
            q = Parca(); a = p['attributes']; q.ad = j['meshes'][n['mesh']].get('name', ''); q.mal = p.get('material', -1)
            q.P = g.acc(a['POSITION']).astype(float); q.N = g.acc(a['NORMAL']).astype(float); q.T = g.acc(a['TEXCOORD_0']).astype(float); q.F = g.acc(p['indices']).reshape(-1, 3).astype(np.int32)
            if kemik is None: q.J = g.acc(a['JOINTS_0']).astype(int); q.W = g.acc(a['WEIGHTS_0']).astype(float)
            else:
                q.J = np.zeros((len(q.P), 4), int) + kemik; q.W = np.tile([1., 0, 0, 0], (len(q.P), 1)); q.P = q.P @ T[:3, :3].T + T[:3, 3]; q.N = q.N @ np.linalg.inv(T[:3, :3])
            parcalar.append(q)
    return g, adlar, ata, B[:, :3, 3], parcalar


def cok_derili(g, dug, par, dunya, atla):
    """Her parça kendi derisiyle bağlıdır; hepsi bağlandıkları pozda ortak uzaya getirilir."""
    j = g.j; ds = []
    for s in j['skins']:
        B = np.linalg.inv(g.acc(s['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)); M = np.stack([dunya(k) @ np.linalg.inv(b) for k, b in zip(s['joints'], B)]); o = np.median(M, 0); ds.append((s['joints'], B, o, np.abs(M - o).max() / np.abs(o[:3, :3]).max()))
    duz = [o for _, _, o, f in ds if f < .01]; ds = [(jo, B, o if f < .01 or not duz else duz[0]) for jo, B, o, f in ds]   # Dinlenme pozu bağlama pozundan ayrı olan parçada öbür parçaların yeri geçerlidir.
    say = [0] * len(ds); [say.__setitem__(n['skin'], len(ds[n['skin']][0])) for n in dug if 'mesh' in n and 'skin' in n]; hep, yer = [], []
    for i in np.argsort(-np.array(say), kind='stable'):
        for k, b in zip(ds[i][0], ds[i][1]):
            if k not in hep: hep.append(k); yer.append((ds[i][2] @ b)[:3, 3])
    ata = []
    for k in hep:
        u = par.get(k, -1)
        while u >= 0 and u not in hep: u = par.get(u, -1)
        ata.append(hep.index(u) if u >= 0 else -1)
    parcalar = []
    for n in dug:
        if 'mesh' not in n or 'skin' not in n or n['name'] in atla: continue
        jo, _, M = ds[n['skin']]; sira = np.array([hep.index(k) for k in jo])
        for p in j['meshes'][n['mesh']]['primitives']:
            q = Parca(); a = p['attributes']; q.ad = n['name']; q.mal = p.get('material', -1); oku_ = lambda x: g.acc(a[x])
            q.P = oku_('POSITION').astype(float) @ M[:3, :3].T + M[:3, 3]; q.N = oku_('NORMAL').astype(float) @ np.linalg.inv(M[:3, :3]); q.T = oku_('TEXCOORD_0').astype(float); q.T -= np.floor(np.median(q.T, 0)); q.F = g.acc(p['indices']).reshape(-1, 3).astype(np.int32)
            q.J = sira[np.concatenate([oku_(x) for x in ('JOINTS_0', 'JOINTS_1') if x in a], 1).astype(int)]; w = [oku_(x) for x in ('WEIGHTS_0', 'WEIGHTS_1') if x in a]; q.W = np.concatenate([x / (np.iinfo(x.dtype).max if x.dtype.kind == 'u' else 1) for x in w], 1).astype(float); parcalar.append(q)
    return [dug[k]['name'] for k in hep], ata, np.array(yer), parcalar


def bul(adlar, ad):
    """Dosyadaki kemik adının sonunda sıra numarası ya da karakterin adı olabilir."""
    for b in (ad, ad.replace(':', '_')):
        if b in adlar: return adlar.index(b)
    for i, a in enumerate(adlar):
        if a == ad or a.startswith(ad + '_'): return i
    return -1


def dogrult(adlar, yer, parcalar, esleme):
    """Bütün ağı ve eklemleri +Y yukarı, +Z ileri, sol +X düzenine çevirir; boy 1 birim olur."""
    k = {a: yer[bul(adlar, b)] for a, b in esleme.items() if bul(adlar, b) >= 0}
    eksen = lambda v: np.eye(3)[np.abs(v).argmax()] * np.sign(v[np.abs(v).argmax()])
    yuk = eksen(k['Head'] - k['Pelvis']); sol = eksen(k['L Thigh'] - k['R Thigh']); R = np.stack([sol, yuk, np.cross(sol, yuk)])
    P = np.concatenate([q.P for q in parcalar]) @ R.T; alt = P[:, 1].min(); boy = P[:, 1].max() - alt; orta = (R @ k['Pelvis'])[[0, 2]]; kay = np.array([orta[0], alt, orta[1]])
    don = lambda p: (p @ R.T - kay) / boy
    for q in parcalar: q.P = don(q.P); q.N = q.N @ R.T; q.N /= np.linalg.norm(q.N, axis=1, keepdims=True) + 1e-12
    return {a: don(v) for a, v in k.items()}, don(yer)


def dosyadan(yol, kanal=slice(0, 3)):
    from PIL import Image
    Image.MAX_IMAGE_PIXELS = None; a = Image.open(yol); a = np.asarray(a); a = (a // 257).astype(np.uint8) if a.dtype != np.uint8 else a; a = a[..., None] if a.ndim == 2 else a
    if a.shape[2] == 1: a = np.repeat(a, 3, 2)
    a = a[..., kanal]; a = a[..., ::-1] if a.ndim == 3 else a; return np.ascontiguousarray(a if a.shape[0] <= 2048 else cv2.resize(a, (2048, 2048), interpolation=cv2.INTER_AREA))


def kaplama(ham, d):
    """Tablodaki dosya adlarından renk, normal ve orm. d: renk, normal, puruz, metal, ao. 'puruz' '-' ile başlarsa alfadaki parlaklığın tersidir; 'normal' '~' ile başlarsa yeşili ters çevrilir."""
    e = {'renk': dosyadan(f"{ham}/{d['renk']}") if d.get('renk') else np.full((512, 512, 3), 90, np.uint8)}; b = e['renk'].shape[0]; bir = lambda y, kanal=0: cv2.resize(dosyadan(f'{ham}/{y}', kanal), (b, b), interpolation=cv2.INTER_AREA)
    if d.get('normal'):
        y = d['normal']; n = dosyadan(f"{ham}/{y.lstrip('~')}")
        if y[0] == '~': n = n.copy(); n[..., 1] = 255 - n[..., 1]
        e['normal'] = cv2.resize(n, (b, b), interpolation=cv2.INTER_AREA)
    y = d.get('puruz'); pr = np.full((b, b), 215, np.uint8) if not y else 255 - bir(y[1:], 3) if y[0] == '-' else bir(y); ao = bir(d['ao']) if d.get('ao') else np.full((b, b), 255, np.uint8); e['orm'] = np.dstack([np.zeros_like(pr), pr, ao]); return e


def resim(g, i, boy=None):
    a = cv2.imdecode(np.frombuffer(g.image(g.j['textures'][i]['source']), np.uint8), cv2.IMREAD_COLOR)
    return a if boy is None or a.shape[0] == boy else cv2.resize(a, (boy, boy), interpolation=cv2.INTER_AREA)
