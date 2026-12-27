"""Eldivenli kolları üretir: açık lisanslı düz el ağının (taban.npz) üstüne kendi eldivenimiz, bilek bandımız ve kolumuz.
Çalıştırma (proje klasöründe): python Kaynak/silah/el/kol.py
Girdi: taban.npz, kol.npz (yalnız kemikleri ve bağlama duruşu)   Çıktı: kol.npz, Varliklar/silah/kol_*.jpg

Model elin uzayında, milimetreyle kurulur: bilek (0,0,0), +Y orta parmağın köküne, +X serçeden işarete, +Z elin sırtına.
Yalnız sol kol çizilir; iskelet bakışımlı olduğu için sağ kol onun aynasıdır.
"""
import os
import sys

import cv2
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
from glb import Mesh, join, swing, unit

OUT = "Varliklar/silah/"
LONG = ("index", "middle", "ring", "pinky")
FINGERS = ("thumb",) + LONG
KEYS = ["hand", *((f, k) for f in FINGERS for k in range(3)), "fore", "upper"]  # Köşelerin bağlandığı bölgeler.
TIPS = {"thumb": (2.0, 28.4, -2.4), "index": (0.7, 22.2, 0.6), "middle": (0.4, 26.9, 0), "ring": (-0.4, 23.4, -0.1), "pinky": (1.7, 19.1, 0.6)}  # Son boğumun ucu, kendi kemiğinde.
THICK = 0.97  # Parmakların kalınlık payı.
SPLITS = 1000  # Hafif elde bölünen kenar sayısı; her biri iki üçgen ekler.


def smooth(x, a, b):
    x = np.clip((x - a) / (b - a), 0, 1)
    return x * x * (3 - 2 * x)


def bell(x, width, power=1):
    return np.exp(-np.square(x / width) ** power)


def hand_frame(wrist, index, middle, pinky):
    y = unit(middle - wrist)
    z = unit(np.cross(index - pinky, y))
    return np.stack([np.cross(y, z), y, z], -1)


def normals(p, f):
    """Yumuşak normaller; aynı yerdeki köşeler birleşir."""
    key = np.unique(p.round(3), axis=0, return_inverse=True)[1].reshape(-1)
    face, out = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]), np.zeros((key.max() + 1, 3))
    for k in range(3):
        np.add.at(out, key[f[:, k]], face)
    return unit(out + 1e-12)[key]


class Part:
    """Ağın bir parçası. faces normalleri, low oyuna gidecek üçgenleri verir; ikisi aynı köşeleri kullanır."""

    def __init__(self, points, uv, weights, faces, low=None):
        self.points, self.uv, self.weights, self.faces, self.low = points, uv, weights, faces, faces if low is None else low


def grid(rows, cols, down=1, right=1):
    """Satır satır dizilmiş köşelerin üçgenleri; down, right: kaç satırda ve sütunda bir alınacağı."""
    i, j = np.meshgrid(np.arange(0, rows - 1, down), np.arange(0, cols - 1, right), indexing="ij")
    a, b = i * cols + j, (i + down) * cols + j
    return np.concatenate([np.stack([a, b, a + right], -1).reshape(-1, 3), np.stack([b, b + right, a + right], -1).reshape(-1, 3)])


def outward(p, out, *faces):
    """Üçgenleri dışarı (out yönüne) baktırır."""
    f = faces[0]
    flip = (np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]) * out[f[:, 0]]).sum() < 0
    return [g[:, ::-1] if flip else g for g in faces]


# ------------------------------------------------------------------ Taban el

class Base:
    """Taban elin ağı ve eklemleri, elin uzayında."""

    def __init__(self):
        z = np.load(f"{HERE}/taban.npz")
        names, at = list(z["eklem"]), z["yer"].astype(float)
        spot = lambda n: at[names.index(n)]
        wrist = spot("L_Wrist")
        frame = hand_frame(wrist, *(spot(f"L_{f}_Proximal") for f in ("index", "middle", "pinky")))
        local = lambda p: (p - wrist) @ frame * 1000
        bones = {f: ["L_thumb_Proximal", "L_thumb_a", "L_thumb_b"] if f == "thumb" else [f"L_{f}_{k}" for k in ("Proximal", "b", "c")] for f in FINGERS}
        table = {"L_Wrist": "hand", "Elbow": "fore"} | {n: (f, k) for f in FINGERS for k, n in enumerate(bones[f])}
        self.points, self.faces = local(z["kose"].astype(float)), z["ucgen"].astype(int)
        self.weights = np.zeros((len(self.points), len(KEYS)))
        self.weights[:, [KEYS.index(table[n]) for n in names]] = z["pay"]
        self.elbow = local(spot("Elbow"))
        self.along = unit(self.elbow)  # Bilekten dirseğe.
        self.chain = {}
        for f in FINGERS:
            line = [local(spot(n)) for n in bones[f]]
            tip = self.points[self.weights[:, KEYS.index((f, 2))] > 0.5] - line[2]
            far = np.linalg.norm(tip, axis=1)
            way = unit(tip[far > far.max() * 0.7].mean(0))
            self.chain[f] = np.array(line + [line[2] + way * np.quantile(tip @ way, 0.995)])
        self.lengths = {f: np.linalg.norm(np.diff(c, axis=0), axis=1) for f, c in self.chain.items()}


