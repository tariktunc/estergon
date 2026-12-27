"""Silah kaplamalarındaki ahşabı ve haki boyayı koyu, mat polimere çevirir, metalin aşınmış boyasını yatıştırır; mermiler olduğu gibi kalır.
PARS'ın boyası bütünüyle metaldir: onda kenarlardaki dökülme, çizik ve üretici yazısı silinir, biçim ayrıntısı kalır.
DOĞAN'ın metali ve dipçiği ayrı ayrı tek tona getirilir, dürbünündeki marka yazısı silinir.
BOZKURT bütünüyle tek renk, mat bir kaplamayla örtülür; kamuflaj gibi duran metallik lekesi de gider. Gövdesine kazınmış amblem,
ülke ve model yazıları normal haritadan, nişangâhındaki marka yazıları renk haritasından silinir; normal haritasındaki çizik, çukur ve kenar
çentikleri düzlenir.

Çalıştırma: python -X utf8 -I Kaynak/silah/polimer.py Kaynak/indirilen/silah_ham Varliklar/silah [ad ...]
İlk klasörde agir.py ile hazirla.py'nin yazdığı ham kaplamalar (<ad>_renk, _normal, _arm.jpg) durur ve hiç değişmez; betik hep onlardan başlar.
numpy ile opencv kullanıcının kendi klasörüne kuruluysa -I verilmez, yoksa bulunmazlar.
Silahın glb'si yalnız okunur: kaplamanın hangi parçalardan (adalardan) oluştuğu ve hangisinin mermi olduğu oradan bilinir.
"""
import os
import sys

import cv2
import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "bicak"))
from glb import Reader

GUNS = ("pompali", "tufek", "agir")
KINDS = {"renk": 93, "normal": 93, "arm": 90}  # agir.py'deki jpg kaliteleri
WARM = 12  # Kırmızısı mavisinden ortalama bu kadar fazla olan ada ahşap ya da haki boyadır; metal ve siyah plastik nötrdür.
TONE, ROUGH = np.array([33, 28.5, 27.5]), 0.70  # Polimerin rengi (mavi, yeşil, kırmızı; sarı güneş altında kahverengi görünmesin diye soğuk) ve pürüzü
COOL = np.array([34, 27, 21])  # BOZKURT'un kaplaması (mavi, yeşil, kırmızı); en çok görülen silah olduğu için güneşte de soğuk gri durur
WORN, TINT = 0.3, 0.3  # Metalde adanın ortancasından açık duran aşınmanın ve kahverengi kirin bırakılan payı
CHIP, SEAM = 0.06, 0.5  # Yenilenen boyada, boyanın kendi renginden açık (dökülme) ve koyu (girinti) duran yerlerin bırakılan payı
MATTE, CLOUDY = 0.60, 0.4  # Yenilenen boyanın pürüzü; kirli sayılan adada yarı metal piksellerin en az payı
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


def repaint(color, normal, arm, room, ammo):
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
    return out


def renew(color, normal, arm, room, ammo):
    """Metali ve plastiği kendi ortanca tonuna, ikisini de tek pürüze getirir; gölgede kalan koyu girintiler koyu kalır."""
    shadow, rough, metal = (arm[..., i].astype(np.float32) / 255 for i in (2, 1, 0))
    light, seen = color.max(-1), (room > 0) & ~np.isin(room, ammo) & (shadow > 0.75)
    solid, bare = ((metal - 0.2) / 0.3).clip(0, 1), ((shadow - 0.4) / 0.4).clip(0, 1)
    tone = sum(part * np.median(light[seen & (part > 0.9)]) for part in (solid, 1 - solid))
    calm = tone * (cv2.medianBlur(light, 15) / (0.6 * tone)).clip(0, 1) + (light - tone).clip(0) * CHIP
    return {"renk": calm[..., None] * np.array([1, 0.9, 0.87]), "normal": normal.astype(np.float32),
            "arm": 255 * np.dstack([solid, rough + (ROUGH - rough) * bare, shadow])}


def coat(color, normal, arm, room, ammo):
    """Bütün silahı metal olmayan, tek renk, mat bir kaplamayla örter; parçaların açıklık farkından küçük bir pay kalır."""
    light, rough = (cv2.medianBlur(image, 15).astype(np.float32) for image in (color.max(-1), arm[..., 1]))  # ince çizikler ortancada kaybolur
    middle, even = (np.median(image[room > 0]) for image in (light, rough))
    return {"renk": COOL * (1 + (light - middle) / middle * CHIP)[..., None], "normal": normal.astype(np.float32),
            "arm": np.dstack([np.zeros_like(light), 255 * ROUGH + (rough - even) * CHIP, arm[..., 2]])}


