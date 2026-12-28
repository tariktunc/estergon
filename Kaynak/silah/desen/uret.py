"""Silah desenlerini çizer; hepsi bu betiğin kendi çizimidir, dışarıdan resim kullanılmaz.

    python -X utf8 Kaynak/silah/desen/uret.py [önizleme klasörü]

Çıktı: Varliklar/silah/desen_<ad>.webp (renk; saydamlık kanalı parlaklık payıdır: 0 mat, 1 parlak ya da ışıklı) ve desen_isaret.webp (ay yıldız);
seçme ekranındaki küçük örnekler Varliklar/ekran/desen_<ad>.webp.
Desenin bir karesi silahta TILE metredir (Kod/GunSkins.cs ile aynı olmalı): yatayı namlu boyunca ileri, dikeyi yukarıdır. Kenarları birbirini
tamamlar, silah boyunca yinelenir. Silahın yüzeyine nasıl oturduğu GunSkins.cs'teki gölgelendiricidedir; silah başına çizim yoktur.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Varliklar"
SAMPLE = (264, 72)  # Seçme ekranındaki örneğin boyu
FINE = 4  # Her nokta bu kadar katı çizilip küçültülür: kenarlar yumuşak çıkar.


def color(code):
    return np.array([int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)


class Sheet:
    """Boş bir kare: u namlu boyunca ileri, v yukarı (metre). Şekiller sırayla üst üste boyanır."""

    def __init__(self, wide, tall, dots, base, shine=0.0):
        """dots: karenin yatay nokta sayısı."""
        self.wide, self.tall = wide, tall
        self.size = (dots, round(dots * tall / wide))
        x = (np.arange(self.size[0] * FINE, dtype=np.float32) + 0.5) / FINE * wide / dots
        y = tall - (np.arange(self.size[1] * FINE, dtype=np.float32) + 0.5) / FINE * wide / dots
        self.u, self.v = np.meshgrid(x, y)
        self.rgb = np.empty(self.u.shape + (3,), np.float32)
        self.rgb[:] = color(base) if isinstance(base, str) else base
        self.shine = np.full(self.u.shape, shine, np.float32)

    def paint(self, where, code, shine=None):
        self.rgb[where] = color(code)
        if shine is not None:
            self.shine[where] = shine

    def picture(self):
        rgba = np.dstack([self.rgb, self.shine])
        h, w = self.size[1], self.size[0]
        rgba = rgba.reshape(h, FINE, w, FINE, 4).mean((1, 3))
        return Image.fromarray((np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


def near(x, middle, period):
    """x'in, period ile yinelenen middle'a uzaklığı (işaretli)."""
    return (x - middle + period / 2) % period - period / 2


def turkuaz():
    """Beyaz gövde üstünde öne yatık geniş turkuaz kuşaklar, koyu ince çizgiler."""
    s = Sheet(0.48, 0.24, 2048, "eef1f1")
    a = s.u - 0.5 * s.v  # Yatık eksen: tam iki kare yükseklikte bir kare genişlik kayar, kenarlar tutar.
    p = 0.24
    s.paint(np.abs(near(a, 0.060, p)) < 0.043, "0fb3b0", 0.25)
    s.paint(np.abs(near(a, 0.085, p)) < 0.018, "0a8f93", 0.25)
    s.paint(np.abs(near(a, 0.1105, p)) < 0.0024, "0b3c44")
    s.paint(np.abs(near(a, 0.1230, p)) < 0.0055, "7fdcd6", 0.25)
    s.paint(np.abs(near(a, 0.0105, p)) < 0.0016, "0b3c44")
    # Beyaz bölümde kısa, yatık çentikler
    tick = (np.abs(near(a, 0.178, p)) < 0.0105) & (np.abs(near(a, 0.0, 0.0060)) < 0.0013) & (np.abs(near(s.v, 0.02, 0.06)) < 0.0065)
    s.paint(tick, "0fb3b0", 0.25)
    return s


def ayyildiz():
    """Mat siyah; kendi renginde büyük köşeli çizgiler ve seyrek kırmızı çizgi. Ay yıldızı gölgelendirici ayrıca basar."""
    s = Sheet(0.48, 0.24, 2048, "131518")
    fold = np.abs(near(s.v, 0.06, 0.12))  # Öne bakan köşeli çizgiler
    a = s.u + fold
    p = 0.12
    s.paint(np.abs(near(a, 0.030, p)) < 0.020, "1d2024", 0.1)
    s.paint(np.abs(near(a, 0.062, p)) < 0.0035, "2a2e34", 0.2)
    s.paint(np.abs(near(a, 0.100, 0.48)) < 0.0032, "b30613", 0.35)
    s.paint(np.abs(near(a, 0.1095, 0.48)) < 0.0011, "b30613", 0.35)
    return s


def kilim():
    """Yan yana basamaklı baklavalar, sıralar arasında üçgenli kuşak; beş düz renk, temiz kenar. Baklavaların ortası karenin ortasındadır."""
    ink, cream, red, teal, amber = "17233b", "f4ecdf", "bf2a24", "16a39c", "f3a63b"
    cell, across, down = 0.004, 48, 24  # Basamağın boyu; karedeki basamak sayıları
    s = Sheet(cell * across, cell * down, 1536, ink)
    x, y = np.floor(s.u / cell), np.floor(s.v / cell)
    ring = np.abs(x % 16 - 7.5) + np.abs(y - 11.5)  # Baklavanın ortasına basamak uzaklığı
    for limit, code in ((9, cream), (8, red), (6, cream), (5, teal), (3, ink), (1, amber)):
        s.paint(ring <= limit, code, 0.15)
    band = np.minimum(y, down - 1 - y)  # Kuşağın ortasına uzaklık (0, 1, 2 ...)
    s.paint(band <= 2, cream, 0.15)
    s.paint((band <= 1) & (np.abs(x % 8 - 3.5) <= 2 - band + 0.5), teal, 0.15)
    return s


def neon():
    """Mordan turuncuya geçen köşeli yüzeyler, aralarında ışıklı çizgiler."""
    s = Sheet(0.48, 0.24, 2048, "1c0f3a")
    a = s.u - 0.5 * s.v
    b = s.u + s.v
    # Renk silah boyunca iki yöne de yumuşak döner: mor, pembe, turuncu
    stops = [(0.0, "3b1a86"), (0.22, "6a24c9"), (0.42, "c4257f"), (0.60, "ff6a1f"), (0.74, "ff9a3a"), (0.86, "b3238f"), (1.0, "3b1a86")]
    t = (a / 0.48) % 1.0
    for i in range(3):
        s.rgb[..., i] = np.interp(t, [k for k, _ in stops], [color(c)[i] for _, c in stops])
    # Kırık yüzeyler: aynı rengin koyusu ve açığı
    facet = (np.floor(a / 0.06) + np.floor(b / 0.08)).astype(int) % 3
    s.rgb *= np.choose(facet, [1.0, 0.62, 0.82])[..., None]
    dark = np.abs(near(a, 0.045, 0.24)) < 0.016
    s.paint(dark, "160b30")
    for middle, width, code in ((0.0265, 0.0017, "ff8a2b"), (0.0640, 0.0017, "b45cff")):
        s.paint(np.abs(near(a, middle, 0.24)) < width, code, 1.0)
    s.paint((np.abs(near(b, 0.030, 0.16)) < 0.0013) & ~dark, "ffb066", 1.0)
    return s


def karbon():
    """2x2 dimi karbon örgü: her iplik demeti ortasında açık, kenarında koyu; seyrek düz siyah kuşak."""
    tow, n = 0.0040, 32
    s = Sheet(tow * n, tow * n, 1024, "0b0c0e")
    x, y = np.floor(s.u / tow).astype(int), np.floor(s.v / tow).astype(int)
    over = (x - y) % 4 < 2  # Atkı üstte mi, çözgü mü
    fx, fy = s.u / tow - x, s.v / tow - y
    across = np.where(over, fy, fx)
    # Demetin üstte kaldığı iki göz boyunca yeri: uçlarda alta girer, kararır
    along = np.where(over, ((x - y) % 4 + fx) / 2, ((y - x - 1) % 4 + 1 - (1 - fy)) / 2 % 1.0)
    round_ = np.sin(np.pi * np.clip(across, 0, 1)) ** 0.6
    dip = np.sin(np.pi * np.clip(along, 0, 1)) ** 0.5
    fibre = 1 + 0.07 * np.sin(across * np.pi * 2 * 7)
    tone = np.where(over, 0.215, 0.105) * (0.35 + 0.65 * round_ * dip) * fibre
    s.rgb[:] = (tone[..., None] * np.array([0.97, 1.0, 1.05], np.float32)) + 0.018
    s.shine[:] = np.where(over, 0.95, 0.60) * (0.4 + 0.6 * round_ * dip)
    return s


def isaret(dots=1024):
    """Ay yıldız, bayrak ölçüleriyle (Türk Bayrağı Kanunu; G = 1): ayın dış dairesi 1/2, iç dairesi 2/5, ortaları 1/16 ayrık, yıldızın dairesi 1/4,
    iç dairenin sol kenarından yıldıza 1/3. Yıldızın bir ucu aya bakar. Karenin kenarı 0,7 G'dir, işaret tam ortasındadır."""
    side = 0.7
    outer, inner, gap, star = 0.25, 0.20, 0.0625, 0.125
    left = gap - inner  # İç dairenin sol kenarı (dış dairenin ortası başlangıç)
    heart = left + 1 / 3 + star
    right = heart + star * np.cos(np.pi / 5)
    middle = (right - outer) / 2
    n = dots * FINE
    line = (np.arange(n, dtype=np.float32) + 0.5) / n * side - side / 2
    x, y = np.meshgrid(line + middle, -line)
    moon = (np.hypot(x, y) < outer) & (np.hypot(x - gap, y) > inner)
    sx, sy = x - heart, y
    inside = np.zeros(x.shape, int)
    for k in range(5):  # Beş kenar doğrusunun en az dördünün içinde kalan yer yıldızdır.
        turn = np.pi + k * 2 * np.pi / 5
        inside += sx * np.cos(turn) + sy * np.sin(turn) < star * np.cos(2 * np.pi / 5)
    mark = moon | (inside >= 4)
    alpha = mark.reshape(dots, FINE, dots, FINE).mean((1, 3))
    image = np.dstack([np.full((dots, dots, 3), 255, np.uint8), (alpha * 255 + 0.5).astype(np.uint8)])
    return Image.fromarray(image, "RGBA")


