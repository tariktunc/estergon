"""Ana menünün arka planını (Varliklar/ekran/menu.webp) oyunun kendi görüntüsünden hazırlar.

    python -X utf8 Kaynak/menu.py                      docs/resim/kapak.jpg'den
    python -X utf8 Kaynak/menu.py C:/resimler/kapak.png  yeni çekilmiş görüntüden (daha iyisi budur, JPEG'den geçmez)

Görüntü, Kaynak/site/sahneler.json'daki "kapak" sahnesidir; nasıl çekildiği Kaynak/site/kur.py'nin başında yazar.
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
    source = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "docs/resim/kapak.jpg"
    picture = cv2.imdecode(np.fromfile(source, np.uint8), cv2.IMREAD_COLOR)
    assert picture is not None and picture.shape[:2] == (TALL, WIDE), f"{source}: {WIDE}x{TALL} olmalı"
    dark = shade()[..., None]
    picture = picture * (1 - dark) + SHADE * dark
    # Yumuşak geçiş basamak basamak görünmesin diye yarım tonluk kum serpilir.
    picture += np.random.default_rng(3).uniform(-0.5, 0.5, (TALL, WIDE, 1))
    ok, data = cv2.imencode(".webp", np.clip(picture + 0.5, 0, 255).astype(np.uint8), [cv2.IMWRITE_WEBP_QUALITY, 90])
    assert ok
    target = ROOT / "Varliklar/ekran/menu.webp"
    data.tofile(target)
    print(f"{target.name}: {len(data) // 1000} KB")
