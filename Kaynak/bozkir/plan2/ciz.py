"""Planı çizer: python -X utf8 ciz.py cikti.jpg"""
import sys, math, numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import duzen as d, olc
S, AA = 16, 2; k = S * AA; MX, MY, YAN = 50, 130, 800
GW, GH = d.W * S + MX + YAN, d.D * S + MY + 50
INK, SOL = "#22272D", "#666D75"; KIR, MAV = "#A3243A", "#1F55A5"
RENK = {"UZUN": "#D9741A", "KISA": "#0F8C80", "ORTA": "#5E6B78", "DAR SOKAK": "#8A4FB0", "ARKA A": "#2F78C8", "ARKA B": "#2F78C8"}
F = lambda s, b=False: ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if b else "segoeui.ttf"), int(s * AA))
P = lambda p: ((p[0] + d.W / 2) * k + MX * AA, (p[1] + d.D / 2) * k + MY * AA)
im = Image.new("RGB", (GW * AA, GH * AA), "#F7F5F0")
m = olc.acik(k); X0, Y0 = MX * AA, MY * AA
yapi = Image.new("RGB", (d.W * k, d.D * k), "#C3C8CD"); im.paste(yapi, (X0, Y0))
zemin = np.full((*m.shape, 3), (240, 230, 212), np.float32)                     # yollar: açık kum
yy, xx = np.mgrid[0:m.shape[0], 0:m.shape[1]]; wx, wz = xx / k - d.W / 2, yy / k - d.D / 2
def ton(x0, z0, x1, z1, c): zemin[(wx >= x0) & (wx < x1) & (wz >= z0) & (wz < z1)] = c
ton(15.9, -13, 34, 4.6, (226, 238, 246)); ton(-34, -12, -16.9, 5.1, (244, 214, 168)); ton(-10.5, 22.8, 12.2, 36, (244, 222, 222)); ton(-5, -36, 13, -26, (218, 228, 243))
im.paste(Image.fromarray(zemin.astype(np.uint8)), (X0, Y0), Image.fromarray(m))
kon, _ = cv2.findContours(cv2.threshold(m, 127, 255, 0)[1], cv2.RETR_LIST, cv2.CHAIN_APPROX_NONE)
golge = np.roll(cv2.GaussianBlur(255 - m, (0, 0), k * .35), (int(.35 * k), int(.35 * k)), (0, 1)); im.paste(Image.new("RGB", yapi.size, "#8C8474"), (X0, Y0), Image.fromarray((np.minimum(golge, m) * .38).astype(np.uint8)))
g = ImageDraw.Draw(im, "RGBA")
for c in kon:
    c = [(int(p[0][0]) + X0, int(p[0][1]) + Y0) for p in c]; g.line(c + [c[0]], fill="#7E868E", width=3 * AA // 2)
def yazi(p, t, s=14, b=False, c=INK, a="mm", zem=None):
    x, y = P(p)
    if zem: w = g.textlength(t, font=F(s, b)) / 2 + 7 * AA; h = s * .82 * AA; g.rounded_rectangle([x - w, y - h, x + w, y + h], 6 * AA, fill=zem)
    g.text((x, y), t, font=F(s, b), fill=c, anchor=a)
def dik(q): (x0, y0), (x1, y1) = P(q[:2]), P(q[2:]); return [x0, y0, x1, y1]
YON = {"k": (0, -1), "g": (0, 1), "d": (1, 0)}
for q, y in d.RAMPA:
    b = dik(q); g.rectangle(b, fill=(150, 130, 95, 38)); v = YON[y]; cx, cy = (b[0] + b[2]) / 2, (b[1] + b[3]) / 2
    for o in (-.7, .25, 1.2):
        e = (cx + b[2] * 0 + 26 * AA, cy + v[1] * o * 13 * AA); g.line([(e[0] - 7 * AA, e[1] - v[1] * 6 * AA), e, (e[0] + 7 * AA, e[1] - v[1] * 6 * AA)], fill=(110, 90, 60, 200), width=2 * AA)
for q, y, n in d.BASAMAK:
    b = dik(q)
    for i in range(n + 1): x = b[0] + (b[2] - b[0]) * i / n; g.line([(x, b[1]), (x, b[3])], fill="#7C8893", width=2 * AA)
for q, t in d.SEKI: g.rounded_rectangle(dik(q), 14 * AA, fill=(255, 255, 255, 120), outline="#7C8893", width=2 * AA)
g.rounded_rectangle(dik(d.CUKUR), 22 * AA, fill=(120, 95, 60, 60), outline="#9A8158", width=2 * AA)
for a, b, w in d.KENAR: g.line([P(a), P(b)], fill="#0F8C80", width=5 * AA)
for q in d.PENCERE: b = dik((-17.0, q[1], -14.2, q[3])); g.rectangle(b, fill="#BFE3EC", outline="#3E8FA3", width=2 * AA)
# yollar
Y = olc.yollar(); hat = olc.hatlar(.5, 40)[0][0]; assert olc.uzun(hat[1]) and olc.uzun(hat[2]), ('en uzun hat Uzun yolda değil', hat)
def yuvarla(p, n=3):
    for _ in range(n): p = [p[0]] + [q for a, b in zip(p, p[1:]) for q in ([a[0]*.75+b[0]*.25, a[1]*.75+b[1]*.25], [a[0]*.25+b[0]*.75, a[1]*.25+b[1]*.75])] + [p[-1]]
    return p
def serit(C, c, w=7):
    q = [P(a) for a in yuvarla(C)]; o = [q[0]]
    for a in q[1:]:
        if math.dist(a, o[-1]) > 3: o.append(a)
    g.line(o, fill=c, width=w * AA, joint="curve")
    for e in (o[0], o[-1]): g.ellipse([e[0] - w*AA/2, e[1] - w*AA/2, e[0] + w*AA/2, e[1] + w*AA/2], fill=c)
for y in Y:
    if y[0] != "ORTA": serit(y[4], RENK[y[0]])
orta = [y for y in Y if y[0] == "ORTA"][0]; serit([p for p in orta[4] if p[0] > -15.5], RENK["ORTA"])
kol = olc.yol((-23, 15.4), (2.5, 17.5))[1]; serit(kol, "#B48CCB", 5)
u, v = P(hat[1]), P(hat[2]); n = 34
for i in range(0, n, 2): a, b = i / n, (i + 1) / n; g.line([(u[0]+(v[0]-u[0])*a, u[1]+(v[1]-u[1])*a), (u[0]+(v[0]-u[0])*b, u[1]+(v[1]-u[1])*b)], fill=INK, width=2 * AA)
def yumusak(p, c): g.polygon([P(q) for q in p], fill=c); g.line([P(q) for q in p] + [P(p[0]), P(p[1])], fill=c, width=8 * AA, joint="curve")
for q in d.SIPER: yumusak(olc.kutu(q[1], q[2], q[3] - .5, q[4] - .5, q[5]), "#3F474F" if q[6] > 2 else "#A9793F")
for a, b, w in d.KANAT: g.line([P(a), P(b)], fill="#3F474F", width=int(w * k))
for t, c in (("kirmizi", KIR), ("mavi", MAV)):
    for p in d.DOGUS[t]: x, y = P(p); g.ellipse([x - 5*AA, y - 5*AA, x + 5*AA, y + 5*AA], fill=c, outline="white", width=AA)
# bölgeler
for b, (x, z, r) in d.BOLGE.items(): c = "#2C6F9E" if b == "A" else "#B8791F"; x0, y0 = P((x, z)); r *= k; g.ellipse([x0 - r, y0 - r, x0 + r, y0 + r], outline=c, width=3 * AA)
for b, p in (("A", (30.2, -4.2)), ("B", (-29.8, -3.6))): c = "#2C6F9E" if b == "A" else "#B8791F"; x0, y0 = P(p); r = 1.9 * k; g.ellipse([x0 - r, y0 - r, x0 + r, y0 + r], fill=c); g.text((x0, y0), b, font=F(38, True), fill="white", anchor="mm")
def ok_(p, t, c): yazi(p, t, 15, True, "white", zem=c)
for q, t in d.SEKI: yazi(((q[0] + q[2]) / 2 + (1.2 if q[0] > 0 else -1.2), q[1] + .9), t, 13, True, "#44505B")
for p, t in d.KOT: yazi(p, t, 13, True, "#44505B", zem=(255, 255, 255, 215))
yazi((30.7, 26), "çukur 0", 13, True, "#6E5630")
NO = {"UZUN": 1, "KISA": 2, "ORTA": 3, "DAR SOKAK": 4, "ARKA A": 5, "ARKA B": 6}
def rozet(x, y, n, c, r=13): g.ellipse([x - r*AA, y - r*AA, x + r*AA, y + r*AA], fill=c, outline="white", width=2 * AA); g.text((x, y), str(n), font=F(16, True), fill="white", anchor="mm")
for ad, p, t in (("UZUN", (30, 16.6), "UZUN"), ("KISA", (9.3, 9.2), "KISA"), ("ORTA", (2.2, 3), "ORTA"), ("DAR SOKAK", (-21.6, 28.4), "DAR SOKAK"), ("ARKA A", (20.4, -24), "ARKA A"), ("ARKA B", (-7, -22.6), "ARKA B")):
    x, y = P(p); rozet(x, y, NO[ad], RENK[ad]); yazi((p[0], p[1] + 1.75), t, 13, True, "white", zem=RENK[ad])
yazi((-9, 15.4), "kol", 12, True, "#7A4A99", zem=(255, 255, 255, 215))
yazi((-15.6, -8.9), "pencere", 12, True, "#2B6E7F", zem=(255, 255, 255, 215)); yazi((-15.6, 1.9), "çift kapı", 12, True, INK, zem=(255, 255, 255, 215)); yazi((3.4, -7.3), "çift kapı", 12, True, INK, zem=(255, 255, 255, 215)); yazi((15, 21.6), "çift kapı", 12, True, INK, zem=(255, 255, 255, 215))
yazi((1, 34.2), "KIRMIZI ÜS", 15, True, "white", zem=KIR); yazi((4.6, -31.5), "MAVİ ÜS", 15, True, "white", zem=MAV)
# yan sayfa
T = lambda x, y, t, s=15, b=False, c=INK, a="la": g.text((x * AA, y * AA), t, font=F(s, b), fill=c, anchor=a)
T(MX, 28, "BOZKIR", 38, True); T(MX, 82, f"2045, güneş yerleşkesi · üstten plan · {d.W} x {d.D} m, çevre duvarı dahil", 17, c=SOL)
x, y = MX + d.W * S + 40, MY; sag = GW - 40; vir = lambda v, n=1: f"{v:.{n}f}".replace(".", ",")
T(x, y, "Yollar", 21, True); y += 40
by = {q[0]: q for q in Y}
for ad, t1, t2 in (("UZUN", "UZUN", "Dar kapı, çukur, köşe, geniş yol; rampayla A."), ("KISA", "KISA", "Ortanın yanındaki yüksek yol, merdivenle A."), ("ORTA", "ORTA", "Düz ve hafif inişli; ucundaki çift kapı görüşü keser."),
                   ("DAR SOKAK", "DAR SOKAK", "Üstü açık, kıvrımlı; B'ye çıkar, bir kolu ortaya iner."), ("ARKA A", "ARKA A", "Mavi üsten rampayla A'nın arkasına."), ("ARKA B", "ARKA B", "Mavi üsten B'nin çift kapısına; yanında yüksek pencere.")):
    rozet((x + 14) * AA, (y + 21) * AA, NO[ad], RENK[ad]); T(x + 42, y, t1, 16, True, RENK[ad]); T(x + 42, y + 22, t2, 15, c="#3A4148"); T(sag, y, f"{vir(by[ad][3], 0)} m", 16, True, a="ra"); y += 55
y += 14; T(x, y, "Bölgeye varış (en kısa yol)", 21, True); y += 38
KOL = (sag - 330, sag - 165, sag)
for c, t, r in zip(KOL, ("Kırmızı", "Mavi", "Yol farkı"), (KIR, MAV, INK)): T(c, y, t, 15, True, r, "ra")
y += 27
for b in "AB":
    kk = min(q[3] for q in Y if q[2] == b and q[1] == "kirmizi"); mm = min(q[3] for q in Y if q[2] == b and q[1] == "mavi")
    T(x, y, f"{b} bölgesi, depar", 16, True); T(KOL[0], y, vir(kk/7.8) + " sn", 16, a="ra"); T(KOL[1], y, vir(mm/7.8) + " sn", 16, a="ra"); T(KOL[2], y, "%" + vir(abs(kk-mm)/max(kk, mm)*100), 16, True, a="ra"); y += 26
    T(x, y, "koşu", 15, c=SOL); T(KOL[0], y, f"{vir(kk/5.6)} sn", 15, c=SOL, a="ra"); T(KOL[1], y, f"{vir(mm/5.6)} sn", 15, c=SOL, a="ra"); y += 32
y += 14; T(x, y, "İlk karşılaşma (iki takım da deparla)", 21, True); y += 38
for a, b, t in (("KISA", "ARKA A", "A, Kısa'dan gelen"), ("UZUN", "ARKA A", "A, Uzun'dan gelen"), ("DAR SOKAK", "ARKA B", "B, Dar Sokak'tan gelen")):
    z = olc.temas(by[a][4], by[b][4]); T(x, y, t, 16); T(sag, y, vir(z[0]) + " sn", 16, True, a="ra"); y += 28
y += 20; T(x, y, "İşaretler", 21, True); y += 38
def isaret(ciz, t, v=""):
    global y
    ciz(x * AA, (y + 11) * AA); T(x + 48, y, t, 15.5); T(sag, y, v, 16, True, a="ra"); y += 29
isaret(lambda a, b: [g.line([(a + i*9*AA, b), (a + (i*9+5)*AA, b)], fill=INK, width=2*AA) for i in range(4)], "En uzun nişan hattı, Uzun yolda", vir(hat[0], 0) + " m")
kut = lambda c, o=None: (lambda a, b: g.rounded_rectangle([a + 4*AA, b - 9*AA, a + 30*AA, b + 9*AA], 4*AA, fill=c, outline=o, width=2*AA))
isaret(kut("#3F474F"), "Yüksek siper ve kapı kanadı, ayakta saklar", "2,5 m"); isaret(kut("#A9793F"), "Alçak siper, çömelince saklar", "1,2 m"); isaret(kut("#FFFFFF", "#7C8893"), "Seki: bölgenin yüksek köşesi"); isaret(kut("#D8C7A8", "#9A8158"), "Çukur: kapı çıkışında alçak siper alanı")
isaret(lambda a, b: g.line([(a, b), (a + 34*AA, b)], fill="#0F8C80", width=5*AA), "Yükseklik kenarı: atlanır, kutudan tırmanılır"); isaret(lambda a, b: [g.line([(a+10*AA, b+(o+5)*AA), (a+17*AA, b+(o-1)*AA), (a+24*AA, b+(o+5)*AA)], fill="#6E5A3C", width=2*AA) for o in (-6, 2)], "Rampa, ok yukarıyı gösterir"); isaret(lambda a, b: g.text((a + 17*AA, b), "+1", font=F(14, True), fill="#44505B", anchor="mm"), "Zemin yüksekliği, metre"); isaret(lambda a, b: [g.ellipse([a + q*AA, b - 5*AA, a + (q+10)*AA, b + 5*AA], fill=c) for q, c in ((5, KIR), (19, MAV))], "Doğuş noktası, takım başına", "16")
y += 24; g.line([(x*AA, y*AA), ((x + 20*S)*AA, y*AA)], fill=INK, width=3*AA)
for q, t in ((0, "0"), (10, "10"), (20, "20 m")): g.line([((x+q*S)*AA, (y-6)*AA), ((x+q*S)*AA, (y+6)*AA)], fill=INK, width=2*AA); T(x + q*S, y + 9, t, 14, a="ma")
xk = sag - 30; g.polygon([(xk*AA, (y-26)*AA), ((xk-11)*AA, (y+10)*AA), (xk*AA, (y+2)*AA), ((xk+11)*AA, (y+10)*AA)], fill=INK); T(xk, y + 12, "Kuzey", 14, True, a="ma")
im.resize((GW, GH), Image.LANCZOS).save(sys.argv[1], quality=93); print(GW, GH, "son satır", y, "hat", hat)