def relabel(color, normal, arm, room, ammo):
    """Dürbünün rengi ve ölçü yazıları kalır, siyahın üstündeki soluk sürtünme lekesi gider."""
    faint = (color.max(-1, keepdims=True) < 75) & (arm[..., 2:] > 190)
    return {"renk": color * np.where(faint, 0.25, 1), "normal": normal.astype(np.float32), "arm": arm.astype(np.float32)}


# Boyası yenilenen kaplamalar: hangi glb'de olduğu, nasıl yenilendiği, silinecek marka ve model yazıları (x, y, x, y) ve hangi resimlerde durduğu
PAINTED = {"makineli": ("makineli", repaint, ((18, 974, 90, 1086), (160, 974, 232, 1086), (232, 964, 252, 1086)), tuple(KINDS)),
           "makineli_sarjor": ("makineli", repaint, (), ()),
           "karabina_alt": ("karabina", coat, (), ()),
           "karabina_ust": ("karabina", coat, (), ()),
           "keskin": ("keskin", renew, (), ()),
           "keskin_durbun": ("keskin", relabel, ((121, 1798, 232, 1844),), ("renk",))}


# Yazı ve amblemlerin durduğu harita ve çevreleri (köşeler)
CARVED = {"karabina_alt": ("normal", (((395, 1005), (472, 1005), (472, 1110), (395, 1110)), ((344, 973), (374, 973), (374, 1020), (344, 1020)),
                           ((1414, 1004), (1503, 1004), (1514, 1084), (1514, 1114), (1414, 1114)), ((816, 597), (834, 597), (834, 653), (816, 653)),
                           ((614, 826), (638, 826), (638, 929), (614, 929)), ((53, 1334), (96, 1334), (96, 1391), (75, 1391)),
                           ((747, 1312), (772, 1312), (750, 1371), (731, 1371)), ((1234, 44), (1252, 44), (1252, 141), (1234, 141)),
                           ((1920, 258), (1936, 258), (1936, 327), (1920, 327)), ((1930, 960), (1953, 960), (1953, 1012), (1930, 1012)))),
          "karabina_ust": ("renk", (((168, 1267), (207, 1267), (207, 1299), (168, 1299)), ((1592, 508), (1608, 508), (1608, 559), (1592, 559)),
                                    ((856, 1480), (890, 1480), (890, 1528), (856, 1528))))}


def uncarve(picture, kind, areas):
    """Yazıyı çevresindeki yüzeyle doldurur. Normal haritada yalnız kazınmış çizgiler dolar, yüzeyin ince dokusu kalır."""
    place = np.zeros(picture.shape[:2], np.uint8)
    for area in areas:
        cv2.fillPoly(place, [np.array(area, np.int32)], 1)
    if kind == "normal":
        line = np.abs(picture.astype(np.float32) - cv2.GaussianBlur(picture.astype(np.float32), (0, 0), 3)).max(-1) > 5
        place *= cv2.dilate(line.astype(np.uint8), np.ones((3, 3)))
    return cv2.inpaint(picture, place, 4, cv2.INPAINT_NS if kind == "renk" else cv2.INPAINT_TELEA)


# Çizik sanılmaması gereken ince ayrıntılar (x, y, sağ, alt): SAFE/FIRE, şarjördeki sayılar, vidalar, pim başları, pil işareti, tırtık, kabartma ve düz oluklar
DETAILS = {"karabina_alt": ((1230, 150, 1310, 280), (930, 1330, 1055, 1390), (130, 1830, 230, 1900), (430, 1850, 480, 1900), (20, 1915, 75, 1985),
                         (180, 1915, 235, 1985), (890, 1910, 950, 1980), (1430, 1925, 1490, 1990), (900, 1160, 975, 1200), (1325, 1450, 1360, 1485),
                         (1930, 1440, 1965, 1515), (130, 1795, 180, 1815), (415, 1430, 445, 1455), (540, 1565, 575, 1595),
                         (1130, 200, 1205, 645), (620, 1580, 672, 1760), (1752, 365, 1782, 735)),
        "karabina_ust": ((785, 1500, 810, 1580), (1445, 1475, 1475, 1500), (1645, 1305, 1690, 1345), (1515, 295, 1565, 355), (1825, 540, 1865, 580),
                         (1850, 750, 1960, 780), (200, 635, 245, 740), (1500, 115, 1600, 170), (1640, 1195, 1715, 1560), (1505, 1615, 1560, 1780), (680, 1540, 722, 1600))}
