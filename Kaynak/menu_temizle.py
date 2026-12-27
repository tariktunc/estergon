"""Ana menü resmindeki (Varliklar/ekran/menu.webp) eski menü izlerini siler: üstteki turuncu çizgi, silik sekme adları ve
şerit kenarı ile sağ alttaki silik ad. Kadraj ve askerler değişmez. Bir kez çalıştırılır; girdi hazirla.py'nin çıktısıdır.

    python Kaynak/menu_temizle.py girdi.webp cikti.webp
"""
import sys
import cv2, numpy as np

STRIP, CLEAN = 106, 58  # Üst şeridin boyu ve yazısız bölümü (piksel, 1080 satırda)
GLOW = (60, 330)        # Turuncu çizginin parıltısı (sütunlar)
NAMES = ((976, 1027, 1546, 1560), (1000, 1026, 1560, 1698), (1002, 1024, 1776, 1822))  # Sağ alt: çizgi, ad, iki simge

picture = cv2.imdecode(np.fromfile(sys.argv[1], np.uint8), 1).astype(np.float32)
wide, rng = picture.shape[1], np.random.default_rng(3)
soft = lambda image, size: cv2.GaussianBlur(image, (0, 0), size, borderType=cv2.BORDER_REPLICATE)

top = soft(picture[:CLEAN], 12)
left, right = GLOW
for y in range(CLEAN):
    t = np.linspace(0, 1, right - left)[:, None]
    top[y, left:right] = top[y, left - 8:left].mean(0) * (1 - t) + top[y, right:right + 8].mean(0) * t
top = soft(top, 8)
below = soft(np.median(picture[STRIP:STRIP + 8], axis=0)[None], 25)[0]  # Şeridin altındaki gök
grain = cv2.GaussianBlur(rng.normal(0, 1, (STRIP, wide)).astype(np.float32), (0, 0), 0.8)
for y in range(STRIP):
    t = y / STRIP
    t = t * t * (3 - 2 * t)
    picture[y] = top[min(y, CLEAN - 1)] * (1 - t) + below * t + grain[y, :, None] * 3 * y / STRIP

for y0, y1, x0, x1 in NAMES:
    above, under = (soft(part.mean(0)[None], 3)[0, x0:x1] for part in (picture[y0 - 4:y0], picture[y1:y1 + 3]))
    t = np.linspace(0, 1, y1 - y0)[:, None, None]
    new = above[None] * (1 - t) + under[None] * t + rng.normal(0, 0.7, (y1 - y0, x1 - x0, 1))
    side = np.arange(x1 - x0)
    edge = np.clip(np.minimum(side + 1, side[::-1] + 1) / 3, 0, 1)[None, :, None]
    picture[y0:y1, x0:x1] = picture[y0:y1, x0:x1] * (1 - edge) + new * edge

ok, data = cv2.imencode(".webp", np.clip(picture + 0.5, 0, 255).astype(np.uint8), [cv2.IMWRITE_WEBP_QUALITY, 92])
data.tofile(sys.argv[2])
