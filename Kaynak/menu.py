"""Ana menünün arka planını (Varliklar/ekran/menu.webp) oyunun kendi görüntüsünden hazırlar.

    godot --path . --resolution 1920x1080 --audio-driver Dummy --fixed-fps 60 -- --test=tanitim --harita=0 --kalite=2 --film=menu --klasor=C:/kareler
    python -X utf8 Kaynak/menu.py C:/kareler/menu/00000.jpg

Görüntü, Kaynak/site/filmler.json'daki "menu" sahnesidir; onu ilk satır çeker (Kod/TrailerTests.cs). Sayfanın filmlerinde kullanılmaz.
Mac'te oyun hep ekranı kaplar; daha büyük ve geniş çıkan kare yanlarından kesilip küçültülür, görünen yer aynıdır.
Resme hiçbir şey çizilmez, yalnız yazıların geldiği yerler koyulaştırılır. Yerler Kod/Menu.cs, ShowMain'dedir; oradaki
ölçüler 1600x900 içindir (project.godot), bu resimde 1,2 katı eder.
Sahne değişip askerler başka yere gelirse aşağıdaki sayılara yeniden bakılır. Resmin .import dosyasına dokunulmaz.
"""
import sys
from pathlib import Path

import cv2
import numpy as np

ROOT = Path(__file__).resolve().parent.parent
WIDE, TALL = 1920, 1080
SHADE = np.array([35, 28, 21], np.float32)  # Ui.Surface (151c23), mavi-yeşil-kırmızı sırasıyla
CORNER = 0.8    # Sol altta oyunun adı, harita adı ve kartların arkası
TOP = 0.45      # Üst şeridin arkası: beyaz saçaklar silik sekme adlarını okutmuyor
ALL = 0.1       # Bütün resim: gün ışığı yazılardan öne çıkmasın


def ease(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def shade():
    """Her noktanın koyuluğu, 0-1. Köşenin koyuluğu öndeki askere (sütun 1190-1490) varmadan biter."""
    y, x = np.mgrid[0:TALL, 0:WIDE].astype(np.float32)
    corner = CORNER * ease((y - 470) / 170) * ease((1300 - x) / 1000)
    top = TOP * ease((210 - y) / 150)
    return 1 - (1 - corner) * (1 - top) * (1 - ALL)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    source = Path(sys.argv[1])
    picture = cv2.imdecode(np.fromfile(source, np.uint8), cv2.IMREAD_COLOR)
    assert picture is not None, f"{source} açılamadı"
    tall, wide = picture.shape[:2]
    side = (wide - round(tall * WIDE / TALL)) // 2
    assert tall >= TALL and side >= 0, f"{source}: en az {WIDE}x{TALL} olmalı"
    picture = cv2.resize(picture[:, side:wide - side], (WIDE, TALL), interpolation=cv2.INTER_AREA)
    dark = shade()[..., None]
    picture = picture * (1 - dark) + SHADE * dark
    # Yumuşak geçiş basamak basamak görünmesin diye yarım tonluk kum serpilir.
    picture += np.random.default_rng(3).uniform(-0.5, 0.5, (TALL, WIDE, 1))
    ok, data = cv2.imencode(".webp", np.clip(picture + 0.5, 0, 255).astype(np.uint8), [cv2.IMWRITE_WEBP_QUALITY, 90])
    assert ok
    target = ROOT / "Varliklar/ekran/menu.webp"
    data.tofile(target)
    print(f"{target.name}: {len(data) // 1000} KB")
