"""İndirilen kaynakları oyunun kullandığı küçük dosyalara çevirir.
Çalıştırma (proje klasöründe): python Kaynak/hazirla.py
Girdi: Kaynak/indirilen   Çıktı: Varliklar/
Menü resimleri oyunun kendi haritalarının görüntüsüdür, burada üretilmez; ana menününkini menu.py hazırlar.
PARS, DOĞAN ve BOZKURT'un kaplamaları (makineli*, keskin*, karabina*) buradan sonra Kaynak/indirilen/silah_ham klasörüne konur;
aşınmayı ve yazıları oradan silah/polimer.py siler.
"""
import os
import shutil

import cv2
import numpy as np

import silahlar

IN, OUT = "Kaynak/indirilen/", "Varliklar/"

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


if __name__ == "__main__":
    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(4) as pool:
        for job in [pool.submit(f) for f in (common, guns)]:
            job.result()
    print("tamam", sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(OUT) for f in fs) // 10**6, "MB")
