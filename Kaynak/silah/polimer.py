"""Silah kaplamalarındaki ahşabı ve haki boyayı koyu, mat polimere çevirir, metalin aşınmış boyasını yatıştırır; mermiler olduğu gibi kalır.
PARS'ın boyası bütünüyle metaldir: onda kenarlardaki dökülme, çizik ve üretici yazısı silinir, biçim ayrıntısı kalır.

Çalıştırma: python -X utf8 -I Kaynak/silah/polimer.py Kaynak/indirilen/silah_ham Varliklar/silah [ad ...]
İlk klasörde agir.py ile hazirla.py'nin yazdığı ham kaplamalar (<ad>_renk, _normal, _arm.jpg) durur ve hiç değişmez; betik hep onlardan başlar.
Silahın glb'si yalnız okunur: kaplamanın hangi parçalardan (adalardan) oluştuğu ve hangisinin mermi olduğu oradan bilinir.
"""
import os
import sys

import cv2
import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "bicak"))
from glb import Reader

GUNS = ("pompali", "tufek", "agir")
PAINTED = {"makineli": "makineli", "makineli_sarjor": "makineli"}  # Yalnız boyası yenilenen kaplama: hangi glb'de
KINDS = {"renk": 93, "normal": 93, "arm": 90}  # agir.py'deki jpg kaliteleri
WARM = 12  # Kırmızısı mavisinden ortalama bu kadar fazla olan ada ahşap ya da haki boyadır; metal ve siyah plastik nötrdür.
TONE, ROUGH = np.array([33, 28.5, 27.5]), 0.70  # Polimerin rengi (mavi, yeşil, kırmızı; sarı güneş altında kahverengi görünmesin diye soğuk) ve pürüzü
WORN, TINT = 0.3, 0.3  # Metalde adanın ortancasından açık duran aşınmanın ve kahverengi kirin bırakılan payı
CHIP, SEAM = 0.06, 0.5  # Yenilenen boyada, boyanın kendi renginden açık (dökülme) ve koyu (girinti) duran yerlerin bırakılan payı
MATTE, CLOUDY = 0.60, 0.4  # Yenilenen boyanın pürüzü; kirli sayılan adada yarı metal piksellerin en az payı
WORDS = {"makineli": ((18, 974, 90, 1086), (160, 974, 232, 1086), (232, 964, 252, 1086))}  # Kazınmış üretici yazısı: x, y, x, y
GRAIN, KEEP = 3.0, (0.07, 0.17)  # Damarı silen yumuşatma (piksel); bundan yatık girinti de silinir, bundan dik olan (yiv, pah) kalır


def rooms(path, name, size):
    """Adaların numaraları (boş yer 0) ve mermi adaları."""
    model, used, rounds = Reader(path), np.zeros((size, size), np.uint8), np.zeros((size, size), np.uint8)
    for node in model.info["nodes"]:
        if "mesh" not in node:
            continue
        for mesh in (m for surface, m in model.mesh(model.info["meshes"][node["mesh"]]["name"]) if surface == name):
            uv = mesh.uv[mesh.faces]
            for corners in ((uv - np.floor(uv.min(1, keepdims=True))) * size - 0.5).round().astype(np.int32):
                cv2.fillConvexPoly(used, corners, 1)
                if node["name"].startswith("mermiler"):
                    cv2.fillConvexPoly(rounds, corners, 1)
    room = cv2.connectedComponents(used, connectivity=4)[1]
    return room, np.unique(room[rounds > 0])


