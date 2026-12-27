"""Tabancayı ve bıçağı kodla çizer: ağları, dokuları ve eldivenli kollarla hareketleri. İkisi de oyunun kendi tasarımıdır.
Çalıştırma (proje klasöründe): python Kaynak/yakin.py [indirilen klasörü] [çıktı klasörü]
Kollar ve duruş, koşu, şarjör hareketleri silahlar.py'deki makineliden gelir (fps_uzi).

Ölçüler silahın gövdesinin uzayındadır: metre, sağ +X, yukarı +Y, ileri -Z. Çizimlerde yandan görünüş (ileri, yukarı) milimetredir.
"""
import os
import sys

import cv2
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from silahlar import FLIP, FPS, GUNS, Arms, Mesh, Model, Surface, Writer, hand_frame, join, level, pose, quaternion, reach, rigid, rotation, settle, swing, turn, unit

SHIFT = pose(np.eye(3), np.array([0.0076, 0, 0]))  # Makinelinin kabzası ortada değildir; bizimkiler x = 0'dadır.


# ------------------------------------------------------------------ Ağ kurma

def ears(loop):
    """Basit çokgeni üçgenlere böler (saat yönünün tersine)."""
    left, out = list(range(len(loop))), []
    cross = lambda a, b, c: (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    for _ in range(len(loop) ** 2):
        if len(left) < 4:
            break
        best = None
        for i in range(len(left)):
            a, b, c = (loop[left[k % len(left)]] for k in (i - 1, i, i + 1))
            if cross(a, b, c) <= 1e-9:
                continue
            others = [loop[k] for k in left if not any(np.allclose(loop[k], q) for q in (a, b, c))]
            if any(min(cross(a, b, p), cross(b, c, p), cross(c, a, p)) > 1e-9 for p in others):
                continue
            sharp = min(np.linalg.norm(a - b), np.linalg.norm(b - c)) / max(np.linalg.norm(a - c), 1e-9)
            if best is None or sharp > best[0]:
                best = (sharp, i)
        if best is None:  # Kalan köşe düz bir çizginin üstündedir.
            i = min(range(len(left)), key=lambda i: abs(cross(*(loop[left[k % len(left)]] for k in (i - 1, i, i + 1)))))
            left.pop(i)
            continue
        i = best[1]
        out.append((left[i - 1], left[i], left[(i + 1) % len(left)]))
        left.pop(i)
    if len(left) == 3:
        out.append(tuple(left))
    return out


def rounded(points, radius, steps=4):
    """Köşeleri yuvarlatılmış çokgen. radius: tek sayı ya da köşe başına."""
    points, out = np.array(points, float), []
    radius = np.broadcast_to(radius, len(points))
    for i, p in enumerate(points):
        a, b = points[i - 1] - p, points[(i + 1) % len(points)] - p
        la, lb = np.linalg.norm(a), np.linalg.norm(b)
        half = np.arccos(np.clip(a @ b / la / lb, -1, 1)) / 2
        cut = min(radius[i] / np.tan(half), la * 0.45, lb * 0.45) if radius[i] > 0 else 0
        if cut < 1e-3 or half > 1.55:
            out.append(p)
            continue
        start, end = p + a / la * cut, p + b / lb * cut
        for t in np.linspace(0, 1, steps + 1):  # Köşeyi izleyen ikinci derece eğri
            out.append(start * (1 - t) ** 2 + 2 * p * t * (1 - t) + end * t * t)
    return np.array(out)


def inset(loop, by):
    """Çokgeni içeri kaydırır (delikte dışarı)."""
    edge = unit(np.roll(loop, -1, 0) - loop)
    side = np.stack([-edge[:, 1], edge[:, 0]], 1)
    before = np.roll(side, 1, 0)
    return loop + (side + before) / np.maximum(1 + (side * before).sum(1, keepdims=True), 0.35) * by


def area(loop):
    x, y = loop.T
    return (x @ np.roll(y, -1) - y @ np.roll(x, -1)) / 2


def plate(outline, half, bevel, holes=(), steps=2):
    """Yandan çizilen parça: iki yana half kadar kalın, kenarı bevel kadar yuvarlak. Çizim milimetre (ileri, yukarı)."""
    loops = [outline if area(outline) > 0 else outline[::-1]] + [h if area(h) < 0 else h[::-1] for h in holes]
    rings, tris = [], []
    for loop in loops:
        ring = []
        for k in range(steps + 1):
            a = np.pi / 2 * k / steps
            flat = inset(loop, bevel * (1 - np.cos(a)))
            ring.append(np.c_[np.full(len(flat), half - bevel * (1 - np.sin(a))), flat[:, 1], -flat[:, 0]])
        rings.append(ring)
        full = [r * [-1, 1, 1] for r in ring[::-1]] + ring
        for lower, upper in zip(full[:-1], full[1:]):
            n = len(lower)
            for i in range(n):
                j = (i + 1) % n
                tris += [(lower[i], lower[j], upper[j]), (lower[i], upper[j], upper[i])]
    # Kapaklar: delikler dış çizgiye en kısa köprüyle bağlanır.
    cap = np.c_[-rings[0][-1][:, 2], rings[0][-1][:, 1]]
    for ring in rings[1:]:
        hole = np.c_[-ring[-1][:, 2], ring[-1][:, 1]]
        far = np.linalg.norm(cap[:, None] - hole[None], axis=-1)
        i, j = np.unravel_index(far.argmin(), far.shape)
        cap = np.concatenate([cap[:i + 1], hole[j:], hole[:j + 1], cap[i:]])
    for a, b, c in ears(cap):
        right = [np.array([half, cap[k][1], -cap[k][0]]) for k in (a, b, c)]
        tris += [tuple(right), tuple(p * [-1, 1, 1] for p in right[::-1])]
    return outward(np.array(tris) / 1000)


def loft(rings, closed=True):
    """Ardışık kesitleri birbirine bağlar, uçları kapatır. rings: (kesit, nokta, 3) milimetre."""
    rings, tris = np.array(rings, float), []
    n = rings.shape[1]
    for lower, upper in zip(rings[:-1], rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            tris += [(lower[i], lower[j], upper[j]), (lower[i], upper[j], upper[i])]
    if closed:
        for ring, order in ((rings[0], -1), (rings[-1], 1)):
            middle = ring.mean(0)
            tris += [(middle, ring[i], ring[(i + 1) % n])[::order] for i in range(n)]
    tris = np.array(tris) / 1000
    size = np.linalg.norm(np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0]), axis=1)
    return outward(tris[size > 1e-12])