def divide(p, w, f):
    """Üçgenleri dörde böler ve yumuşatır (Loop); ağırlıklar doğrusal gider. Sonda hafif ağı ve onun üçgenlerinin eski üçgenlerini verir."""
    edges = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1)
    ends, index, count = np.unique(edges, axis=0, return_inverse=True, return_counts=True)
    index = index.reshape(-1)
    across = np.zeros((len(ends), 3))
    np.add.at(across, index, p[np.concatenate([f[:, 2], f[:, 0], f[:, 1]])])
    inner = (count == 2)[:, None]
    middle = np.where(inner, p[ends].sum(1) * 0.375 + across * 0.125, p[ends].mean(1))

    def around(pairs):
        total, n = np.zeros_like(p), np.zeros((len(p), 1))
        for a, b in (pairs.T, pairs.T[::-1]):
            np.add.at(total, a, p[b])
            np.add.at(n, a, 1)
        return total, n

    (near, n), (rim, on) = around(ends), around(ends[~inner[:, 0]])
    share = np.where(n > 3, 3 / (8 * n.clip(1)), 3 / 16)
    kept = np.where(on > 0, p * 0.75 + rim * 0.25 / on.clip(1), p * (1 - n * share) + near * share)
    m = index.reshape(3, -1).T + len(p)
    a, b, c = f.T
    faces = np.concatenate([np.stack(t, 1) for t in ((a, m[:, 0], m[:, 2]), (b, m[:, 1], m[:, 0]), (c, m[:, 2], m[:, 1]), m.T)])
    points = np.concatenate([kept, middle])

    # Hafif ağ: yalnız yuvarlaklığı en çok bozacak kenarlar bölünür; komşu üçgenler aynı kenarı paylaştığı için çatlak kalmaz.
    bend = np.linalg.norm(middle - kept[ends].mean(1), axis=1)
    split = (bend >= np.sort(bend)[-SPLITS])[index].reshape(3, -1).T
    low = []
    for k in range(3):  # Bir ya da iki kenarı bölünen üçgen, o kenarlar başa gelecek biçimde döndürülür.
        (a, b, c), (ab, bc, _), (one, two, three) = f[:, np.roll(range(3), -k)].T, m[:, np.roll(range(3), -k)].T, split[:, np.roll(range(3), -k)].T
        alone, pair = one & ~two & ~three, one & two & ~three
        low += [(t, np.stack(v, 1)[t]) for t, v in ((alone, (a, ab, c)), (alone, (ab, b, c)), (pair, (ab, b, bc)), (pair, (a, ab, bc)), (pair, (a, bc, c)))]
    whole, every = ~split.any(1), split.all(1)
    low += [(whole, f[whole])] + [(every, part[every]) for part in np.split(faces, 4)]
    owner = np.concatenate([np.nonzero(t)[0] for t, _ in low])
    return points, np.concatenate([w, w[ends].mean(1)]), faces, np.concatenate([v for _, v in low]), owner


# ------------------------------------------------------------------ Eldivenin açılımı: parmaklar üstte yan yana, avuç altta, sert parçalar sağda

PX = 2048
FINGER_PX, FINGER_WIDE, FINGER_HIGH, FINGER_LOW = 6.4, 64.0, 118.0, 14.0  # mm başına piksel; parmak sütununun eni, boyu ve kökten aşağı payı (mm)
PALM_PX, PALM_WIDE, PALM_HIGH, PALM_LOW = 8.0, 214.0, 158.0, 44.0
PALM_TOP, FINGER_END, PLATES = FINGER_HIGH * FINGER_PX, 704, 1800
ROUND = {"thumb": 58.0, "index": 52.0, "middle": 52.0, "ring": 50.0, "pinky": 46.0, "palm": 190.0}  # Çevreler (mm)
STRAP, STRAP_PX, STRAP_AT, STRAP_HALF = (24, 716), 8.0, -5.5, 9.5  # Bandın dokudaki köşesi, ölçeği; bilekten yeri ve yarı eni (mm)
_t = np.linspace(-np.pi, np.pi, 2001)
_arc = np.r_[0, np.cumsum(np.hypot(np.diff(41 * np.sin(_t)), np.diff(17 * np.cos(_t))))]  # Avucun kesiti elips sayılır.


def finger_uv(finger, x, v):
    """x: sırt ortasından çevre boyunca, v: kökten uca (mm)."""
    return np.stack([(FINGERS.index(finger) + 0.5 + x / ROUND[finger]) * FINGER_WIDE * FINGER_PX, (FINGER_HIGH - FINGER_LOW - v) * FINGER_PX], -1) / PX


def palm_uv(x, v):
    return np.stack([(0.5 + x / ROUND["palm"]) * PALM_WIDE * PALM_PX + 40, PALM_TOP + (PALM_HIGH - PALM_LOW - v) * PALM_PX], -1) / PX


def around_finger(base, finger, q):
    chain, best = base.chain[finger], np.full(len(q), 1e9)
    x, v, start = np.zeros(len(q)), np.zeros(len(q)), 0
    back = unit(np.array([0.55, -0.2, 0.8])) if finger == "thumb" else np.array([0, 0, 1.0])
    for k in range(3):
        d, length = unit(chain[k + 1] - chain[k]), base.lengths[finger][k]
        rel = q - chain[k]
        t = rel @ d
        held = np.clip(t, -1e3 if k == 0 else 0, 1e3 if k == 2 else length)
        far = np.linalg.norm(rel - held[:, None] * d, axis=1) + np.abs(t - held) * 0.01
        up = unit(back - (back @ d) * d)
        near = far < best
        best[near], x[near], v[near] = far[near], np.arctan2(rel @ np.cross(d, up), rel @ up)[near] / (2 * np.pi) * ROUND[finger], start + t[near]
        start += length
    return x, v


def around_palm(q):
    x0, z0 = np.interp(q[:, 1], [0, 40, 100], [0, -4, -11]), np.interp(q[:, 1], [-60, 0, 30], [5, 3, -3])
    return (np.interp(np.arctan2((q[:, 0] - x0) / 41, (q[:, 2] - z0) / 17), _t, _arc / _arc[-1]) - 0.5) * ROUND["palm"], q[:, 1]


