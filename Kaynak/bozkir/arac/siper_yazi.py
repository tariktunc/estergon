# Siper haritası: siper_yazi.py KUS_BAKISI.jpg CIKTI
import sys, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent.parent / "plan2")); import duzen
from PIL import Image, ImageDraw, ImageFont
im = Image.open(sys.argv[1]).convert("RGB"); W, H = im.size; k = W / 72; out = Image.new("RGB", (W + 760, H), (244, 246, 248)); out.paste(im, (0, 0)); D = ImageDraw.Draw(out)
F = lambda n, b=True: ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if b else "segoeui.ttf"), n); AD = {}
YENI = {(23.5, 19.7): "Güvenlik kulübesi", (22.95, 21.6): "Donanım sandığı", (27, 10.6): "Donanım sandığı", (-6.95, -3.2): "Donanım sandığı", (-19.45, 22.2): "Donanım sandığı", (18.4, 23.2): "Elektrik dolabı", (.85, 8.4): "Elektrik dolabı"}
y, last = 40, None; D.text((W + 50, y), "BOZKIR siperleri", font=F(56), fill=(30, 38, 48)); y += 84
D.text((W + 50, y), "yeşil: ayakta saklar   turuncu: çömelince", font=F(32, False), fill=(90, 98, 108)); y += 70
for i, q in enumerate(duzen.SIPER, 1):
    yer, x, z, h, ad = q[0], q[1], q[2], q[6], YENI.get((q[1], q[2]), q[8] or "Üs duvarı"); c = (28, 132, 88) if h >= 2 else (214, 112, 24)
    if yer != last: D.text((W + 50, y + 8), {"uzun": "UZUN", "orta": "ORTA", "kisa": "KISA", "arka": "ARKA", "sokak": "DAR SOKAK", "kirmizi": "KIRMIZI ÜS", "mavi": "MAVİ ÜS"}.get(yer, yer), font=F(36), fill=(30, 38, 48)); y += 58; last = yer
    for px, py in ((W / 2 + x * k, H / 2 + z * k), (W + 90, y + 20)): D.ellipse([px - 23, py - 23, px + 23, py + 23], fill=c, outline="white", width=4); D.text((px, py - 1), str(i), font=F(27), fill="white", anchor="mm")
    D.text((W + 130, y + 20), f"{ad}", font=F(32, False), fill=(40, 48, 58), anchor="lm"); y += 50
out.save(sys.argv[2], quality=92); print(out.size, y, i)
