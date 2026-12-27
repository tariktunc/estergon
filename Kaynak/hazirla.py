"""İndirilen kaynakları oyunun kullandığı küçük dosyalara çevirir.
Çalıştırma (proje klasöründe): python Kaynak/hazirla.py
Girdi: Kaynak/indirilen, Kaynak/the-lowland-front   Çıktı: Varliklar/
"""
import os
import shutil

import cv2
import numpy as np
from PIL import Image

import silahlar

IN, SET, OUT = "Kaynak/indirilen/", "Kaynak/the-lowland-front/", "Varliklar/"

TEXTURE = """[remap]

importer="texture"
type="CompressedTexture2D"

[deps]

source_file="res://{path}"

[params]

compress/mode={mode}
compress/lossy_quality=0.88
compress/high_quality={fine}
compress/normal_map={normal}
mipmaps/generate={mips}
roughness/mode=0
detect_3d/compress_to=0
"""


def save(path, image, kind="renk", quality=90, fine=False):
    """kind: renk/normal/veri (3B yüzey) ya da ekran (arayüz). fine: ekran kartında da kayıpsıza yakın kalır (göze yakın yüzeyler)."""
    os.makedirs(os.path.dirname(OUT + path), exist_ok=True)
    ext = os.path.splitext(path)[1]
    args = [cv2.IMWRITE_JPEG_QUALITY, quality] if ext == ".jpg" else [cv2.IMWRITE_WEBP_QUALITY, quality]
    ok, data = cv2.imencode(ext, image, args)
    assert ok, path
    data.tofile(OUT + path)
    screen = kind == "ekran"
    with open(OUT + path + ".import", "w", encoding="utf-8", newline="\n") as f:
        f.write(TEXTURE.format(path=OUT + path, mode=1 if screen else 2, normal=1 if kind == "normal" else 2, fine=str(fine).lower(), mips="false" if screen else "true"))


def load(path):
    if path.endswith(".tga"):
        return cv2.cvtColor(np.asarray(Image.open(path).convert("RGB")), cv2.COLOR_RGB2BGR)
    image = cv2.imdecode(np.fromfile(path, np.uint8), cv2.IMREAD_COLOR)
    assert image is not None, path
    return image