def sample(sheet, mark, across):
    """Desenin ortasından across metre genişliğinde örnek."""
    w, h = sheet.size
    wide = w * across
    box = [(w - wide) / 2, (h - wide * SAMPLE[1] / SAMPLE[0]) / 2, (w + wide) / 2, (h + wide * SAMPLE[1] / SAMPLE[0]) / 2]
    small = sheet.convert("RGB").resize(SAMPLE, Image.LANCZOS, box=box)
    if mark is not None:
        side = round(SAMPLE[1] * 1.18)
        shape = mark.getchannel("A").resize((side, side), Image.LANCZOS)
        small.paste("#e01424", ((SAMPLE[0] - side) // 2, (SAMPLE[1] - side) // 2), shape)
    return small


def save(image, path, **options):
    """Resim ve oyunun onu nasıl içeri alacağı; ayarın kalanını oyun motoru tamamlar."""
    path = OUT / f"{path}.webp"
    image.save(path, lossless=True, exact=True)
    file = Path(f"{path}.import")
    if not file.exists():
        lines = "\n".join(f"{k.replace('__', '/')}={v}" for k, v in options.items())
        file.write_text(f'[remap]\n\nimporter="texture"\n\n[params]\n\n{lines}\ndetect_3d/compress_to=0\n', encoding="utf-8", newline="\n")
    print(f"{path.relative_to(OUT)}: {image.size[0]}x{image.size[1]}, {path.stat().st_size / 1024:.1f} KB")


if __name__ == "__main__":
    made = {f.__name__: f().picture() for f in (turkuaz, ayyildiz, kilim, neon, karbon)}
    made["isaret"] = isaret()
    for name, image in made.items():
        save(image, f"silah/desen_{name}", compress__mode=2, compress__high_quality="true", mipmaps__generate="true")
    shares = {"turkuaz": 0.62, "ayyildiz": 0.5, "kilim": 1.0, "neon": 0.7, "karbon": 0.45}
    samples = {name: sample(made[name], made["isaret"] if name == "ayyildiz" else None, share) for name, share in shares.items()}
    ramp = np.linspace(0.27, 0.17, SAMPLE[1])[:, None, None] * np.array([0.93, 1.0, 1.08])
    samples["sade"] = Image.fromarray((np.broadcast_to(ramp, (SAMPLE[1], SAMPLE[0], 3)) * 255).astype(np.uint8))
    for name, image in samples.items():
        save(image, f"ekran/desen_{name}", compress__mode=0, mipmaps__generate="true")
    if len(sys.argv) > 1:
        sheet = Image.new("RGB", (1400, 1160), "#7a828c")
        for i, (name, image) in enumerate(made.items()):
            flat = image if name == "isaret" else image.convert("RGB")
            wide = min(680, round(360 * image.size[0] / image.size[1]))
            shown = flat.resize((wide, round(wide * image.size[1] / image.size[0])), Image.LANCZOS)
            sheet.paste(shown, (10 + 700 * (i % 2), 10 + 385 * (i // 2)), shown if name == "isaret" else None)
        for i, image in enumerate(samples.values()):
            sheet.paste(image, (400 + (i % 2) * 280, 800 + 90 * (i // 2)))
        sheet.save(Path(sys.argv[1]) / "desenler.png")
