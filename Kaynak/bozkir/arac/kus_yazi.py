# Kuş bakışı resme yazı: kus_yazi.py HAM CIKTI_TEMIZ CIKTI_YAZILI PLAN
import sys, cv2, numpy as np
from PIL import Image, ImageDraw, ImageFont
ham, temiz, yazili, plan = sys.argv[1:5]
g = cv2.cvtColor(np.array(Image.open(ham).convert("RGB")), cv2.COLOR_RGB2BGR)
g = cv2.fastNlMeansDenoisingColored(g, None, 3, 3, 5, 15); Image.fromarray(cv2.cvtColor(g, cv2.COLOR_BGR2RGB)).save(temiz, quality=93)
im = Image.open(temiz).convert("RGB"); W, H = im.size; k = W / 72
P = lambda x, z: (W / 2 + x * k, H / 2 + z * k)
D = ImageDraw.Draw(im); F = lambda n, b=True: ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if b else "segoeui.ttf"), int(n * k / 36.1))
KOYU, TUR = (34, 42, 52), (238, 122, 32)
for l in open(plan, encoding="utf8"):
    q = l.strip().split(";")
    if q[0] == "kapi": x0, z0, x1, z1 = map(float, q[1:5]); D.line([P(x0, z0), P(x1, z1)], fill=TUR, width=int(.34 * k))
D.line([P(-15.6, -8.6), P(-15.6, -6.4)], fill=(30, 140, 190), width=int(.34 * k))
def yaz(x, z, ad, alt, ucu, b=40, zemin=KOYU):
    f, e = F(b), F(max(26, b * .66), False); w = max(D.textlength(ad, f), D.textlength(alt, e)); h = b * 1.22 + max(26, b * .66) * 1.35; h *= k / 36.1; px, pz = P(x, z); ux, uz = P(*ucu); pad = 16
    dx, dz = ux - px, uz - pz; hw, hh = w / 2 + pad, h / 2 + 10; t = min(hw / abs(dx) if dx else 9, hh / abs(dz) if dz else 9)
    D.line([(px + dx * min(t, 1), pz + dz * min(t, 1)), (ux, uz)], fill=zemin, width=5); D.ellipse([ux - 9, uz - 9, ux + 9, uz + 9], fill=zemin, outline="white", width=3)
    D.rounded_rectangle([px - hw, pz - hh, px + hw, pz + hh], 14, fill=zemin); D.text((px, pz - hh + 6), ad, font=f, fill="white", anchor="ma"); D.text((px, pz + hh - 10), alt, font=e, fill=(205, 214, 224), anchor="md")
MA, KI, AB, BB = (36, 78, 158), (176, 42, 48), (32, 112, 178), (206, 96, 24)
yaz(4.5, -23.6, "MAVİ ÜS", "CT Spawn", (4.5, -27.2), 52, MA); yaz(20.5, 34.2, "KIRMIZI ÜS", "T Spawn", (11.2, 32.6), 52, KI)
yaz(22.3, 8.7, "A", "A Site", (22.3, 4.4), 62, AB); yaz(-26.5, -15.2, "B", "B Site", (-26.5, -10.9), 62, BB)
yaz(-14.6, -22.5, "ARKA B", "CT Mid", (-9.0, -22.5), 46); yaz(11.6, -19.5, "ARKA A", "CT Ramp", (17.9, -19.5), 46); yaz(5.4, -14.4, "ARKA GEÇİT", "CT → A", (9.6, -10.6), 42)
yaz(-7.4, 8.4, "ORTA", "Mid", (.6, 6.6), 50); yaz(15.8, 10.4, "KISA", "Short / Catwalk", (11.0, 10.4), 46); yaz(21.4, 14.6, "UZUN", "Long", (27.0, 14.6), 50)
yaz(-29.6, 22.5, "DAR SOKAK", "Tunnels", (-23.2, 22.5), 46); yaz(-14.6, 11.2, "DAR SOKAK KOLU", "Lower Tunnels", (-9.6, 14.6), 36)
yaz(-18.6, 7.4, "B KAPISI", "B Doors", (-15.6, 1.2), 34); yaz(-15.6, -15.6, "B PENCERESİ", "Window", (-15.6, -9.4), 34); yaz(10.9, -.5, "ORTA KAPISI", "Mid Doors", (6.4, -2.4), 32)
yaz(17.0, 19.4, "UZUN KAPISI", "Long Doors", (16.6, 23.0), 34); yaz(31.4, 33.4, "ÇUKUR", "Pit", (31.9, 24.9), 36)
f = F(30, False); x, y = P(-34.2, -35.2); D.line([(x, y + 14), (x + 60, y + 14)], fill=TUR, width=12); D.text((x + 76, y + 14), "kapı çerçevesi", font=f, fill=KOYU, anchor="lm"); D.line([(x, y + 58), (x + 60, y + 58)], fill=(30, 140, 190), width=12); D.text((x + 76, y + 58), "pencere", font=f, fill=KOYU, anchor="lm")
x, y = P(33.4, -33.6); D.polygon([(x, y - 44), (x - 18, y + 8), (x, y - 4), (x + 18, y + 8)], fill=KOYU); D.text((x, y + 12), "K", font=F(34), fill=KOYU, anchor="ma")
im.save(yazili, quality=93); print(W, H)