# Baştan sona aşınmış yüzeyler: yapı sayılmaz, hepsi düzlenir.
SCUFFED = {"karabina_ust": ((1583, 727, 1626, 790), (1700, 1555, 1735, 1615))}
# Küçük yazı ve derin çizik öbekleri (x, y, sağ, alt, üstten örnek, alttan örnek): her sütun, üstündeki ve altındaki temiz satırlardan doldurulur.
PATCHES = {"karabina_ust": ((1748, 1526, 1762, 1552, True, False), (1584, 702, 1626, 731, False, True), (291, 1353, 340, 1386, True, True),
                         (449, 966, 488, 990, True, True))}
CUT, NEAR, WIDE = 7, 3, 15  # Bu kadar sapan piksel iz sayılır; izin çevresinden alınan pay ve ortancanın genişliği (piksel)
PLAIN = {"karabina_alt": 2.2, "karabina_ust": 5}  # Ortalama sapması bundan az olan yüzey pürüzsüz metaldir; üst kaplamada pürüzlü plastik yoktur
TEXTURE, LONG = 2.3, 13  # Plastiğin kendi ince pürüzü iz değildir: eşik, çevredeki ortalama sapmanın bu katından az olmaz ve iz en az bu kadar uzundur


def along(picture, way, wide=23):
    """Tek yönde ortanca: way 0 dikey, 1 yatay."""
    pad = [(0, 0)] * 3
    pad[way] = (wide // 2, wide // 2)
    return np.median(np.lib.stride_tricks.sliding_window_view(np.pad(picture, pad, mode="edge"), wide, axis=way), -1)


def edges(picture, room, shape, name):
    """Yatay ve dikey kenarlardaki çentikleri siler: kenar boyunca ortanca, kenarın kendi biçimini değiştirmez."""
    grey = cv2.GaussianBlur(picture.astype(np.float32), (0, 0), 1)
    power = [cv2.GaussianBlur((cv2.Sobel(grey, cv2.CV_32F, *way) ** 2).sum(-1), (0, 0), 6) for way in ((1, 0), (0, 1))]
    free = (cv2.dilate(shape, np.ones((5, 5))) > 0) & (cv2.erode((room > 0).astype(np.uint8), np.ones((3, 3))) > 0)
    for x, y, right, bottom in DETAILS.get(name, ()):
        free[y:bottom, x:right] = False
    out = picture.astype(np.float32)
    for way, (strong, weak) in enumerate((power, power[::-1])):  # dik kenarda eğim yataydır, ortanca dikey alınır
        picked = free & (strong > 4 * weak)
        out[picked] = along(picture, way)[picked]
    return out


def fill(name, picture):
    """PATCHES'teki yerleri, üstlerindeki ve altlarındaki temiz satırların ortancasıyla doldurur."""
    out = picture.astype(np.float32)
    for x, y, right, bottom, above, below in PATCHES.get(name, ()):
        top = np.median(out[y - 10:y - 1, x:right], 0) if above else None
        low = np.median(out[bottom + 1:bottom + 10, x:right], 0) if below else top
        top = low if top is None else top
        share = np.linspace(0, 1, bottom - y)[:, None, None]
        out[y:bottom, x:right] = top * (1 - share) + low * share
    return out.round().clip(0, 255).astype(np.uint8)


def calm(name, picture, room):
    """Düz yüzeylerdeki çizik ve çukurları çevresindeki eğimle doldurur; yiv, pah, vida, yazı ve düzgün oluklar kalır."""
    middle = cv2.medianBlur(picture, WIDE).astype(np.float32)
    rest = np.abs(picture.astype(np.float32) - middle)[..., 1:].max(-1)
    soft = cv2.GaussianBlur(middle, (0, 0), 1)
    steep = np.maximum(*(np.abs(cv2.Sobel(soft, cv2.CV_32F, *way, ksize=3)).max(-1) / 8 for way in ((1, 0), (0, 1))))
    shape = cv2.dilate((steep > 3).astype(np.uint8), np.ones((3, 3)))
    dense = cv2.blur((rest > 14).astype(np.float32), (25, 25)) > 0.33  # tırtık
    inside = cv2.erode((room > 0).astype(np.uint8), np.ones((3, 3)))
    flat = (inside > 0) & (shape == 0) & ~dense
    for x, y, right, bottom in DETAILS.get(name, ()):
        flat[y:bottom, x:right] = False
    for x, y, right, bottom in SCUFFED.get(name, ()):
        flat[y:bottom, x:right] = inside[y:bottom, x:right] > 0
    grain = cv2.blur(rest.clip(0, 10) * flat, (41, 41)) / cv2.blur(flat.astype(np.float32), (41, 41)).clip(0.02)
    marks = ((rest > np.maximum(CUT, TEXTURE * grain)) & flat).astype(np.uint8)
    count, label, stats, _ = cv2.connectedComponentsWithStats(cv2.morphologyEx(marks, cv2.MORPH_CLOSE, np.ones((3, 3))), connectivity=8)
    keep = np.zeros(count, bool)
    for i in range(1, count):
        x, y, w, h = stats[i, :4]
        ys, xs = np.nonzero(label[y:y + h, x:x + w] == i)
        thick, length = sorted(cv2.minAreaRect(np.stack([xs, ys], 1).astype(np.int32))[1])
        # Eksene koşut ya da boydan boya düz ve ince iz, parçanın kendi oluğudur. Pürüzlü yüzeyde kısa iz pürüzün kendisidir.
        groove = thick <= 5 and (length >= 90 or min(w, h) <= 5 and length >= 30)
        rough = grain[y:y + h, x:x + w][ys, xs].mean() > PLAIN[name]
        keep[i] = not groove and not (rough and length < LONG)
    chosen = cv2.dilate((keep[label]).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * NEAR + 1,) * 2)) * flat
    # Pürüzü olmayan metalde solgun çizikler de gider: düz yerin tamamı ortancaya iner, oluklar ve çevreleri kalır.
    grooves = cv2.dilate((marks > 0).astype(np.uint8) & ~keep[label] & (rest > 2 * CUT), np.ones((7, 7)))
    chosen = chosen | ((grain < PLAIN[name]) & flat & (grooves == 0)).astype(np.uint8)
    share = np.minimum(cv2.GaussianBlur(chosen.astype(np.float32), (0, 0), 0.8), chosen)[..., None]
    # Düzlenen yer plastikte çevresi gibi pürüzlü kalır: pürüz, aynı kaplamanın izsiz bir köşesinden alınır.
    patch = (picture.astype(np.float32) - middle)[300:400, 60:200].clip(-8, 8)
    noise = np.tile(patch, (21, 15, 1))[:picture.shape[0], :picture.shape[1]] * ((grain - 1) / 2).clip(0, 1)[..., None]
    middle = middle + (noise if name == "karabina_alt" else 0)
    picture = edges(picture, room, shape, name)
    return (picture + (middle - picture) * share).round().clip(0, 255).astype(np.uint8)