def outward(tris):
    """Üçgenlerin yüzü dışarı baksın."""
    return tris if np.einsum("ni,ni->", tris[:, 0], np.cross(tris[:, 1], tris[:, 2])) > 0 else tris[:, ::-1]


def rod(start, end, radius, sides=14):
    """Uçları start ve end olan silindir (milimetre)."""
    start, end = np.array(start, float), np.array(end, float)
    way = unit(end - start)
    a = unit(np.cross(way, [0, 1, 0] if abs(way[1]) < 0.9 else [1, 0, 0]))
    b, t = np.cross(way, a), np.linspace(0, 2 * np.pi, sides, endpoint=False)[:, None]
    return loft([p + (a * np.cos(t) + b * np.sin(t)) * r for p, r in ((start, radius - 0.4), (start + way * 0.4, radius), (end - way * 0.4, radius), (end, radius - 0.4))])


def shaded(tris, crease=38):
    """Köşe normalleri: aralarındaki açı crease'ten küçük olan komşu yüzler yumuşak birleşir."""
    flat = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0])
    facing = unit(flat + 1e-15)
    _, at = np.unique(tris.reshape(-1, 3).round(6), axis=0, return_inverse=True)
    at = at.reshape(-1)
    order = np.argsort(at, kind="stable")
    groups, normals = np.split(order, np.nonzero(np.diff(at[order]))[0] + 1), np.empty((len(at), 3))
    for g in groups:
        f = facing[g // 3]
        near = f @ f.T > np.cos(np.radians(crease))
        normals[g] = unit(near.astype(float) @ flat[g // 3] + f * 1e-12)
    return normals.reshape(-1, 3, 3)


# ------------------------------------------------------------------ Doku: her yüzey kendi dikdörtgenine çizilir

class Atlas:
    """Yüzeylerin dokudaki yerleri. Bir bölge milimetre ölçüsünde bir dikdörtgendir ve bir boyama işlevi vardır."""

    def __init__(self, size):
        self.size, self.areas, self.soup = size, {}, {}

    def area(self, name, low, high, paint):
        """low, high: bölgenin milimetre sınırları (yatay, dikey)."""
        self.areas[name] = [np.array(low, float) - 1, np.array(high, float) + 1, paint, None]

    def pack(self):
        width, height = self.size
        spans = {n: a[1] - a[0] for n, a in self.areas.items()}
        for scale in np.arange(14, 1, -0.05):
            x = y = shelf = 0
            for name in sorted(spans, key=lambda n: -spans[n][1]):
                w, h = np.ceil(spans[name] * scale).astype(int) + 6
                if x + w > width:
                    x, y, shelf = 0, y + shelf, 0
                self.areas[name][3] = (x + 3, y + 3)
                x, shelf = x + w, max(shelf, h)
                if w > width or y + shelf > height:
                    break
            else:
                self.scale = scale
                return

    def add(self, part, tris, side, top=None, front=None):
        """Parçaya üçgen ekler. side, top, front: yüzü yana, yukarı ve öne bakan üçgenlerin bölgeleri; side (sağ, sol) çifti olabilir."""
        self.soup.setdefault(part, []).append((tris, shaded(tris), side if isinstance(side, tuple) else (side, side), top, front))

    def meshes(self, material):
        """Her parçanın ağı; dokudaki yerleriyle."""
        out = {}
        for part, pieces in self.soup.items():
            points, normals, places = [], [], []
            for tris, soft, side, top, front in pieces:
                facing = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0])
                way = np.abs(unit(facing + 1e-15)) * [1.25, 1 if top else 0, 1 if front else 0]
                kind = way.argmax(1)
                names = np.where(kind == 0, np.where(facing[:, 0] > 0, side[0], side[1]), np.where(kind == 1, top or "", front or ""))
                mm = tris * 1000
                flat = np.where((kind == 0)[:, None, None], np.stack([-mm[..., 2], mm[..., 1]], -1),
                                np.where((kind == 1)[:, None, None], np.stack([-mm[..., 2], mm[..., 0]], -1), np.stack([mm[..., 0], mm[..., 1]], -1)))
                uv = np.empty_like(flat)
                for name in np.unique(names):
                    low, high, _, corner = self.areas[name]
                    p = np.clip(flat[names == name], low, high)
                    uv[names == name] = (np.array(corner) + (p - low) * self.scale) / self.size
                points.append(tris.reshape(-1, 3)), normals.append(soft.reshape(-1, 3)), places.append(uv.reshape(-1, 2))
            points, normals, places = map(np.concatenate, (points, normals, places))
            _, first, index = np.unique(np.c_[points.round(6), normals.round(2), places.round(5)], axis=0, return_index=True, return_inverse=True)
            mesh = Mesh(points[first], normals[first], places[first], index.reshape(-1, 3))
            out[part] = [(material, mesh)]
        return out

    def paint(self):
        """Renk, veri (AO, pürüz, metal) ve normal dokuları; cv2 sırasıyla (BGR)."""
        width, height = self.size
        color, data, lift = np.full((height, width, 3), 40.0), np.tile([255.0, 150, 0], (height, width, 1)), np.zeros((height, width))
        for low, high, painter, (x, y) in self.areas.values():
            w, h = np.ceil((high - low) * self.scale).astype(int)
            a, b = np.meshgrid(low[0] + (np.arange(-3, w + 3) + 0.5) / self.scale, low[1] + (np.arange(-3, h + 3) + 0.5) / self.scale)
            c, rough, metal, shade, bump = painter(a, b)
            area_ = np.s_[y - 3:y + h + 3, x - 3:x + w + 3]
            fits = color[area_].shape[:2]
            cut = np.s_[:fits[0], :fits[1]]
            color[area_] = c[cut]
            data[area_] = np.stack(np.broadcast_arrays(shade * 255, rough * 255, metal * 255), -1)[cut]
            lift[area_] = np.broadcast_to(bump, a.shape)[cut]
        # Yükseklik milimetredir; dokuda aşağı, çizimde yukarı yöndür.
        dx, dy = (cv2.Sobel(lift, cv2.CV_64F, *way, ksize=3) / 8 * self.scale for way in ((1, 0), (0, 1)))
        normal = unit(np.stack([-dx, -dy * -1, np.ones_like(dx)], -1)) * 127.5 + 127.5
        return [image.clip(0, 255).astype(np.uint8) for image in (color[..., ::-1], data[..., ::-1], normal[..., ::-1])]


DICE = np.random.default_rng(11)


def noise(a, size, seed=0):
    """Yumuşak gürültü (0..1); size: lekenin milimetre boyu."""
    h, w = a.shape
    step = abs(a[0, 1] - a[0, 0])
    small = np.random.default_rng(seed + 5).random((int(h * step / size) + 3, int(w * step / size) + 3)).astype(np.float32)
    return cv2.resize(small, (w, h), interpolation=cv2.INTER_CUBIC).clip(0, 1)


def grain(a, seed=0):
    return np.random.default_rng(seed).random(a.shape)


def near(loop, a, b):
    """Noktanın çizgiye uzaklığı (milimetre); içeride artı."""
    scale = 8.0
    low = loop.min(0) - 4
    size = np.ceil((loop.max(0) + 4 - low) * scale).astype(int)
    mask = np.zeros((size[1], size[0]), np.uint8)
    cv2.fillPoly(mask, [np.round((loop - low) * scale).astype(np.int32)], 255)
    inside, outside = (cv2.distanceTransform(m, cv2.DIST_L2, 5) for m in (mask, 255 - mask))
    x, y = ((v - o) * scale for v, o in ((a, low[0]), (b, low[1])))
    return cv2.remap((inside - outside) / scale, x.astype(np.float32), y.astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=-9)


def mix(under, over, share):
    return under + (np.asarray(over, float) - under) * np.asarray(share)[..., None]


def line(a, b, start, end, wide):
    """Çizgi parçasının üstünde 1, dışında 0."""
    start, way = np.array(start, float), np.array(end, float) - start
    t = (((a - start[0]) * way[0] + (b - start[1]) * way[1]) / (way @ way)).clip(0, 1)
    return (wide / 2 + 0.12 - np.hypot(a - start[0] - way[0] * t, b - start[1] - way[1] * t)).clip(0, 0.24) / 0.24


def steel(a, b, tone, edge=None, seed=1):
    """Koyu kaplamalı çelik: ince taşlama izi, solgun lekeler, kenarlarda aşınma."""
    brushed = cv2.GaussianBlur(grain(a, seed), (0, 0), sigmaX=5, sigmaY=0.6)
    brushed = (brushed - brushed.mean()) / (brushed.std() + 1e-6)
    spots = noise(a, 9, seed)
    color = np.array(tone, float) * (0.92 + 0.14 * spots + 0.025 * brushed)[..., None]
    rough = 0.40 + 0.10 * spots + 0.02 * brushed
    if edge is not None:
        worn = np.exp(-np.maximum(edge, 0) / 0.45) * (noise(a, 5, seed + 3) * 1.3 - 0.15).clip(0, 1) * (0.6 + 0.4 * noise(a, 1.2, seed + 4))
        color, rough = mix(color, (150, 150, 148), worn * 0.75), rough - 0.12 * worn
    return color, rough, np.full(a.shape, 0.9), np.ones(a.shape), brushed * 0.002


def polymer(a, b, tone, seed=2):
    """Mat, ince pütürlü gövde."""
    grains = cv2.GaussianBlur(grain(a, seed), (0, 0), 1.1)
    grains = (grains - grains.mean()) / (grains.std() + 1e-6)
    return (np.array(tone, float) * (0.94 + 0.12 * noise(a, 14, seed) + 0.03 * grains)[..., None], 0.62 + 0.05 * noise(a, 7, seed + 1) + 0.02 * grains,
            np.zeros(a.shape), np.ones(a.shape), grains * 0.012)


# ------------------------------------------------------------------ Tabanca (ATMACA)

TOP = 27.0  # Sürgünün üstü
SLIDE = rounded([(-76, -3), (106, -3), (112, 4), (112, 15), (104, TOP), (-70, TOP), (-76, 19)], [1, 2, 3, 4, 3, 5, 3])
FRAME = rounded([(-84, -12), (-70, -3.4), (102, -3.4), (102, -13), (96, -17), (60, -17), (56, -30), (50, -48), (14, -48), (3, -44), (-4, -40), (-50, -36), (-60, -24)],
                [2, 4, 1, 3, 4, 5, 10, 7, 7, 4, 3, 8, 8])
GUARD = rounded([(11, -20), (47, -20), (47, -30), (43, -44), (17, -44), (8, -38), (7, -27)], [4, 3, 6, 6, 6, 4, 4])[::-1]


def chevrons(a, b, pitch=4.2):
    """Kabzadaki tırnaklar: aşağı bakan sık çavuş dizisi."""
    wave = np.abs(((a + 100) / 7.5) % 2 - 1) * 3.2
    return (np.sin((b + wave) / pitch * 2 * np.pi) * 1.6).clip(-1, 1)


def pistol():
    """Tabancanın ağları ve dokuları; parçalar: gövde, sürgü, tetik, şarjör."""
    atlas = Atlas((2048, 1024))
    dark, black, base = (74, 77, 82), (30, 31, 33), (56, 56, 51)

    def slide(sign):
        def paint(a, b):
            edge = near(SLIDE, a, b)
            color, rough, metal, shade, bump = steel(a, b, dark, edge, 3 if sign > 0 else 4)
            # Arkada geriye yatık yedi, önde üç oluk
            for x in [*np.linspace(-68, -44, 7), 80, 85, 90]:
                groove = line(a, b, (x, 0), (x + 5, 19), 1.7)
                color, shade, bump = mix(color, (22, 22, 24), groove * 0.7), shade - 0.5 * groove, bump - 0.5 * groove
            step = line(a, b, (-36, 21.6), (74, 21.6), 0.5)  # Üst omuz boyunca ince çizgi
            color, bump = mix(color, (30, 30, 32), step * 0.6), bump - 0.18 * step
            if sign > 0:  # Kovanın çıktığı pencere: içinde parlak namlu
                port = near(rounded([(8, 11), (40, 11), (40, 30), (8, 30)], 2), a, b)
                inside, hood = (port / 0.25).clip(0, 1), near(rounded([(10, 13), (37, 13), (37, 30), (10, 30)], 1.5), a, b) > 0
                color, shade = mix(color, np.where(hood[..., None], (128, 128, 126), (14, 14, 15)), inside), np.where((port > 0) & ~hood, 0.3, shade)
                rough, bump = np.where(hood, 0.28, rough), bump - 0.7 * inside
            else:  # Doğan ailesinin damgası: üst üste üç kanat
                for k in range(3):
                    for way in (-1, 1):
                        wing = line(a, b, (24, 6 + k * 3.6), (24 + way * (7 - k * 1.6), 9.4 + k * 3.6), 0.8)
                        color, bump = mix(color, (150, 148, 140), wing * 0.7), bump - 0.12 * wing
            return color, rough, metal, shade, bump
        return paint

    def frame(a, b):
        color, rough, metal, shade, bump = polymer(a, b, base)
        for y in (-7.5, -10.5, -13.5):  # Öndeki tutma çizgileri
            groove = line(a, b, (66, y), (94, y), 1.0)
            shade, bump = shade - 0.35 * groove, bump - 0.35 * groove
        for x, y, r in ((-30, -13, 2.0), (4, -15, 2.0), (52, -9, 1.7)):  # Pimler
            far = np.hypot(a - x, b - y)
            pin = ((r - far) / 0.2).clip(0, 1)
            color, metal, rough, bump = mix(color, (92, 92, 92), pin), metal + pin * 0.9, rough - 0.2 * pin, bump - 0.3 * np.exp(-((far - r) / 0.25) ** 2)
        shade = shade * (0.55 + 0.45 * ((-3.4 - b) / 1.5).clip(0, 1))  # Sürgünün altındaki gölge
        return color, rough, metal, shade, bump

    def grip(a, b):
        color, rough, metal, shade, bump = polymer(a, b, base, 6)
        axis = -31 + (b + 40) * 0.13
        panel = np.minimum(21 - np.abs(a - axis), np.minimum(-46 - b, b + 104))
        share, teeth = (panel / 0.8).clip(0, 1), chevrons(a, b)
        return color * (1 - 0.10 * share * (teeth < -0.3))[..., None], rough + 0.08 * share, metal, shade - 0.35 * share * (0.5 - 0.5 * teeth), bump + share * teeth * 0.35 - 0.3 * np.exp(-(panel / 0.5) ** 2)

    plain = lambda tone, seed: lambda a, b: steel(a, b, tone, None, seed)
    atlas.area("sag", SLIDE.min(0), SLIDE.max(0), slide(1))
    atlas.area("sol", SLIDE.min(0), SLIDE.max(0), slide(-1))
    atlas.area("sirt", (-78, -13), (114, 13), plain(dark, 8))
    atlas.area("on", (-14, -4), (14, 34), plain(dark, 9))
    atlas.area("govde", FRAME.min(0), FRAME.max(0), frame)
    atlas.area("alt", (-88, -13), (104, 13), lambda a, b: polymer(a, b, base, 4))
    atlas.area("kabza", (-66, -118), (4, -30), grip)
    atlas.area("sarjor", (-64, -142), (4, -20), plain((66, 67, 70), 12))
    atlas.area("taban", (-66, -146), (6, -108), lambda a, b: polymer(a, b, (40, 40, 40), 14))
    atlas.area("namlu", (-12, -4), (12, 30), lambda a, b: (np.where((np.hypot(a, b - 11) < 4.6)[..., None], (6.0, 6, 6), (118, 118, 116)), np.where(np.hypot(a, b - 11) < 4.6, 1, 0.3), np.where(np.hypot(a, b - 11) < 4.6, 0, 1.0), np.where(np.hypot(a, b - 11) < 4.6, 0.1, 1), np.zeros(a.shape)))
    atlas.area("benek", (0, 0), (3, 3), lambda a, b: (np.tile([176.0, 226, 150], a.shape + (1,)), np.full(a.shape, 0.6), np.zeros(a.shape), np.ones(a.shape), np.zeros(a.shape)))
    atlas.area("pirinc", (0, 0), (6, 6), plain((190, 146, 74), 15))
    atlas.pack()

    atlas.add("surgu", plate(SLIDE, 12.6, 2.2, steps=3), ("sag", "sol"), "sirt", "on")
    atlas.add("govde", rod((0, 11, -104), (0, 11, -115.5), 6.6, 18), "on", "sirt", "namlu")
    atlas.add("govde", plate(FRAME, 11.6, 2.0, [GUARD]), "govde", "alt", "on")
    # Kabza: aşağı doğru hafif geriye yatan, ortası dolgun yuvarlak kesitler
    rings, t = [], np.linspace(0, 2 * np.pi, 28, endpoint=False)
    for y, back, front, wide in ((-30, -56, -1, 11.4), (-36, -54.5, -2, 13), (-46, -54, -4.5, 14), (-62, -56, -5, 14.6), (-80, -59, -7, 14.8), (-98, -61, -9.5, 14.6), (-110, -62.5, -10.5, 14.4), (-113, -61.5, -11.5, 13.4)):
        c, s = np.cos(t), np.sin(t)
        power = lambda v: np.sign(v) * np.abs(v) ** (2 / 3.0)
        rings.append(np.stack([wide * power(s), np.full(len(t), float(y)), -((back + front) / 2 + (front - back) / 2 * power(c))], 1))
    atlas.add("govde", loft(rings), "kabza", "alt", "on")
    for z in (rounded([(-24, -8), (-2, -8), (2, -5.5), (-2, -4), (-24, -4)], 1),):  # Sol yandaki sürgü mandalı
        atlas.add("govde", plate(z, 1.0, 0.4, steps=1) + [-0.0122, 0, 0], "sirt", "sirt", "on")
    atlas.add("tetik", plate(rounded([(20, -19), (27, -19), (27, -27), (31, -37), (28, -38.5), (22, -31)], [1, 1, 5, 1, 1, 6]), 3.4, 1.2), "sirt", "sirt", "on")
    # Nişangâh: arkada iki, önde bir benek
    post = lambda low, high, x, half: plate(rounded([(low, TOP - 1), (high, TOP - 1), (high - 1.5, TOP + 6), (low, TOP + 6)], 0.6, 2), half, 0.4, steps=1) + [x / 1000, 0, 0]
    for low, x, half, dots in ((-70, 5.4, 2.6, True), (-70, -5.4, 2.6, True), (94, 0, 1.6, True)):
        atlas.add("surgu", post(low, low + 7, x, half), "sirt", "sirt", "on")
        s, y = np.linspace(0, 2 * np.pi, 11), TOP + 3.3
        disc = np.array([[(x, y, -low + 0.06), (x + 1.05 * np.cos(p), y + 1.05 * np.sin(p), -low + 0.06), (x + 1.05 * np.cos(q), y + 1.05 * np.sin(q), -low + 0.06)] for p, q in zip(s[:-1], s[1:])]) / 1000
        atlas.add("surgu", disc, "benek", "benek", "benek")
    lean = lambda y: -31.0 + (y + 40) * 0.115
    body = [(lean(-24) + 15, -24), (lean(-24) - 17, -21), (lean(-116) - 17, -116), (lean(-116) + 15, -116)]
    atlas.add("sarjor", plate(rounded(body, 2), 9.6, 1.6), "sarjor", "sarjor", "on")
    atlas.add("sarjor", plate(rounded([(lean(-114) + 20, -114), (lean(-114) - 25, -114), (lean(-128) - 25, -127), (lean(-128) + 21, -130)], [1, 1, 4, 5]), 12.6, 2.4), "taban", "taban", "taban")
    for k in range(2):  # Üstte görünen iki mermi
        atlas.add("sarjor", rod((2.0 - 4 * k, -20 - 5 * k, -(lean(-24) - 15)), (2.0 - 4 * k, -20 - 5 * k, -(lean(-24) + 12)), 4.6, 10), "pirinc", "pirinc", "pirinc")
    return atlas.meshes("tabanca"), atlas.paint()


# ------------------------------------------------------------------ Bıçak (BİÇEK)

TILT = 26  # Eldeki bıçağın dikten öne yatışı (derece): kabza avuçta çaprazdır.
HEART = np.array([0.0, -72.0, 28.0])  # Kabzanın avuçtaki ortası (milimetre)


def knife():
    """Bıçağın ağı ve dokuları. Çizimde ileri uç, yukarı sırttır; ağız aşağıdadır. En sonda eldeki duruşuna çevrilir."""
    atlas = Atlas((2048, 1024))
    guard, tip = 58.0, 236.0
    s = np.r_[np.linspace(0, 0.72, 16), np.linspace(0.76, 0.995, 16)]
    x = guard + (tip - guard) * s
    # Sırt uca doğru hafifçe kalkar, ağız yay çizip ona kavuşur.
    spine = 13.5 + 7.5 * s ** 2.2
    edge = -13.5 - 2.6 * np.sin(np.pi * (s / 0.8).clip(0, 1)) + (spine[-1] + 13.2) * ((s - 0.56) / 0.44).clip(0, 1) ** 2.3
    edge = np.minimum(edge, spine - 0.25)
    thick = 2.5 * (1 - 0.72 * s ** 3)
    side = np.concatenate([np.c_[x, edge], np.c_[x, spine][::-1]])

    def blade(a, b):
        high, low = np.interp(a, x, spine), np.interp(a, x, edge)
        rise = ((b - low) / np.maximum(high - low, 0.5)).clip(0, 1)
        color, rough, metal, shade, bump = steel(a, b, (138, 140, 143), None, 21)
        rough = rough - 0.06
        ground = 1 / (1 + np.exp((rise - 0.42) * 60))  # Ağıza inen taşlanmış yüz daha açıktır.
        streak = cv2.GaussianBlur(grain(a, 23), (0, 0), sigmaX=0.6, sigmaY=6)
        color = mix(color, (176, 178, 180), ground * 0.7) * (1 + ground * (streak - 0.5) * 0.5)[..., None]
        sharp = np.exp(-((b - low) / 0.9).clip(0, 9) ** 2)
        color, rough = mix(color, (224, 226, 228), sharp * 0.85), rough - 0.12 * sharp
        # Sırt boyunca oluk ve dibinde üç kanatlı damga
        channel = near(rounded([(guard + 12, 3.2), (guard + 112, 5.0), (guard + 112, 9.4), (guard + 12, 8.2)], 2.1, 6), a, b)
        inside = (channel / 0.5).clip(0, 1)
        color, shade, bump = mix(color, (88, 90, 94), inside * 0.65), shade - 0.35 * inside, bump - 0.55 * inside
        return color, rough, metal * 1.05, shade, bump

    def wrap(a, b):
        """Kösele sargı: çapraz sarılmış şeritler."""
        turnings = ((a + b * 0.45) / 8.0) % 1
        seam = np.exp(-(np.minimum(turnings, 1 - turnings) / 0.07) ** 2)
        pores = cv2.GaussianBlur(grain(a, 31), (0, 0), 1.4)
        pores = (pores - pores.mean()) / pores.std()
        color = np.array((86.0, 55, 36)) * (0.82 + 0.34 * noise(a, 8, 32) + 0.04 * pores)[..., None]
        return color * (1 - 0.6 * seam)[..., None], 0.66 - 0.10 * noise(a, 6, 33), np.zeros(a.shape), 1 - 0.55 * seam, -0.55 * seam + 0.35 * np.sin(np.pi * turnings) + 0.02 * pores

    def brass(a, b):
        color, rough, metal, shade, bump = steel(a, b, (168, 130, 70), None, 41)
        dull = noise(a, 6, 42)
        return mix(color, (92, 72, 44), dull * 0.45), rough + 0.08 * dull, metal, shade, bump

    atlas.area("namlu", side.min(0), side.max(0), blade)
    atlas.area("sirt", (guard - 2, -4), (tip + 2, 4), lambda a, b: steel(a, b, (120, 122, 125), None, 22))
    atlas.area("sargi", (-58, -18), (56, 18), wrap)
    atlas.area("sargi_ust", (-58, -16), (56, 16), wrap)
    atlas.area("pirinc", (-72, -26), (62, 26), brass)
    atlas.area("pirinc_on", (-16, -26), (16, 26), brass)
    atlas.pack()

    # Namlu kesiti: sırt, oluklu yanak, taşlama çizgisi, ağız
    rings = []
    for at, high, low, half in zip(x, spine, edge, thick):
        y = lambda rise: low + (high - low) * rise
        right = [(half * 0.55, y(1.0)), (half, y(0.95)), (half, y(0.66)), (half, y(0.42)), (half * 0.52, y(0.2)), (0.06, y(0.0))]
        rings.append([(w, v, -at) for w, v in right] + [(-w, v, -at) for w, v in right[::-1]])
    atlas.add("govde", loft(rings), "namlu", "sirt", "sirt")
    # Kabza: yumurta kesitli, ortası dolgun
    t, rings = np.linspace(0, 2 * np.pi, 22, endpoint=False), []
    for at, tall, wide in ((-54, 12.4, 9.2), (-46, 13.4, 10.2), (-28, 14.6, 11.4), (-6, 15.4, 12.0), (16, 14.6, 11.4), (36, 13.4, 10.4), (52, 13.4, 10.0)):
        rings.append(np.stack([wide * np.sin(t), tall * np.cos(t), np.full(len(t), -float(at))], 1))
    atlas.add("govde", loft(rings), "sargi", "sargi_ust", "pirinc_on")
    # Tepelik ve öne kıvrılan kısa balçak
    rings = [np.stack([w * np.sin(t), h * np.cos(t), np.full(len(t), -float(at))], 1) for at, h, w in ((-69, 5, 4), (-67.5, 10, 7.5), (-63, 14, 11), (-57, 14.6, 11.2), (-53, 13, 9.8))]
    atlas.add("govde", loft(rings), "pirinc", "pirinc", "pirinc_on")
    cross = rounded([(50.5, -15), (55, -25), (60, -27), (61.5, -23), (58.5, -14), (58.5, 15), (61, 21), (59, 24), (54.5, 22), (50.5, 15)], [4, 3, 2, 2, 5, 5, 2, 2, 3, 4])
    atlas.add("govde", plate(cross, 8.2, 2.4), "pirinc", "pirinc", "pirinc_on")
    meshes = atlas.meshes("bicak")
    # Çizimin ilerisi (-Z) elde yukarı ve öne bakar; ağız öne, parmak köklerinin yönüne döner.
    hold = pose(turn(np.array([1.0, 0, 0]), np.array(np.radians(90 - TILT))), HEART / 1000)
    return {part: [(m, mesh.moved(hold)) for m, mesh in list_] for part, list_ in meshes.items()}, atlas.paint(), hold


# ------------------------------------------------------------------ Eller ve hareketler

def ease(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def between(a, b, share):
    """İki yer (ya da yer dizisi) arasında yumuşak geçiş; share: 0..1 (zaman)."""
    share, count = np.atleast_1d(share), len(np.atleast_1d(share))
    a, b = np.broadcast_to(a, (count, 4, 4)), np.broadcast_to(b, (count, 4, 4))
    out = np.empty((count, 4, 4))
    for i in range(count):
        q = quaternion(np.stack([a[i, :3, :3], b[i, :3, :3]]))
        if q[0] @ q[1] < 0:
            q[1] = -q[1]
        out[i] = pose(rotation(q[0] * (1 - share[i]) + q[1] * share[i]), a[i, :3, 3] * (1 - share[i]) + b[i, :3, 3] * share[i])
    return out


def path(keys, count):
    """keys: (saniye, yer) dizisi; araları yumuşar."""
    times, out = np.arange(count) / FPS, np.empty((count, 4, 4))
    for (start, a), (end, b) in zip(keys[:-1], keys[1:]):
        now = (times >= start - 1e-6) & (times <= end + 1e-6)
        if now.any():
            out[now] = between(a, b, ease((times[now] - start) / (end - start)))
    out[times > keys[-1][0]] = keys[-1][1]
    return out


def fingers(bones, side):
    return [b for b in bones if b.endswith("." + side) and not any(k in b for k in ("forearm", "upper_arm"))]


def carry(rest, step, side, count):
    """Eli bütün parmaklarıyla step kadar taşır; kol omuzdan ona uzanır, bileğin burulması ön kola yayılır."""
    bones = {b: np.repeat(m[:1], count, 0) for b, m in rest.items() if b.endswith(side) or f".{side}." in b}
    for b in fingers(rest, side):
        bones[b] = step @ rest[b][:1]
    return arm(bones, rest, step[:, :3, :3], side)


def arm(bones, rest, turned, side):
    reach(bones, rest, side)
    lower, hand = f"DEF-forearm.{side}", bones[f"DEF-hand.{side}"][:, :3, 3]
    axis = unit(hand - bones[lower][:, :3, 3])
    before = unit(rest[f"DEF-hand.{side}"][0, :3, 3] - rest[lower][0, :3, 3])
    # Elin dönüşünden ön kolun dönüşü çıkınca kalan, eksen çevresindeki burulmadır.
    left = np.swapaxes(swing(np.repeat(before[None], len(axis), 0), axis), -1, -2) @ turned
    q = quaternion(left)
    angle = 2 * np.arctan2(q[:, :3] @ before, q[:, 3])
    angle = np.unwrap((angle + np.pi) % (2 * np.pi) - np.pi)
    for name, share in ((lower + ".001", 0.7), (lower, 0.25)):
        m = bones[name]
        bones[name] = pose(turn(axis, angle * share) @ m[:, :3, :3], m[:, :3, 3])
    return bones


def glove(arms, bones, side):
    """O elin eldiveni, kemiklerin verilen duruşunda (parmakların yaslanacağı yüzey)."""
    mesh = next(m for material, m in arms.surfaces if material == "kol_eldiven")
    move = np.stack([bones[b][0] @ np.linalg.inv(arms.bind[b]) for b in arms.bones])
    move = np.einsum("nk,nkij->nij", mesh.weights, move[mesh.joints])
    posed = Mesh(np.einsum("nij,nj->ni", move[:, :3, :3], mesh.points) + move[:, :3, 3], np.einsum("nij,nj->ni", move[:, :3, :3], mesh.normals), mesh.uv, mesh.faces, mesh.joints, mesh.weights)
    own = np.array([b.endswith("." + side) for b in arms.bones])
    return posed.part(own[mesh.joints[mesh.faces, mesh.weights[mesh.faces].argmax(-1)]].all(1))


class Hands:
    """Makineliden ödünç alınanlar: gövdenin göz uzayındaki yolu ve ona göre ellerin yeri."""

    def __init__(self, source):
        gun = GUNS["makineli"]
        model = Model(source + gun.path, gun.eye, gun.bent)
        self.arms = Arms(model)
        self.body, self.hands, self.magazine = {}, {}, None
        for clip in ("Idle", "Walk", "Run", "Fire", "Reload"):
            times = np.arange(round(model.length(clip) * FPS) + 1) / FPS
            body = rigid(model.world(gun.body, clip, times)) @ FLIP @ np.linalg.inv(SHIFT)
            self.body[clip] = body
            self.hands[clip] = {b: np.linalg.inv(body) @ m for b, m in self.arms.follow(model, clip, times).items()}
            if clip == "Reload":
                magazine = np.linalg.inv(body) @ rigid(model.world("UZI Mag", clip, times))
                self.magazine = magazine @ np.linalg.inv(magazine[:1])

    def borrow(self, clip, home, sway=1.0, lift=(0, 0, 0)):
        """Makinelinin yolunu bu silahın duruşuna taşır."""
        still, own = self.body["Idle"][0], self.body[clip]
        return pose(own[:, :3, :3] @ still[:3, :3].T @ home[:3, :3], home[:3, 3] + (own[:, :3, 3] - still[:3, 3]) * sway + np.array(lift))


def write(meshes, arms, clips, name):
    """clips: {hareket: (gövdenin yolu, {parça: gövdeye göre yolu}, {kemik: göz uzayındaki yolu})}."""
    out = Writer()
    nodes = {"govde": out.node("govde", 0, mesh=out.mesh("govde", join(meshes["govde"])))}
    for part, list_ in meshes.items():
        if part != "govde":
            nodes[part] = out.node(part, nodes["govde"], mesh=out.mesh(part, join(list_)))
    joints = arms.write(out, nodes["govde"], 1.0)
    for clip, (body, parts, bones) in clips.items():
        place = np.linalg.inv(body)
        still = np.repeat(np.eye(4)[None], len(body), 0)
        out.clip(clip, {nodes["govde"]: body} | {nodes[p]: parts.get(p, still) for p in nodes if p != "govde"} | {joints[b]: place @ m for b, m in bones.items()})
    print(name, {p: sum(len(m.faces) for _, m in l) for p, l in meshes.items()}, {c: round(len(b[0]) / FPS, 2) for c, b in clips.items()})
    return out


def held(rest, body, home):
    """Eller silaha yapışık kalır; omuzlar yerinde durur."""
    step, bones = body @ np.linalg.inv(home), {}
    for side in "LR":
        bones |= carry(rest, step, side, len(body))
    return bones


def support(rest, wrist, ahead, up):
    """Sol elin yeni yeri: bilek wrist'te, parmaklar ahead yönünde, işaret parmağı up yanında."""
    at = {k: rest[f"DEF-{b}.L"][0, :3, 3] for k, b in (("hand", "hand"), ("index", "f_index.01"), ("middle", "f_middle.01"), ("pinky", "f_pinky.01"))}
    old = hand_frame(at["hand"], at["index"], at["middle"], at["pinky"])
    y = unit(np.array(ahead, float))
    x = unit(np.array(up, float) - y * (np.array(up, float) @ y))
    new = np.stack([x, y, np.cross(x, y)], -1)
    turned = new @ old.T
    return pose(turned, np.array(wrist, float) - turned @ at["hand"])[None]


def curl(bones, side, angle, names=("f_index", "f_middle", "f_ring", "f_pinky")):
    """Parmakları boğum boğum kapatır (derece)."""
    bones = dict(bones)
    for finger in names:
        chain = [f"DEF-{finger}.0{k}.{side}" for k in (1, 2, 3)]
        old = [bones[b][0] for b in chain]
        hinge = old[1][:3, 0] * np.sign(np.cross(old[0][:3, 1], old[1][:3, 1]) @ old[1][:3, 0])
        total, root = 0.0, old[0][:3, 3]
        for k, b in enumerate(chain):
            total += np.radians(angle) * (0.6, 1.0, 0.8)[k]
            r = turn(hinge, np.array(total)) @ old[k][:3, :3]
            bones[b] = pose(r, root)[None]
            if k < 2:
                root = root + r @ old[k][:3, :3].T @ (old[k + 1][:3, 3] - old[k][:3, 3])
    return bones


def fist(bones):
    """Sağ işaret parmağı tetikten inip orta parmak gibi kapanır."""
    bones = dict(bones)
    root = bones["DEF-f_index.01.R"][0, :3, 3]
    for k in (1, 2, 3):
        name, like = f"DEF-f_index.0{k}.R", bones[f"DEF-f_middle.0{k}.R"][0]
        length = np.linalg.norm(bones[f"DEF-f_index.0{min(k, 2) + 1}.R"][0, :3, 3] - bones[f"DEF-f_index.0{min(k, 2)}.R"][0, :3, 3]) if k < 3 else 0
        bones[name] = pose(like[:3, :3], root)[None]
        root = root + like[:3, 1] * length
    return bones


def grasp(arms, bones, surfaces, side):
    """Bir elin parmaklarını yüzeylere oturtur."""
    settled = dict(bones)
    settle(arms, {"": Surface(surfaces)}, {"": np.eye(4)[None]}, settled, 1.0)
    return {b: settled[b] if b in fingers(bones, side) else m for b, m in bones.items()}


def build_pistol(hands):
    meshes, textures = pistol()
    arms, solid = hands.arms, [m for list_ in meshes.values() for _, m in list_]
    rest = {b: m[:1] for b, m in hands.hands["Idle"].items()}  # Gövdenin uzayında
    rest = grasp(arms, rest, solid, "R")
    step = support(rest, (-0.046, -0.072, 0.082), (0.10, -0.12, -0.99), (0.10, 0.99, -0.10))
    rest = curl(rest | carry(rest, step, "L", 1), "L", 22)
    rest = grasp(arms, rest, solid + [glove(arms, rest, "R")], "L")

    home = pose(turn(np.array([0, 1.0, 0]), np.array(np.radians(3.0))) @ turn(np.array([0, 0, 1.0]), np.array(np.radians(2.0))), np.array([0.054, -0.090, -0.385]))
    eyes = {b: home @ m for b, m in rest.items()}
    clips = {}

    def add(name, body, **parts):
        clips[name] = (body, parts, held(eyes, body, home))

    for clip in ("Idle", "Walk"):
        add(clip, hands.borrow(clip, home))
    add("Run", hands.borrow("Run", home, 0.7, (0, 0.01, 0)))
    aim = type("", (), {"sight": ((0, 0.0302, 0.42), (0, 0.0302, -1))})
    add("Aim", level(aim, np.repeat(home[None], 25, 0)))

    back = lambda shares: np.stack([pose(np.eye(3), np.array([0, 0, 0.027 * k])) for k in shares])
    fire = hands.borrow("Fire", home, 0.5)
    count = len(fire)
    kick = np.array([0, 0.55, 1.0, 0.9, 0.7, 0.5, 0.35, 0.22, 0.12, 0.05])
    kick = np.pad(kick, (0, count - len(kick)))
    wrist = np.array([0, -0.05, 0.10])
    lift = turn(np.array([[1.0, 0, 0]]), np.radians(4.5) * kick)
    fire = fire @ pose(lift, wrist - lift @ wrist)
    slide = np.pad(np.array([0, 0.8, 1.0, 0.55, 0.15]), (0, count - 5))
    pull = turn(np.array([[1.0, 0, 0]]), -np.radians(9) * np.pad(np.array([1, 1, 0.8, 0.4]), (0, count - 4)))
    pin = np.array([0, -0.019, -0.024])
    add("Fire", fire, surgu=back(slide), tetik=pose(pull, pin - pull @ pin))

    # Şarjör: sol el makinelininkini yapar; başta ve sonda kabzadaki yerinden ayrılıp oraya döner.
    body = hands.borrow("Reload", home, 0.8)
    count = len(body)
    t = np.arange(count) / FPS
    away = ease(np.minimum(t / 0.22, (t[-1] - t) / 0.32))
    shift = pose(np.eye(3), np.array([0, 0.030, 0]))
    borrowed = {b: shift @ m for b, m in hands.hands["Reload"].items()}
    bones = held(eyes, body, home)
    for b in fingers(rest, "L"):
        bones[b] = body @ between(rest[b][0], borrowed[b], away)
    turned = bones["DEF-hand.L"][:, :3, :3] @ eyes["DEF-hand.L"][0, :3, :3].T
    lower = {b: bones[b] for b in bones if ".L" in b} | {b: np.repeat(eyes[b][:1], count, 0) for b in eyes if ".L" in b and ("forearm" in b or "upper_arm" in b)}
    bones |= arm(lower, eyes, turned, "L")
    clips["Reload"] = (body, {"sarjor": hands.magazine}, bones)
    clips["ReloadEmpty"] = (body, {"sarjor": hands.magazine, "surgu": back(np.interp(t, [0, 1.52, 1.57], [1, 1, 0]))}, bones)

    low = home.copy()
    low[:3, 3] += (0.03, -0.20, 0.06)
    low[:3, :3] = turn(np.array([1.0, 0, 0]), np.array(np.radians(-48))) @ home[:3, :3]
    add("Draw", path([(0, low), (0.30, home), (0.45, home)], 28))
    return write(meshes, arms, clips, "tabanca"), textures


def build_knife(hands):
    meshes, textures, hold = knife()
    arms, solid = hands.arms, [m for _, m in meshes["govde"]]
    rest = grasp(arms, fist({b: m[:1] for b, m in hands.hands["Idle"].items()}), solid, "R")
    heart, tip = hold[:3, 3], hold[:3, :3] @ np.array([0, 0, -1.0])
    edge = hold[:3, :3] @ np.array([0, -1.0, 0])

    def stand(at, blade, cut):
        """Kabzanın ortası göz uzayında at'te; namlu blade, ağız cut yönünde."""
        blade = unit(np.array(blade, float))
        cut = unit(np.array(cut, float) - blade * (np.array(cut, float) @ blade))
        turned = np.stack([blade, cut, np.cross(blade, cut)], -1) @ np.stack([tip, edge, np.cross(tip, edge)], -1).T
        return pose(turned, np.array(at, float) - turned @ heart)

    home = stand((0.125, -0.135, -0.40), (-0.34, 0.86, -0.38), (-0.25, -0.35, -0.9))
    eyes = {b: hands.body["Idle"][0] @ m for b, m in rest.items()}  # Omuzlar makinelideki yerinde
    grip = home @ np.linalg.inv(hands.body["Idle"][0])
    eyes |= carry(eyes, grip[None], "R", 1)
    # Sol el solda, gövdeyi korur biçimde yarı kapalı bekler.
    guard = support(eyes, (-0.185, -0.215, -0.235), (0.30, 0.42, -0.86), (0.55, 0.80, 0.10))
    eyes |= carry(eyes, guard, "L", 1)
    clips = {}

    def add(name, body, left=None):
        count = len(body)
        other = np.repeat(np.eye(4)[None], count, 0)
        if left is not None:
            other[:, :3, 3] = left
        clips[name] = (body, {}, carry(eyes, body @ np.linalg.inv(home), "R", count) | carry(eyes, other, "L", count))

    for clip in ("Idle", "Walk"):
        body = hands.borrow(clip, home)
        add(clip, body, (body[:, :3, 3] - home[:3, 3]) * [1, -0.7, 0.7])
    run = hands.borrow("Run", home, 0.8, (0, 0.01, 0.03))
    away = run[:, :3, 3] - run[:, :3, 3].mean(0)
    add("Run", run, away * [1, -1, -1] + [0, -0.03, 0.04])
    add("Aim", np.repeat(home[None], 2, 0))

    # Sağ yukarıdan sola, sonra soldan sağa savuruş: bıçak ortadan geçerken uç ileridedir.
    count = 28
    right, middle, left = (stand((0.20, -0.055, -0.37), (0.55, 0.62, -0.55), (-0.75, -0.3, -0.6)), stand((0.055, -0.095, -0.50), (-0.18, 0.22, -0.96), (-0.95, -0.3, -0.1)),
                           stand((-0.10, -0.165, -0.42), (-0.86, -0.02, -0.52), (-0.5, -0.5, 0.7)))
    fast = lambda keys: path(keys, count)
    add("Fire", fast([(0, home), (0.07, right), (0.13, middle), (0.19, left), (0.25, left), (0.45, home)]), np.outer(np.sin(np.linspace(0, np.pi, count)), (-0.02, -0.03, 0.05)))
    ready, across, out = (stand((-0.02, -0.125, -0.40), (-0.80, 0.42, -0.42), (0.35, -0.5, -0.8)), stand((0.09, -0.110, -0.47), (-0.42, 0.42, -0.80), (0.90, -0.2, -0.3)),
                          stand((0.22, -0.100, -0.42), (0.66, 0.25, -0.70), (0.7, -0.6, 0.4)))
    add("FireBack", fast([(0, home), (0.07, ready), (0.13, across), (0.19, out), (0.25, out), (0.45, home)]), np.outer(np.sin(np.linspace(0, np.pi, count)), (-0.02, -0.03, 0.05)))
    low = stand((0.17, -0.34, -0.30), (0.1, 0.2, -0.97), (-0.1, -0.95, -0.2))
    add("Draw", path([(0, low), (0.22, home), (0.30, home)], 19), np.outer(1 - ease(np.linspace(0, 1.3, 19)), (0, -0.12, 0.05)))
    return write(meshes, arms, clips, "bicak"), textures


def save(folder, name, model, textures):
    from hazirla import SCENE, TEXTURE  # Aynı içe aktarma ayarları
    os.makedirs(folder, exist_ok=True)
    model.save(f"{folder}/{name}.glb")
    with open(f"{folder}/{name}.glb.import", "w", encoding="utf-8", newline="\n") as f:
        f.write(SCENE.format(path=f"Varliklar/silah/{name}.glb"))
    for image, end, normal, fine in zip(textures, ("renk", "arm", "normal"), (2, 2, 1), ("true", "false", "false")):
        cv2.imencode(".jpg", image, [cv2.IMWRITE_JPEG_QUALITY, 92])[1].tofile(f"{folder}/{name}_{end}.jpg")
        with open(f"{folder}/{name}_{end}.jpg.import", "w", encoding="utf-8", newline="\n") as f:
            f.write(TEXTURE.format(path=f"Varliklar/silah/{name}_{end}.jpg", mode=2, normal=normal, fine=fine, mips="true"))


if __name__ == "__main__":
    source, folder = (sys.argv[1:] + ["Kaynak/indirilen/", "Varliklar/silah"][len(sys.argv) - 1:])[:2]
    both = Hands(source)
    save(folder, "tabanca", *build_pistol(both))
    save(folder, "bicak", *build_knife(both))