def fit(image, size):
    h, w = image.shape[:2]
    return image if w <= size else cv2.resize(image, (size, h * size // w), interpolation=cv2.INTER_AREA)


# ------------------------------------------------------------------ Gökyüzü ve yazı tipi

def common():
    os.makedirs(OUT + "gok", exist_ok=True)
    shutil.copy(IN + "gok/gok.hdr", OUT + "gok/gok.hdr")
    shutil.copytree(IN + "yazi", OUT + "yazi", dirs_exist_ok=True)


# ------------------------------------------------------------------ Sahneler ve kol kumaşı (askerlerin kendisi Kaynak/asker/uret.py ile üretilir)

SCENE = """[remap]

importer="scene"
type="PackedScene"

[deps]

source_file="res://{path}"

[params]

meshes/ensure_tangents=true
animation/remove_immutable_tracks=false
gltf/embedded_image_handling=0
"""

# Kol kumaşı takımın üniforma renklerinde: koyu leke, zemin, açık zemin, açık leke.
SLEEVES = {
    "mavi": [(0x18, 0x20, 0x2C), (0x2B, 0x36, 0x47), (0x3E, 0x4C, 0x61), (0x56, 0x66, 0x7B)],
    "kirmizi": [(0x17, 0x19, 0x1C), (0x29, 0x2C, 0x31), (0x3C, 0x40, 0x46), (0x53, 0x57, 0x5D)],
}
GLOVES = {"mavi": (0x27, 0x2A, 0x31), "kirmizi": (0x27, 0x28, 0x2C)}


def camouflage(cloth, stops):
    """Kumaşa askerlerin üniformasındaki gibi lekeler basar; dokuma ve dikişler üstte kalır."""
    height, width = cloth.shape[:2]
    dice = np.random.default_rng(7)

    def blot(size, share):
        field = sum(cv2.resize(dice.random((height // k + 2, width // k + 2)).astype(np.float32), (width, height), interpolation=cv2.INTER_CUBIC) * k for k in (size, size // 3))
        return field > np.quantile(field[::8, ::8], 1 - share)

    spots = np.ones((height, width), int)
    for stop, size, share in ((2, 190, 0.35), (3, 130, 0.17), (0, 110, 0.14)):
        spots[blot(size, share)] = stop
    tint = cv2.GaussianBlur(np.array(stops, np.float32)[spots][..., ::-1], (0, 0), 1.5)
    luma = cloth.astype(np.float32) @ np.array([0.114, 0.587, 0.299], np.float32)
    weave = (luma / cv2.GaussianBlur(luma, (0, 0), 60)).clip(0.55, 1.25)
    return (tint * weave[..., None]).clip(0, 255).astype(np.uint8)


def dyed(leather, tint):
    """Eldiveni takımın rengine boyar; dikiş ve kırışıklıklar kalır."""
    luma = leather.astype(np.float32) @ np.array([0.114, 0.587, 0.299], np.float32)
    return ((luma / np.median(luma)).clip(0.3, 3.2)[..., None] * np.array(tint[::-1], np.float32)).clip(0, 255).astype(np.uint8)


def matte(color, orm, black):
    """Silahı mat fosfat kaplamaya yaklaştırır: parlama yayılır. black: çıplak metal koyulaşır, renkli plastik siyaha döner."""
    orm = orm.copy()
    orm[..., 1] = 64 + orm[..., 1] * 0.75
    if black:
        color = color.astype(np.float32)
        light, dark = color.max(-1, keepdims=True), color.min(-1, keepdims=True)
        tan = ((light - dark) / np.maximum(light, 1) - 0.15).clip(0, 0.1) * 10 * (color[..., 2:] > color[..., :1])
        color *= np.where(light > 70, (70 + (light - 70) * 0.4) / np.maximum(light, 1), 1)
        color = (color * (1 - tan) + color.mean(-1, keepdims=True) * np.array([0.47, 0.46, 0.45], np.float32) * tan).astype(np.uint8)
    return color, orm


def guns():
    """Silahlar, ortak eldivenli kollar ve hareketleri (ayrıntısı silahlar.py'de)."""
    os.makedirs(OUT + "silah", exist_ok=True)
    for name, model, textures in silahlar.build(IN):
        path = f"{OUT}silah/{name}.glb"
        model.save(path)
        with open(path + ".import", "w", encoding="utf-8", newline="\n") as f:
            f.write(SCENE.format(path=path))
        for texture, (color, orm, normal) in textures.items():
            if not texture.startswith("kol_"):
                color, orm = matte(color, orm, texture.startswith("karabina"))
            looks = {"": color}
            if texture == "kol_kumas":
                looks = {f"_{team}": camouflage(color, stops) for team, stops in SLEEVES.items()}
            elif texture == "kol_eldiven":
                looks = {f"_{team}": dyed(color, tint) for team, tint in GLOVES.items()}
            for look, image in looks.items():
                save(f"silah/{texture}{look}_renk.jpg", fit(image, 2048), quality=93, fine=True)
            save(f"silah/{texture}_arm.jpg", fit(orm, 2048), "veri", 90)
            save(f"silah/{texture}_normal.jpg", fit(normal, 2048), "normal", 93)


# ------------------------------------------------------------------ Ekran görselleri

def erase(image, boxes, blur=(), bright=()):
    """Görsele gömülü yazıları siler. Kutular 1200x675 ölçeğindedir."""
    k = image.shape[1] / 1200
    small = cv2.resize(image, (1200, 675), interpolation=cv2.INTER_AREA)
    mask = np.zeros(small.shape[:2], np.uint8)
    for x0, y0, x1, y1 in boxes:
        part = small[y0:y1, x0:x1].astype(np.int32)
        around = cv2.medianBlur(small[y0:y1, x0:x1], 61 if min(x1 - x0, y1 - y0) > 61 else 21).astype(np.int32)
        mask[y0:y1, x0:x1] |= ((np.abs(part - around).max(-1) > 34) * 255).astype(np.uint8)
    for x0, y0, x1, y1 in bright:  # İri harfler: çevresi koyu olduğu için parlaklıkla ayrılır.
        part = small[y0:y1, x0:x1].astype(np.int32)
        mask[y0:y1, x0:x1] |= ((part.max(-1) > 105) * 255).astype(np.uint8)
    mask = cv2.dilate(mask, np.ones((7, 7), np.uint8))
    clean = cv2.resize(cv2.inpaint(small, mask, 5, cv2.INPAINT_TELEA), image.shape[1::-1], interpolation=cv2.INTER_CUBIC)
    soft = cv2.GaussianBlur(cv2.resize(mask, image.shape[1::-1]).astype(np.float32) / 255, (0, 0), 3)[..., None]
    out = image * (1 - soft) + clean * soft
    for x0, y0, x1, y1 in blur:
        zone = np.zeros(image.shape[:2], np.float32)
        zone[max(0, int(y0 * k)):int(y1 * k), max(0, int(x0 * k)):int(x1 * k)] = 1
        zone = cv2.GaussianBlur(zone, (0, 0), 14)[..., None]
        out = out * (1 - zone) + cv2.GaussianBlur(out, (0, 0), 38) * zone
    return np.clip(out, 0, 255).astype(np.uint8)


def screens():
    """Ana menünün arka planı. Öteki menü resimleri oyunun kendi haritalarının görüntüsüdür, burada üretilmez. Kalan izleri menu_temizle.py siler."""
    menu = erase(load(SET + "main-menu.webp"), [(50, 328, 480, 408), (50, 618, 335, 648), (50, 64, 145, 84)], [(-20, -20, 1220, 60), (40, 412, 1160, 620), (955, 540, 1160, 650)])
    save("ekran/menu.webp", menu, "ekran")


if __name__ == "__main__":
    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(4) as pool:
        for job in [pool.submit(f) for f in (common, guns, screens)]:
            job.result()
    print("tamam", sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(OUT) for f in fs) // 10**6, "MB")