def renewed(name, room, ammo, **old):
    """Boyayı yeniler, yazıları siler, mermilerin kaplamasını geri koyar."""
    _, method, words, where = PAINTED[name]
    made = method(old["renk"], old["normal"], old["arm"], room, ammo)
    for x, y, right, bottom in words:
        for end in where:
            made[end][y:bottom, x:right] = np.median(made[end][y:bottom, x:right], (0, 1))
    keep = np.isin(room.reshape(-1)[nearest(room)], ammo)[..., None]
    return {end: np.where(keep, before, made[end].round().clip(0, 255)).astype(np.uint8) for end, before in old.items()}


def main(raw, out, *names):
    assert not os.path.samefile(raw, out), "Ham kaplamaların üstüne yazılmaz."
    for name in names or (*GUNS, *PAINTED):
        old = {end: cv2.imdecode(np.fromfile(f"{raw}/{name}_{end}.jpg", np.uint8), cv2.IMREAD_COLOR) for end in KINDS}
        if name in CARVED:
            kind, areas = CARVED[name]
            old[kind] = uncarve(old[kind], kind, areas)
        room, ammo = rooms(f"{out}/{PAINTED[name][0] if name in PAINTED else name}.glb", name, old["renk"].shape[0])
        if name in PLAIN:
            old["normal"] = calm(name, fill(name, old["normal"]), room)
        if name in PAINTED:
            images, done = renewed(name, room, ammo, **old), "boyası yenilendi"
        else:
            images, warm = polymer(*old.values(), room, ammo)
            done = f"{warm.sum()} parça polimere çevrildi, kaplamanın %{100 * warm[room].mean():.0f}'i"
        for end, quality in KINDS.items():
            cv2.imencode(".jpg", images[end], [cv2.IMWRITE_JPEG_QUALITY, quality])[1].tofile(f"{out}/{name}_{end}.jpg")
        print(f"{name}: {done}")


if __name__ == "__main__":
    main(*sys.argv[1:])