def unwrap(base, p, w, f):
    """Tabanın her üçgenini en çok bağlı olduğu parmağa ya da avuca verir, sonra ağı yumuşatıp açar; köşeler doku yerine göre ayrılır."""
    share = np.stack([w[:, [KEYS.index((name, k)) for k in range(3)]].sum(1) for name in FINGERS], 1)
    chart = np.c_[share, 1.0001 - share.sum(1)][f].mean(1).argmax(1)
    p, w, fine, low, owner = divide(p, w, f)
    faces, chart = np.concatenate([fine, low]), np.concatenate([np.tile(chart, 4), chart[owner]])
    corner, uv = faces.reshape(-1), np.empty((len(faces), 3, 2))
    for c, name in enumerate(FINGERS + ("palm",)):
        x, v = around_palm(p) if name == "palm" else around_finger(base, name, p)
        x, v = x[faces[chart == c]], v[faces[chart == c]]
        x += ROUND[name] * ((np.ptp(x, axis=1) > ROUND[name] / 2)[:, None] & (x < 0))  # Avuç içindeki dikişi aşan üçgen.
        uv[chart == c] = palm_uv(x, v) if name == "palm" else finger_uv(name, x, v)
    _, first, index = np.unique(np.c_[corner, (uv.reshape(-1, 2) * 1e6).round()], axis=0, return_index=True, return_inverse=True)
    index = index.reshape(-1, 3)
    return Part(p[corner[first]], uv.reshape(-1, 2)[first], w[corner[first]], index[:len(fine)], index[len(fine):]), chart[first // 3]


class Skin:
    """Eldivenin yüzeyi: verilen doku yerindeki nokta, normal ve ağırlıklar."""

    def __init__(self, part):
        self.part, self.normals, self.at = part, normals(part.points, part.faces), part.uv[part.faces]
        a, b, c = self.at.swapaxes(0, 1)
        flat = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (c[:, 0] - a[:, 0]) * (b[:, 1] - a[:, 1])
        self.area = np.where(np.abs(flat) < 1e-12, 1e-12, flat)

    def __call__(self, uv):
        rows = []
        for x, y in uv:
            a, b, c = self.at.swapaxes(0, 1)
            u = ((x - a[:, 0]) * (c[:, 1] - a[:, 1]) - (c[:, 0] - a[:, 0]) * (y - a[:, 1])) / self.area
            v = ((b[:, 0] - a[:, 0]) * (y - a[:, 1]) - (x - a[:, 0]) * (b[:, 1] - a[:, 1])) / self.area
            k = (np.maximum(0, -np.minimum(np.minimum(u, v), 1 - u - v)) + np.linalg.norm(self.at.mean(1) - (x, y), axis=1) * 1e-3).argmin()
            share = np.clip([1 - u[k] - v[k], u[k], v[k]], 0, 1)
            rows.append((self.part.faces[k], share / share.sum()))
        i, share = (np.array(r) for r in zip(*rows))
        mix = lambda values: np.einsum("nk,nkj->nj", share, values[i])
        return mix(self.part.points), unit(mix(self.normals)), mix(self.part.weights)


# ------------------------------------------------------------------ Sert parçalar ve bilek bandı

class Plates:
    """Eldivenin üstüne oturan yumuşak köşeli parçalar. slots: her parçanın dokudaki ölçeği, köşesi ve yarı boyu; covers: örttüğü alanın dokudaki sınırı."""

    def __init__(self, base, skin):
        self.skin, self.parts, self.slots, self.covers, self.low = skin, [], {}, [], 930
        knots = np.array([22.0, 1.0, -19.0, -37.0]) + 6.5
        lobes = lambda x, y: 1.5 * bell(x[..., None] - knots, 6.2).sum(-1) * bell(y - 2, 8)
        self.add("yumruk", 3.0, (36.5, 9.0), (-6.5, -12.5), 7.0, 3.0, 0.6, lambda x, y: palm_uv(x, y + 91 - 0.0115 * np.square(x - 4)), (10, 4), lobes)
        self.add("sirt", 3.0, (19.0, 11.0), (-2.0, 46.0), 6.0, 1.5, 0.5, palm_uv, (5, 4))
        for f in FINGERS:
            a, b, _ = base.lengths[f]
            place = lambda x, y, f=f: finger_uv(f, x, y)
            if f == "thumb":
                self.add(f, 5.0, (7.5, 9.0), (0, a + 12.5), 5.0, 1.5, 0.5, place, (4, 4))
                continue
            self.add(f + "1", 5.0, (6.8, a * 0.29), (0, a * 0.53), 4.5, 1.7, 0.5, place, (4, 4))
            self.add(f + "2", 5.0, (5.8, b * 0.29), (0, a + b * 0.54), 4.0, 1.3, 0.5, place, (4, 3))
        self.strap(base)

    def add(self, name, scale, half, at, corner, height, sink, place, cells, lobes=None, weights=None):
        """half, at: yarı boyu ve yeri (mm). sink: kenarının eldivene gömülmesi. cells: oyuna giden ızgaranın yarı bölme sayısı."""
        n, m = (8 * c + 1 for c in cells)
        x, y = np.meshgrid(*(np.sin(np.linspace(-1, 1, k) * np.pi / 2) * h for k, h in zip((n, m), half)), indexing="ij")
        inner = np.array(half) - corner
        over = np.abs(x) - inner[0], np.abs(y) - inner[1]
        round_ = (over[0] > 0) & (over[1] > 0)  # Izgaranın köşeleri yaya çekilir.
        pull = np.where(round_, np.maximum(*over) / np.hypot(*over).clip(1e-6), 1)
        x, y = (np.where(round_, np.sign(v) * (i + o * pull), v).ravel() for v, i, o in zip((x, y), inner, over))
        over = np.abs(x) - inner[0], np.abs(y) - inner[1]
        depth = corner - np.hypot(np.maximum(over[0], 0), np.maximum(over[1], 0)) - np.minimum(np.maximum(*over), 0)
        rise = (height + sink) * np.sqrt(1 - np.square(1 - np.clip(depth / 2.2, 0, 1))) - sink + (lobes(x, y) * np.clip(depth / 5, 0, 1) if lobes else 0)
        where = place(at[0] + x, at[1] + y)
        p, out, w = self.skin(where)
        slot = np.array([1812, self.low])
        self.slots[name], self.low = (scale, slot, half), self.low + int(2 * half[1] * scale) + 14
        p = p + out * rise[:, None]
        self.parts.append(Part(p, (slot + np.stack([x + half[0], half[1] - y], -1) * scale) / PX, w if weights is None else np.tile(weights, (len(p), 1)), *outward(p, out, grid(n, m), grid(n, m, 4, 4))))
        ring = where.reshape(n, m, 2)[4:-4, 4:-4]
        self.covers.append(np.concatenate([ring[:, 0], ring[-1], ring[::-1, -1], ring[0, ::-1]]))

    def strap(self, base):
        """Bilek bandı sert bir halkadır: çukurları izlemez, el bükülünce dalgalanmaz. Alt ucu kolun içine uzanıp içini kapatır."""
        n, across = 80, np.array([-3.6, -1, -0.97, -0.8, 0.8, 0.97, 1, 1])  # Kesitin noktaları ve yükseklikleri.
        high = np.array([-1.0, 0.6, 1.6, 2, 2, 1.6, 0.6, -3])
        a, t = np.meshgrid(np.arange(n + 1) / n - 0.5, across, indexing="ij")
        p, _, w = self.skin(palm_uv(np.clip(a, -0.499, 0.499) * ROUND["palm"], STRAP_AT + t * STRAP_HALF).reshape(-1, 2))
        ring = p.reshape(n + 1, -1, 3)[:n]
        gap = (np.arange(n)[:, None] - np.arange(n) + n / 2) % n - n / 2
        soft = bell(gap, 5.4)
        soft /= soft.sum(1, keepdims=True)
        smoothed = np.einsum("ij,jkl->ikl", soft, ring)
        out = unit((smoothed - ring.mean(0)) * [1, 0, 1])
        bump = np.einsum("ij,jk->ik", soft, np.maximum(((ring - smoothed) * out).sum(-1), 0)) * 1.6 + 0.4
        ring = smoothed + out * (bump + high)[..., None]
        p, out = (np.concatenate([v, v[:1]]).reshape(-1, 3) for v in (ring, out))
        self.hold = w.reshape(n + 1, -1, len(KEYS))[:, 1:].mean((0, 1))
        w = np.where((t < -1).reshape(-1, 1), w, self.hold)
        uv = (np.array(STRAP) + np.stack([(a + 0.5) * ROUND["palm"], (1 - t.clip(-1)) * STRAP_HALF], -1).reshape(-1, 2) * STRAP_PX) / PX
        self.parts.append(Part(p, uv, w, *outward(p, out, grid(n + 1, len(across)), grid(n + 1, len(across), 2))))
        self.add("tutamak", 5.0, (13.0, 7.0), (12.0, STRAP_AT + 1.5), 4.0, 4.4, -1.2, palm_uv, (4, 3), weights=self.hold)


# ------------------------------------------------------------------ Kol

ROWS = [10, 14, 45, 90, 150, 219, 300, 420, 505]  # Bilekten omuza yerler (mm) ve oradaki yarı en, yarı kalınlık.
WIDE, THIN = [38, 39.5, 41, 44, 48.5, 52, 56, 62, 66], [29, 30.5, 34, 39, 45, 50, 55, 61, 66]
SLEEVE_LONG, SLEEVE_ROUND, UPPER = 256, 300, 290  # Kol dokusunun boyu ve eni, üst kolun boyu (mm)


def sleeve(base):
    """Bilekten omuza düz kol: ağzı içe kıvrık, lastikli bilekliği var, bilekte ve dirsekte yumuşak kıvrımlıdır."""
    s, a = np.meshgrid(np.r_[24, 16, 12, 10.6, np.linspace(10, ROWS[-1], 89)], np.linspace(-np.pi, np.pi, 49), indexing="ij")
    side = unit(np.cross(base.along, [0, 0, 1.0]))
    up = np.cross(side, base.along)
    wave = lambda length, phase, tilt: np.sin(s / length + tilt * np.sin(a + phase) + phase * 3) * np.clip(np.cos(a - phase) * 0.8 + 0.35, 0, 1)
    deep = bell(s - 62, 30) * 1.5 + bell(s - 215, 62) * 2.6 + 0.8 * smooth(s, 55, 110)
    grow = (wave(7.5, 0.6, 1.5) + 0.8 * wave(10.5, 2.6, -1.8) + 0.7 * wave(13, 4.4, 1.2)) * deep * smooth(s, 40, 62) + 1.1 * smooth(s, 9.5, 12) * (1 - smooth(s, 38, 40.5))
    grow[:4] -= np.array([4.5, 4.0, 2.6, 0.9])[:, None]
    middle = base.along * s[..., None] + np.array([0, 0, 1.0]) * np.interp(s, [0, 60], [4, 1])[..., None]
    out = side * ((np.interp(s, ROWS, WIDE) + grow) * np.sin(a))[..., None] + up * ((np.interp(s, ROWS, THIN) + grow) * np.cos(a))[..., None]
    p, out, s = (middle + out).reshape(-1, 3), out.reshape(-1, 3), s.ravel()
    elbow = np.linalg.norm(base.elbow)
    upper, hand = smooth(s, elbow - 42, elbow + 42), 0.45 * (1 - smooth(s, 6, 34))
    w = np.zeros((len(p), len(KEYS)))
    w[:, KEYS.index("hand")], w[:, KEYS.index("fore")], w[:, KEYS.index("upper")] = hand, (1 - upper) * (1 - hand), upper
    v = np.where(s < SLEEVE_LONG, s, SLEEVE_LONG - (s - SLEEVE_LONG) * 0.75)  # Dirsekten yukarısı ekranda görünmez; dokuyu geri geri kullanır.
    return Part(p, np.stack([(a.ravel() + np.pi) / (2 * np.pi), v / SLEEVE_LONG], -1), w, *outward(p, out, grid(93, 49), grid(93, 49, 2, 2)))


# ------------------------------------------------------------------ Bizim iskelete giydirme

class Fit:
    """Taban elin duruşunu bizim sol elin bağlama duruşuna götürür; eklemler çakıştığı için hareketler hiç değişmez."""

    def __init__(self, base, names, bind):
        self.names = names
        self.at = lambda bone: bind[names.index(f"DEF-{bone}")]
        joint = lambda bone: self.at(bone)[:3, 3]
        self.wrist, self.seg = joint("hand_L"), {}
        chain = {}
        for f in FINGERS:
            bones = [f"{'' if f == 'thumb' else 'f_'}{f}_0{k}_L" for k in (1, 2, 3)]
            last = self.at(bones[2])
            chain[f] = [joint(b) for b in bones] + [last[:3, 3] + last[:3, :3] @ np.array(TIPS[f]) / 1000]
        self.roots = np.array([chain[f][0] for f in LONG])
        self.frame = hand_frame(self.wrist, *(chain[f][0] for f in ("index", "middle", "pinky")))
        self.reach = np.linalg.norm(chain["middle"][0] - self.wrist)
        wide = (chain["index"][0] - chain["pinky"][0]) @ self.frame[:, 0] / (base.chain["index"][0] - base.chain["pinky"][0])[0]
        long = self.reach / np.linalg.norm(base.chain["middle"][0])
        self.scale = np.sqrt(wide * long)
        self.palm = self.frame @ np.diag([wide, long, self.scale])
        # Parmak kökleri tam otursun diye avuca eklenen yumuşak kayma.
        self.pins = np.array([np.zeros(3)] + [base.chain[f][0] for f in LONG + ("thumb",)]) @ self.palm.T + self.wrist
        away = np.array([self.wrist] + [chain[f][0] for f in LONG + ("thumb",)]) - self.pins
        self.pull = np.linalg.solve(self.near(self.pins), away)
        for f in FINGERS:
            turned = self.frame
            for k in range(3):
                turned = self.segment((f, k), turned, base.chain[f][k], base.chain[f][k + 1], chain[f][k], chain[f][k + 1], self.scale * THICK)
        self.elbow, self.shoulder = joint("forearm_L"), joint("upper_arm_L")
        turned = self.segment("fore", self.frame, np.zeros(3), base.elbow, self.wrist, self.elbow, self.scale)
        self.segment("upper", turned, base.elbow, base.elbow + base.along * UPPER, self.elbow, self.shoulder, self.scale)

    def near(self, p):
        return bell(np.linalg.norm(p[:, None] - self.pins, axis=-1), 0.03)

    def segment(self, key, turned, a, b, start, end, thick):
        """a-b çubuğunu start-end çubuğuna götürür: boyu kemiğe uyar, kalınlığı thick oranındadır."""
        d = unit(b - a)
        turned = swing((turned @ d)[None], unit(end - start)[None])[0] @ turned
        grow = np.linalg.norm(end - start) / np.linalg.norm(b - a)
        self.seg[key] = (a, start, turned @ (np.eye(3) * thick + (grow - thick) * np.outer(d, d)))
        return turned

    def __call__(self, part):
        p, w = np.zeros_like(part.points), part.weights / part.weights.sum(1, keepdims=True)
        for k, key in enumerate(KEYS):
            if key == "hand":
                spot = part.points @ self.palm.T + self.wrist
                spot = spot + self.near(spot) @ self.pull
            else:
                a, start, m = self.seg[key]
                spot = start + (part.points - a) @ m.T
            p += spot * w[:, k, None]
        bones = np.zeros((len(p), len(self.names)))

        def give(bone, share):
            bones[:, self.names.index(f"DEF-{bone}")] += share

        for k, key in enumerate(KEYS):
            if key == "hand":  # Avuç, parmak köklerine doğru tarak kemiklerine geçer.
                rel = (p - self.wrist) @ self.frame
                far = smooth(rel[:, 1] / self.reach, 0.25, 0.85)
                side = bell(rel[:, :1] - (self.roots - self.wrist) @ self.frame[:, 0], 0.010) + 1e-9
                give("hand_L", w[:, k] * (1 - far))
                for i in range(4):
                    give(f"palm_0{i + 1}_L", w[:, k] * far * (side[:, i] / side.sum(1)))
            elif key in ("fore", "upper"):  # Kolun iki kemiği burulmayı paylaşır.
                a, b, bone = (self.elbow, self.wrist, "forearm_L") if key == "fore" else (self.shoulder, self.elbow, "upper_arm_L")
                share = smooth((p - a) @ unit(b - a) / np.linalg.norm(b - a), 0.3, 0.75)
                give(bone, w[:, k] * (1 - share))
                give(bone + "_001", w[:, k] * share)
            else:
                give(f"{'' if key[0] == 'thumb' else 'f_'}{key[0]}_0{key[1] + 1}_L", w[:, k])
        most = np.argsort(-bones, axis=1)[:, :4]
        share = np.take_along_axis(bones, most, 1)
        return Mesh(p, normals(p * 1000, part.faces), part.uv, part.low, most, share / share.sum(1, keepdims=True))


def mirrored(mesh, names, bind):
    """Sol kolun aynası: sağ kol."""
    other = np.array([names.index(n.replace("_L", "_R")) if "_L" in n else k for k, n in enumerate(names)])
    middle = bind[names.index("DEF-hand_L"), 0, 3] + bind[names.index("DEF-hand_R"), 0, 3]
    return Mesh(mesh.points * [-1, 1, 1] + [middle, 0, 0], mesh.normals * [-1, 1, 1], mesh.uv, mesh.faces[:, ::-1], other[mesh.joints], mesh.weights)


# ------------------------------------------------------------------ Dokular (yükseklikler mm)

BASE, PALM, BAND, PAD, WEAR = "333a47", "252b37", "1f2530", "525b6c", "474c57"
TEAMS = {"mavi": {"kol": "22304c", "koyu": "182030", "cizgi": "2f62ac"}, "kirmizi": {"kol": "421d23", "koyu": "28151a", "cizgi": "a5322e"}}
rgb = lambda code: np.array([int(code[i:i + 2], 16) for i in (0, 2, 4)], np.float32)
dice = np.random.default_rng(7)


def noise(size, soft):
    n = cv2.GaussianBlur(dice.random((size, size)).astype(np.float32), (0, 0), soft)
    return (n - n.mean()) / n.std()


def stitches(away, along, every):
    """away: dikişe uzaklık, along: dikiş boyunca yer (mm)."""
    return bell(away, 0.3) * (np.sin(along * 2 * np.pi / every) > -0.32)


def rounded(x, y, half, corner):
    """Yuvarlak köşeli dikdörtgenin kenarına uzaklık; içeride eksi."""
    x, y = np.abs(x) - half[0] + corner, np.abs(y) - half[1] + corner
    return np.hypot(np.maximum(x, 0), np.maximum(y, 0)) + np.minimum(np.maximum(x, y), 0) - corner


def normal_map(height, across, down):
    """across, down: milimetre başına piksel."""
    h = np.pad(height, 1, mode="edge").astype(np.float32)
    n = np.stack([(h[1:-1, :-2] - h[1:-1, 2:]) / 2 * across, (h[2:, 1:-1] - h[:-2, 1:-1]) / 2 * down, np.ones_like(height, np.float32)], -1)
    return (unit(n) * 0.5 + 0.5) * 255


def shared(part, chart):
    """Birden çok açılımda bulunan köşeler: parmakların avuca birleştiği çizgi."""
    key = np.unique(part.points.round(3), axis=0, return_inverse=True)[1].reshape(-1)
    return np.array([len(np.unique(chart[key == k])) > 1 for k in range(key.max() + 1)])[key]


def thumb_hem(base, part, chart):
    """Başparmak parçasının dikişle bittiği düzgün eğri: çevredeki yere (mm) göre kökten uzaklığı."""
    waves = lambda x: np.stack([np.ones_like(x)] + [wave(k * 2 * np.pi * x / ROUND["thumb"]) for k in (1, 2) for wave in (np.cos, np.sin)], -1)
    x, v = around_finger(base, "thumb", part.points[shared(part, chart) & (chart == 0)])
    fit = np.linalg.lstsq(waves(x), v, rcond=None)[0]
    lift = (v - waves(x) @ fit).max() + 2
    return lambda x: waves(x) @ fit + lift


def meeting(part, chart):
    """Parmak ve avuç açılımlarının birleştiği yerler. Her doku noktası için: birleşme çizgisine uzaklık (mm) ve avuç derisinin payı.

    İkisi de yüzeydeki yere bağlıdır; bu yüzden çizginin iki yanında aynı değeri alırlar.
    """
    line = part.points[shared(part, chart)]
    gap = np.array([np.linalg.norm(line - p, axis=1).min() for p in part.points])
    values = np.stack([gap, smooth(np.abs(around_palm(part.points)[0]), 42, 53)], -1)
    small = PX // 4
    out, known, corners = np.zeros((small, small, 2), np.float32), np.zeros((small, small, 1), np.float32), part.uv[part.faces] * small - 0.5
    for t, spot in zip(part.faces, corners):
        x0, y0 = np.floor(spot.min(0)).astype(int).clip(0)
        x1, y1 = np.ceil(spot.max(0)).astype(int).clip(0, small - 1) + 1
        x, y = np.meshgrid(np.arange(x0, x1), np.arange(y0, y1))
        m = np.c_[spot[1] - spot[0], spot[2] - spot[0]]
        if abs(np.linalg.det(m)) < 1e-9:
            continue
        u, v = np.einsum("ij,jyx->iyx", np.linalg.inv(m), np.stack([x - spot[0, 0], y - spot[0, 1]]))
        inside = (u > -0.05) & (v > -0.05) & (u + v < 1.05)
        out[y0:y1, x0:x1][inside] = (np.stack([1 - u - v, u, v], -1) @ values[t])[inside]
        known[y0:y1, x0:x1][inside] = 1
    spread = lambda layer: cv2.blur(layer, (5, 5)).reshape(small, small, -1)
    out = np.where(known > 0, out, spread(out) / spread(known).clip(1e-6))  # Kenarların dışı da dolar.
    return cv2.split(cv2.resize(out.astype(np.float32), (PX, PX), interpolation=cv2.INTER_LINEAR))


class Sheet:
    """Doku yaprağı: yükseklik, boya, pürüz ve gölge katmanları."""

    def __init__(self, color, rough, rows=PX):
        self.height, self.shade, self.line = (np.zeros((rows, PX), np.float32) for _ in range(3))
        self.rough, self.ao = np.full((rows, PX), rough, np.float32), np.full((rows, PX), 0.8, np.float32)
        self.color = np.tile(rgb(color), (rows, PX, 1))

    def paint(self, mask, color=None, rough=None):
        mask = np.asarray(mask, np.float32)
        if color:
            self.color += (rgb(color) - self.color) * mask[..., None]
        if rough:
            self.rough += (rough - self.rough) * mask

    def seam(self, mask, away, along=None, inset=0.0, every=2.7):
        """Çökük dikiş yeri ve yanında iplik."""
        self.height -= 0.5 * bell(away, 0.4) * mask
        self.ao *= 1 - 0.45 * bell(away, 1.1) * mask
        if along is not None:
            self.thread(mask, away - inset, along, every)

    def thread(self, mask, away, along, every=2.7, light=0.5):
        s = stitches(away, along, every) * mask
        self.height += 0.2 * s
        self.shade += light * s


def glove(base, part, chart, plates):
    """Eldiven: sırtta örgü, avuçta deri, eklemlerde körük, sert parçalarda kauçuk."""
    out, (y, x) = Sheet(BASE, 0.86), np.mgrid[0:PX, 0:PX].astype(np.float32)
    knit = lambda a, b, p: 0.07 * np.sin(a * 2 * np.pi / p) * np.cos(b * 2 * np.pi / (p * 1.25) + np.floor(a / p) * np.pi)
    for i, f in enumerate(FINGERS):
        part_ = x / FINGER_PX / FINGER_WIDE - i
        a, v = (part_ - 0.5) * ROUND[f], FINGER_HIGH - FINGER_LOW - y / FINGER_PX
        here, edge, joints = ((part_ >= 0) & (part_ < 1) & (y < FINGER_END)).astype(np.float32), ROUND[f] / 4, np.cumsum(base.lengths[f])
        inner = smooth(np.abs(a), edge - 0.3, edge + 0.3)
        back, inner = here * (1 - inner), here * inner
        out.height += back * knit(a, v, 1.25)
        out.paint(inner, PALM, 0.62)
        dots = np.exp(-(np.square((a + 60) % 2.2 - 1.1) + np.square((v + 60) % 2.2 - 1.1)) / 0.22)
        out.height += inner * 0.14 * dots * smooth(np.abs(a), edge + 1.5, edge + 2.5)
        for side in (-1, 1):
            out.seam(here, a - side * edge, v, -side * 1.6)
        for at in joints[:2]:
            fold, ripple = bell(v - at, 4.2, 2) * back, np.cos((v - at) * 2 * np.pi / 2.5)
            out.height += 0.34 * fold * ripple
            out.ao *= 1 - 0.22 * fold * (ripple < 0)
        if f in ("index", "thumb"):  # Tetik ve başparmak yanında aşınma yaması.
            out.paint(0.5 * here * np.exp(-np.square((np.abs(a) - ROUND[f] / 2) / 7) ** 2 - np.square((v - joints[2] + 10) / 7) ** 2), WEAR)
        out.seam(back, v - joints[2] + 11.5)
        cap = back * smooth(v, joints[2] - 11.5, joints[2] - 11)
        out.height += 0.15 * cap
        out.rough -= 0.12 * cap
    a, v = ((x - 40) / PALM_PX / PALM_WIDE - 0.5) * ROUND["palm"], PALM_HIGH - PALM_LOW - (y - PALM_TOP) / PALM_PX
    here = ((y > 912) & (x < PLATES - 10)).astype(np.float32)
    inner = here * smooth(np.abs(a), 47.2, 47.8)
    out.height += (here - inner) * knit(a, v, 1.4)
    out.paint(inner, PALM, 0.62)
    for side, bow in ((-1, 26.0), (1, 24.0)):
        out.seam(here, a - side * 47.5, v, -side * 1.7)
        out.seam(here * smooth(v, 8, 12) * (1 - smooth(v, 74, 80)), a - side * (bow + 7 * np.sin(np.clip((v - 5) / 85, 0, 1) * np.pi)), v, side * 1.7)
    for k in range(3):  # Bilek üstünde üç yay.
        rib = bell(v - 22 - k * 4.2 - 0.012 * a * a, 1.2, 2) * (1 - smooth(np.abs(a + 2), 15 - k * 2, 16.5 - k * 2)) * here
        out.height += 0.5 * rib
        out.rough -= 0.2 * rib
    tiles = np.exp(-np.square(((a + 300) % 5.5 - 2.75) / 2.3) ** 4 - np.square(((v + 300) % 5.5 - 2.75) / 2.3) ** 4)
    out.height += inner * (0.035 * noise(PX, 2.2) + 0.22 * tiles * smooth(np.abs(a), 60, 62) * smooth(v, 48, 50) * (1 - smooth(v, 82, 84)))

    gap, leather = meeting(part, chart)  # Açılımların birleştiği yerde kabartma söner, iki yan aynı renge iner.
    keep = np.where((y < FINGER_END) | ((y > 912) & (x < PLATES - 10)), smooth(gap, 2.5, 7), 1).astype(np.float32)
    thumb, a = ((x < FINGER_WIDE * FINGER_PX) & (y < FINGER_END)).astype(np.float32), x / FINGER_PX - FINGER_WIDE / 2
    a *= ROUND["thumb"] / FINGER_WIDE
    rise = (FINGER_HIGH - FINGER_LOW - y / FINGER_PX - thumb_hem(base, part, chart)(a)).astype(np.float32)
    keep += (smooth(rise, -0.4, 0.4) - keep) * thumb  # Başparmak dibinde geçiş, dikişle biten net bir parçadır.
    out.paint(1 - keep, BASE, 0.86)
    out.paint((1 - keep) * leather, PALM, 0.62)
    out.height, out.shade, out.ao = out.height * keep, out.shade * keep, 0.8 + (out.ao - 0.8) * keep
    out.seam(thumb, rise, a, 1.7)

    a, v = (x - STRAP[0]) / STRAP_PX, (y - STRAP[1]) / STRAP_PX
    here = ((a > -2.5) & (a < ROUND["palm"] + 2.5) & (v > -1.5) & (v < 2 * STRAP_HALF + 5)).astype(np.float32)
    out.height += here * 0.05 * np.sin(a * 2 * np.pi / 1.5 + np.pi * (np.floor(v / 1.6) % 2))
    out.paint(here, BAND, 0.8)
    out.line += here * bell(v - 6.2, 0.6, 4)
    for at in (2.2, 16.8):
        out.thread(here, v - at, a)

    here, grain = ((x >= PLATES) & (y > 905)).astype(np.float32), noise(PX, 1.0)
    out.paint(here, PAD, 0.46)
    out.rough += 0.03 * grain * here
    out.height += 0.012 * grain * here
    scale = np.where(y < FINGER_END, FINGER_PX, PALM_PX).astype(np.float32)
    for name, (px, slot, half) in plates.slots.items():
        a, v = (x - slot[0]) / px - half[0], half[1] - (y - slot[1]) / px
        here = ((np.abs(a) <= half[0] + 1) & (np.abs(v) <= half[1] + 1)).astype(np.float32)
        scale[here > 0] = px
        if name == "yumruk":
            for at in (18.0, -2.5, -21.5):
                out.height -= 0.5 * here * bell(a - at, 0.7) * (1 - smooth(np.abs(v), 6.5, 8))
        elif name == "sirt":  # Takım renginde ok.
            arrow = v - 0.3 * np.abs(a) + 2
            out.line += here * bell(arrow, 1.0, 2) * (1 - smooth(np.abs(a), 9.5, 10.3))
            out.height -= 0.3 * here * bell(arrow, 1.3, 2) * (1 - smooth(np.abs(a), 10, 10.8))
        elif name == "tutamak":
            out.line += here * bell(a - 7.5, 1.3, 4) * (1 - smooth(np.abs(v), 4.6, 5.2))
            out.height += 0.35 * here * bell((a + 40) % 3 - 1.5, 0.7, 2) * (a < 4) * (1 - smooth(np.abs(v), 5, 6))
    return out, scale, scale


def cloth():
    """Kol: ince dokuma, lastikli bileklik, dirsekte ve ön kolda dikili yama, yumuşak kıvrımlar."""
    rows = PX // 2
    out = Sheet("000000", 0.88, rows)
    out.ao[:] = 1
    a, v = np.meshgrid(((np.arange(PX) + 0.5) / PX - 0.5) * SLEEVE_ROUND, (np.arange(rows) + 0.5) / rows * SLEEVE_LONG)
    a, v = a.astype(np.float32), v.astype(np.float32)
    ribs = np.maximum(bell(a % 6.25 - 3.1, 0.47), bell(v % 6.4 - 3.2, 0.47))
    out.height += 0.035 * np.sin(a * 2 * np.pi / 0.9) * np.sin(v * 2 * np.pi / 1.1) + 0.05 * ribs
    dark = 1 - smooth(v, 38, 39.6)
    out.height += 0.10 * dark * np.sin(v * 2 * np.pi / 3.6)
    for at in (-75, 75):
        out.height -= 0.45 * bell(a - at, 0.35)
        for side in (-1.9, 1.9):
            out.thread(0.8, a - at - side, v, 3.2, 0.2)
    out.height -= 0.6 * bell(v - 40.6, 0.5)
    out.thread(0.8, v - 43, a, 3.2, 0.2)
    for at, half, corner in ((104, (33, 38), 9), (232, (46, 52), 14)):
        edge = rounded(a, v - at, half, corner)
        inside = 1 - smooth(edge, -0.4, 0.4)
        dark = np.maximum(dark, 0.55 * inside)
        out.height += 0.28 * inside - 0.25 * bell(edge, 0.4)
        out.thread(0.7, edge + 2.4, a + v, 3.6, 0.2)
    folds = 0
    for wide, high, share in ((95, 15, 1.0), (60, 8, 0.45)):
        n = np.pad(dice.standard_normal((rows, PX)).astype(np.float32), ((0, 0), (300, 300)), mode="wrap")
        n = cv2.GaussianBlur(n, (0, 0), sigmaX=wide, sigmaY=high)[:, 300:-300]
        folds = folds + share * n / n.std()
    shift = (18 * np.sin(np.arange(rows) / 170)).astype(int)[:, None]
    folds = np.take_along_axis(folds, (np.arange(PX) + shift) % PX, 1) * (1 - 0.85 * np.clip(dark / 0.55, 0, 1))
    out.height += 0.62 * folds * smooth(v, 41, 50) * (1 + 0.6 * bell(v - 70, 30))
    out.shade += 0.05 * ribs + 0.05 * np.clip(folds, -1.5, 1.5) + 0.035 * noise(PX, 40)[:rows]
    out.rough -= 0.12 * dark
    out.line += bell(v - 36.2, 0.95, 2)
    return out, dark, PX / SLEEVE_ROUND, rows / SLEEVE_LONG


def save(name, image, quality):
    """image: kırmızı, yeşil, mavi (0-255)."""
    ok, data = cv2.imencode(".jpg", image.round().clip(0, 255).astype(np.uint8)[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, quality])
    assert ok, name
    data.tofile(f"{OUT}{name}.jpg")


def write(name, sheet, across, down, look):
    """look: takımın renkleriyle boyasız renk katmanı."""
    save(f"{name}_normal", normal_map(sheet.height, across, down), 90)
    ao, rough = (cv2.resize(layer, None, fx=0.5, fy=0.5, interpolation=cv2.INTER_AREA) * 255 for layer in (sheet.ao, sheet.rough))
    save(f"{name}_arm", np.stack([ao, rough, np.zeros_like(ao)], -1), 90)
    line = sheet.line.clip(0, 1)[..., None]
    for team, colors in TEAMS.items():
        color = look(colors) * (1 + sheet.shade[..., None])
        save(f"{name}_{team}_renk", color * (1 - line) + rgb(colors["cizgi"]) * line, 93)


# ------------------------------------------------------------------ Birleştirme

def merged(parts):
    start = np.cumsum([0] + [len(p.points) for p in parts[:-1]])
    both = lambda key: np.concatenate([getattr(p, key) for p in parts])
    stack = lambda key: np.concatenate([getattr(p, key) + k for p, k in zip(parts, start)])
    return Part(both("points"), both("uv"), both("weights"), stack("faces"), stack("low"))


def covered(part, plates):
    """Sert parçaların altında bütünüyle kalan üçgenler."""
    mask = np.zeros((PX, PX), np.uint8)
    for edge in plates.covers:
        cv2.fillPoly(mask, [(edge * PX).round().astype(np.int32)], 1)
    seen = lambda uv: mask[tuple((uv[..., ::-1] * PX).astype(int).clip(0, PX - 1).T)].T > 0
    corners = part.uv[part.low]
    return seen(corners).all(1) & seen(corners.mean(1))


def main():
    old = np.load(f"{HERE}/kol.npz")
    names, bind = [str(n) for n in old["kemik"]], old["bag"].astype(float)
    base = Base()
    skin, chart = unwrap(base, base.points, base.weights, base.faces)
    plates, arm = Plates(base, Skin(skin)), sleeve(base)
    glove_sheet, across, down = glove(base, skin, chart, plates)
    write("kol_eldiven", glove_sheet, across, down, lambda team: glove_sheet.color)
    cloth_sheet, dark, across, down = cloth()
    write("kol_kumas", cloth_sheet, across, down, lambda team: rgb(team["kol"]) + (rgb(team["koyu"]) - rgb(team["kol"])) * dark[..., None])

    skin.low = skin.low[~covered(skin, plates) & (skin.points[skin.low][:, :, 1].max(1) > STRAP_AT - 4)]  # Bandın altı görünmez.
    fit, out = Fit(base, names, bind), {"kemik": old["kemik"], "bag": old["bag"]}
    for name, part in (("kol_kumas", arm), ("kol_eldiven", merged([skin] + plates.parts))):
        left = fit(part)
        left = left.part(np.ones(len(left.faces), bool))
        both = join([left, mirrored(left, names, bind)])
        print(name, len(both.faces), "üçgen,", len(both.points), "köşe")
        for key, values, kind in (("kose", both.points, np.float32), ("normal", both.normals, np.float32), ("uv", both.uv, np.float32),
                                  ("kemik", both.joints, np.uint16), ("pay", both.weights, np.float32), ("ucgen", both.faces, np.uint32)):
            out[f"{name}/{key}"] = values.astype(kind)
    np.savez_compressed(f"{HERE}/kol.npz", **out)


if __name__ == "__main__":
    main()
