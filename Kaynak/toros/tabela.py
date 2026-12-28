"""TOROS'un tabelaları: /usr/bin/python3 tabela.py HAM_KLASORU (proje kökünde). Yazı tipi oyununkidir (OFL). Satır eni Kent.csx içindeki Words ile aynı olmalı; değişirse yazdırılan sayılar oraya geçirilir."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
N = 2048; im = Image.new("RGBA", (N, N), (255, 255, 255, 0)); d = ImageDraw.Draw(im)
F = lambda n, k="Bold": ImageFont.truetype(f"Varliklar/yazi/BarlowCondensed-{k}.ttf", n)
AK, SARI, TURKUAZ = (255, 255, 255, 255), (255, 200, 70, 255), (110, 225, 225, 255)
for k, t in enumerate(["TOROS GARI", "PERON 1", "PERON 2", "BİLETLER", "ÇARŞI", "BEKLEME SALONU"]): # 128'lik satırlar
    f = F(118); d.text((N / 2, k * 128 + 66), t, AK, font=f, anchor="mm"); print(t, round((d.textlength(t, font=f) + 24) / N, 3))
# Kalkış panosu: v 0,4375 - 1
y0 = 896; f = F(150); d.text((70, y0 + 100), "KALKIŞ", SARI, font=f, anchor="lm"); d.text((N - 70, y0 + 100), "PERON", SARI, font=f, anchor="rm"); d.rectangle((60, y0 + 196, N - 60, y0 + 206), fill=TURKUAZ)
for k, (s, yer, p) in enumerate([("10.15", "ANKARA", 1), ("10.40", "ADANA", 2), ("11.05", "KONYA", 1), ("11.30", "MERSİN", 2)]):
    y = y0 + 320 + k * 225; f = F(180, "SemiBold"); d.text((70, y), s, TURKUAZ, font=f, anchor="lm"); d.text((640, y), yer, AK, font=f, anchor="lm"); d.text((N - 170, y), str(p), AK, font=f, anchor="mm")
os.makedirs("Varliklar/toros/doku", exist_ok=True); im.save("Varliklar/toros/doku/tabela_renk.png", optimize=True); np.array(im).tofile(sys.argv[1] + "/tabela_renk.raw")