def nearest(room):
    """Her pikselin en yakınındaki ada pikselinin sırası."""
    _, near = cv2.distanceTransformWithLabels((room == 0).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    place = np.zeros(near.max() + 1, int)
    place[near[room > 0]] = np.flatnonzero(room)
    return place[near]


def cloud(random, size, blur):
    """Ortalaması 0, sapması 1 olan yumuşak leke."""
    spot = cv2.GaussianBlur(random.standard_normal((size, size)).astype(np.float32), (0, 0), blur)
    return (spot - spot.mean()) / spot.std()


def smooth(values, room, number):
    """Adanın içini, dışarıdan renk karıştırmadan yumuşatır."""
    inside = (room == number).astype(np.float32)
    x, y, w, h = cv2.boundingRect(inside.astype(np.uint8))
    box = np.s_[y:y + h, x:x + w]
    blur = lambda v: cv2.GaussianBlur(v, (0, 0), GRAIN, borderType=cv2.BORDER_CONSTANT)
    weight = blur(inside[box])
    soft = np.dstack([blur(v * inside[box]) / weight.clip(1e-3) for v in cv2.split(values[box])])
    values[box] = np.where(inside[box][..., None] > 0, soft, values[box])


def clean(color, room):
    """Metalin çizik, sürtünme ve pas izlerini yatıştırır; koyu girintilere dokunmaz."""
    color = color.astype(np.float32)
    light, order = color.max(-1), np.argsort(room, axis=None, kind="stable")
    parts = np.split(order, np.cumsum(np.bincount(room.reshape(-1)))[:-1])
    middle = np.array([np.median(light.reshape(-1)[part]) if len(part) else 0 for part in parts])[room]
    calm = np.where(light > middle, middle + (light - middle) * WORN, light)
    neutral = color.mean(-1, keepdims=True) * np.array([1.03, 1, 0.98])
    return (neutral + (color - neutral) * TINT) * (calm / light.clip(1))[..., None]


def polymer(color, normal, arm, room, ammo):
    size, near = room.shape[0], nearest(room)  # Adaların arası en yakın ada pikseliyle dolar, kenarda eski renk kalmaz.
    warmth = color[..., 2].astype(np.float32) - color[..., 0]
    warm = np.bincount(room.reshape(-1), warmth.reshape(-1)) / np.bincount(room.reshape(-1)) > WARM
    warm[0] = warm[ammo] = False
    # Metal adanın içindeki ahşap parça (dipçiğin takıldığı yuva) ada ortalamasında görünmez, tek tek aranır.
    spots = (cv2.dilate((cv2.GaussianBlur(warmth, (0, 0), 1.5) > WARM * 0.8).astype(np.uint8), np.ones((5, 5))) > 0) & (room > 0) & ~np.isin(room, ammo)
    whole = warm[room]

    random = np.random.default_rng(2045)
    wide, fine = cloud(random, size, 24), cloud(random, size, 0.8)
    slope = normal[..., :0:-1].astype(np.float32) / 127.5 - 1  # x, y
    shade = arm[..., 2:].astype(np.float32) / 255
    for number in np.flatnonzero(warm):
        smooth(slope, room, number)
        smooth(shade, room, number)
    steep = np.linalg.norm(slope, axis=-1, keepdims=True)
    slope *= ((steep - KEEP[0]) / (KEEP[1] - KEEP[0])).clip(0, 1)
    slope += 0.035 * np.dstack([np.roll(fine, 1, 1) - fine, np.roll(fine, 1, 0) - fine])  # İnce polimer dokusu
    up = np.sqrt((1 - (slope ** 2).sum(-1)).clip(0.05))

    made = {"renk": TONE * (1 + 0.035 * wide + 0.02 * fine)[..., None] * (0.7 + 0.3 * shade),
            "normal": (np.dstack([up, slope[..., 1], slope[..., 0]]) + 1) * 127.5,
            "arm": np.dstack([np.zeros_like(wide), 255 * (ROUGH + 0.02 * wide + 0.01 * fine), 255 * shade[..., 0]])}
    out, cleaned = {}, np.where(np.isin(room, ammo)[..., None], color, clean(color, room))
    for end, image in (("renk", cleaned), ("normal", normal), ("arm", arm)):
        chosen = whole if end == "normal" else whole | spots
        out[end] = np.where(chosen[..., None], made[end].round().clip(0, 255), image).astype(np.uint8).reshape(-1, 3)[near]
    return out, warm


def repaint(name, color, normal, arm, room, ammo):
    """Metalin boyasını tek tona ve tek pürüze getirir; metal olmayan koyu yerlerin yalnız kahverengi kiri gider."""
    metal, rough, light = arm[..., 0].astype(np.float32) / 255, arm[..., 1].astype(np.float32), color.max(-1).astype(np.float32)
    paint = (room > 0) & ~np.isin(room, ammo) & (metal > 0.9)
    # Yarı metal pikseli çok olan ada bulut bulut kirlidir: bütünüyle boya olur. Yuvalar gibi keskin sınırlı koyu yerler kalır.
    cloudy = np.bincount(room.reshape(-1), ((metal > 0.1) & (metal < 0.85)).reshape(-1)) / np.bincount(room.reshape(-1)) > CLOUDY
    dirty = cloudy[room.reshape(-1)[nearest(room)]]
    metal = np.where(dirty, 1, metal)
    tone = np.median(light[paint])
    calm = tone + (light - tone) * np.where((light > tone) | dirty, CHIP, 1 - (1 - SEAM) * metal)
    grey = color.mean(-1, keepdims=True) * np.array([1.03, 1, 0.98])
    fresh = (grey + (color - grey) * TINT * 0.5) * (calm / light.clip(1))[..., None]
    even = 255 * MATTE + (rough - np.median(rough[paint])) * CHIP
    out = {"renk": fresh, "normal": normal.astype(np.float32), "arm": np.dstack([255 * metal, rough + (even - rough) * metal, arm[..., 2]])}
    for x, y, right, bottom in WORDS.get(name, ()):
        for image in out.values():
            image[y:bottom, x:right] = np.median(image[y:bottom, x:right], (0, 1))
    keep = np.isin(room.reshape(-1)[nearest(room)], ammo)[..., None]
    return {end: np.where(keep, old, out[end].round().clip(0, 255)).astype(np.uint8) for end, old in (("renk", color), ("normal", normal), ("arm", arm))}


def main(raw, out, *names):
    assert not os.path.samefile(raw, out), "Ham kaplamaların üstüne yazılmaz."
    for name in names or (*GUNS, *PAINTED):
        color, normal, arm = (cv2.imdecode(np.fromfile(f"{raw}/{name}_{end}.jpg", np.uint8), cv2.IMREAD_COLOR) for end in KINDS)
        room, ammo = rooms(f"{out}/{PAINTED.get(name, name)}.glb", name, color.shape[0])
        if name in PAINTED:
            images, done = repaint(name, color, normal, arm, room, ammo), "boyası yenilendi"
        else:
            images, warm = polymer(color, normal, arm, room, ammo)
            done = f"{warm.sum()} parça polimere çevrildi, kaplamanın %{100 * warm[room].mean():.0f}'i"
        for end, quality in KINDS.items():
            cv2.imencode(".jpg", images[end], [cv2.IMWRITE_JPEG_QUALITY, quality])[1].tofile(f"{out}/{name}_{end}.jpg")
        print(f"{name}: {done}")


if __name__ == "__main__":
    main(*sys.argv[1:])
