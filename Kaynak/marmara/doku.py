"""MARMARA'nın dokuları: sıva, beton, taş döşeme, ahşap, çim, güneş paneli, su, yapraklar, tabelalar. Hepsi hesapla çizilir, hiçbir resimden alınmaz.
python -X utf8 doku.py [ad ...]
Çıktı: doku/ad_renk.jpg|png, doku/ad_normal.jpg (oyun için) ve ham/ad_renk.raw, ham/ad_normal.raw (RGBA; normalin a'sı pürüz)."""
import sys, math, pathlib, numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont
HERE = pathlib.Path(__file__).parent; ONLY = set(sys.argv[1:]); N = 1024

def gurultu(cells, octaves=4, seed=1, n=N, stretch=(1, 1)):
    r = np.random.default_rng(seed); out, amp = np.zeros((n, n)), 1.0
    fy, fx = np.meshgrid(np.fft.fftfreq(n) * n, np.fft.rfftfreq(n) * n, indexing="ij"); f = np.hypot(fy * stretch[0], fx * stretch[1])
    for o in range(octaves):
        c = cells * 2 ** o; a = np.fft.irfft2(np.fft.rfft2(r.standard_normal((n, n))) * np.exp(-((f - c) / (c * 0.45)) ** 2), (n, n)); out += amp * a / a.std(); amp *= 0.55
    out = (out - out.mean()) / out.std(); return np.clip(0.5 + out * 0.2, 0, 1)
def bulan(a, s):
    k = int(s * 3) * 2 + 1; p = k // 2 + 1; q = np.pad(a, [(p, p), (p, p)] + [(0, 0)] * (a.ndim - 2), mode="wrap"); return cv2.GaussianBlur(q, (k, k), s)[p:-p, p:-p]
def yaz(ad, renk, yuk, puruz, guc, alfa=None):
    if ONLY and ad not in ONLY: return
    dx = (np.roll(yuk, -1, 1) - np.roll(yuk, 1, 1)) * guc; dy = (np.roll(yuk, -1, 0) - np.roll(yuk, 1, 0)) * guc
    n = np.stack([-dx, dy, np.ones_like(dx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    h, w = yuk.shape; b = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    c = b(renk); al = b(np.ones((h, w)) if alfa is None else alfa); nn = b(n * .5 + .5); pu = b(np.broadcast_to(puruz, (h, w)))
    np.dstack([c, al]).tofile(HERE / f"ham/{ad}_renk.raw"); np.dstack([nn, pu]).tofile(HERE / f"ham/{ad}_normal.raw")
    if alfa is None: cv2.imencode(".jpg", c[..., ::-1], [1, 92])[1].tofile(HERE / f"doku/{ad}_renk.jpg")
    else: cv2.imencode(".png", np.dstack([c[..., ::-1], al]))[1].tofile(HERE / f"doku/{ad}_renk.png")
    cv2.imencode(".jpg", nn[..., ::-1], [1, 90])[1].tofile(HERE / f"doku/{ad}_normal.jpg"); print(ad)
def L(c): return np.array(c, float)
yy, xx = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N, indexing="ij")

def siva():
    g = gurultu(5, 5, 11); i = gurultu(120, 3, 12); yaz("siva", L([.93, .928, .915])[None, None] * (.975 + .05 * g + .02 * (i - .5))[..., None], i * .6 + g * .2, .78 + .08 * i, 1.1)
def beton():
    g = gurultu(4, 6, 21); i = gurultu(150, 3, 22); goz = np.clip((gurultu(90, 2, 23) - .80) * 8, 0, 1)
    yaz("beton", L([.76, .765, .765])[None, None] * (.94 + .12 * g - .12 * goz)[..., None], i * .4 - goz, .66 + .14 * g, 1.2)
def doseme(ad, nx, ny, renk, oyn, derz, kaydir, pah=.006, seed=3, puruz=.62, tane=.03):
    """nx sütun, ny sıra taş; derz ve pah doku birimi. Satırlar kaydırılmış."""
    r = np.random.default_rng(seed); sat = np.floor(yy * ny).astype(int); u = xx * nx + (sat * kaydir) % 1; sut = np.floor(u).astype(int) % nx
    fx = np.abs(u - np.floor(u) - .5) / nx; fy = np.abs(yy * ny - sat - .5) / ny; ic = np.minimum(.5 / nx - fx, .5 / ny - fy)
    d = 1 - np.clip((ic - derz) / derz, 0, 1); p = r.random((ny, nx, 3))[sat, sut]; g = gurultu(9, 5, seed + 40); i = gurultu(170, 2, seed + 41)
    c = L(renk)[None, None] * (1 + oyn * (p[..., :1] - .5) * 2 + L([1, 0, -1]) * (p[..., 1:2] - .5) * oyn * .35) * (.965 + .05 * g + tane * (i - .5) * 2)[..., None]
    c = c * (1 - .42 * d[..., None]); yaz(ad, c, np.clip((ic - derz * .5) / pah, 0, 1) * .8 + i * .05, puruz + .10 * (g - .5) + .18 * d + .06 * (p[..., 2] - .5), 3.2)
def ahsap(ad, tahta, renk, seed, derz=.004):
    """Dikey tahtalar (y boyunca damar)."""
    r = np.random.default_rng(seed); k = np.floor(xx * tahta).astype(int); f = np.abs(xx * tahta - k - .5) / tahta; ic = .5 / tahta - f; p = r.random((tahta, 4))[k]
    dam = np.zeros((N, N)); uz = gurultu(34, 4, seed + 1, stretch=(9, 1)); ince = gurultu(160, 2, seed + 2, stretch=(22, 1))
    for j in range(tahta):
        m = k == j; dam[m] = np.roll(uz, int(p[m][0, 1] * N), 0)[m] if m.any() else 0
    c = L(renk)[None, None] * (.80 + .26 * p[..., :1] + .42 * (dam[..., None] - .5) + .16 * (ince[..., None] - .5)) * (1 + L([.06, 0, -.08]) * (p[..., 2:3] - .5) * 2)
    d = 1 - np.clip((ic - derz) / (derz * .8), 0, 1); c *= (1 - .72 * d)[..., None]; yaz(ad, c, np.clip(ic / (derz * 2.4), 0, 1) + dam * .08 + ince * .05, .50 + .16 * dam + .2 * d, 3.0)
def cim():
    a = gurultu(200, 2, 51); b = gurultu(60, 3, 52); g = gurultu(5, 4, 53); t = np.clip(a * .6 + b * .5, 0, 1)[..., None]
    yaz("cim", (L([.17, .29, .09]) * (1 - t) + L([.42, .56, .22]) * t) * (.86 + .28 * g[..., None]), a + b * .6, .92, 3.5)
def asfalt():
    a = gurultu(240, 2, 61); g = gurultu(6, 5, 62); yaz("asfalt", L([.33, .34, .355])[None, None] * (.90 + .14 * g + .14 * (a - .5))[..., None], a, .82, 1.3)
def panel():
    """Güneş paneli: 6 x 10 göze."""
    u, v = xx * 6, yy * 10; fx, fy = np.abs(u - np.floor(u) - .5), np.abs(v - np.floor(v) - .5); hat = np.clip((np.maximum(fx * 1.0, fy * 1.0) - .468) / .012, 0, 1); ince = np.clip((np.abs(((u * 4) % 1) - .5) - .47) / .02, 0, 1) * .35
    c = L([.035, .075, .17]) * (1 - hat[..., None]) + L([.55, .60, .66]) * hat[..., None] + ince[..., None] * .10; yaz("panel", c, hat * .2, .16 + .3 * hat, 1.0)
def su():
    a = gurultu(7, 5, 71, stretch=(1.0, .75)); yaz("su", np.broadcast_to(L([.03, .20, .26]), (N, N, 3)) * 1.0, a * 5.0, .05, 1.6)

def yaprak(ad, tur, seed):
    """Dal ucu: yaprak kümesi (saydam zeminli)."""
    S = 2048; im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); r = np.random.default_rng(seed)
    def leaf(cx, cy, boy, ang, ton):
        if tur == "cinar":
            uc = []
            for t in np.linspace(-math.pi * .82, math.pi * .82, 61):
                q = .50 + .50 * abs(math.cos(t * 2.5 / 1.02)) ** .8; q *= (1 - .32 * (abs(t) / math.pi) ** 1.3); uc.append((t, q * boy))
        else: uc = [(t, boy / math.sqrt(math.cos(t) ** 2 + (math.sin(t) / .20) ** 2)) for t in np.linspace(-math.pi, math.pi, 41)]
        pts = [(cx + math.cos(ang + t) * q, cy + math.sin(ang + t) * q) for t, q in uc]; d.polygon(pts, fill=tuple(int(np.clip(v, 0, 255)) for v in ton) + (255,))
        acik = tuple(int(min(255, v * 1.18)) for v in ton) + (255,)
        for t in ((0, .75, -.75, 1.5, -1.5) if tur == "cinar" else (0,)): d.line([(cx, cy), (cx + math.cos(ang + t) * boy * .78, cy + math.sin(ang + t) * boy * .78)], fill=acik, width=5)
    for k in range(5): # ince dallar
        a = r.random() * 6.28; d.line([(S / 2, S / 2), (S / 2 + math.cos(a) * S * .36, S / 2 + math.sin(a) * S * .36)], fill=(96, 84, 62, 255), width=12)
    sayi = 46 if tur == "cinar" else 150
    for k in range(sayi):
        q = math.sqrt(r.random()) * S * (.36 if tur == "cinar" else .42); a = r.random() * 6.283; boy = (S * .125 if tur == "cinar" else S * .085) * (.75 + .5 * r.random()); s = .74 + .42 * k / sayi + r.normal(0, .06)
        ton = L([98, 134, 50]) if tur == "cinar" else L([116, 132, 92]); ton = ton * s + r.normal(0, 6, 3); leaf(S / 2 + math.cos(a) * q, S / 2 + math.sin(a) * q, boy, r.random() * 6.283 if tur == "cinar" else a + r.normal(0, .7), ton)
    a = np.asarray(im).astype(np.float32); al = a[..., 3:] / 255; f = lambda q: cv2.resize(q, (N, N), interpolation=cv2.INTER_AREA); m = f(al[..., 0]); c = f(a[..., :3] * al) / np.maximum(m, 1e-3)[..., None] / 255
    ort = (c * m[..., None]).sum((0, 1)) / m.sum(); c = np.where(m[..., None] > .02, c, ort); yaz(ad, c, np.zeros((N, N)), .7, 0, m)

ISIMLER = ["KAFE", "FIRIN", "KİTABEVİ", "ÇİÇEKÇİ", "ECZANE", "DONDURMA", "BALIKÇI", "MANAV", "KIRTASİYE", "TASARIM", "BİSİKLET", "MÜZİK", "ÇARŞI", "MEYDAN", "SAHİL", "MARMARA"]
def tabela():
    """2 sütun x 8 sıra yazı: 0-15. Koyu zemine beyaz ışıklı harf (alfa: harf)."""
    W = 2048; im = Image.new("L", (W, W), 0); d = ImageDraw.Draw(im); f = ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", 150)
    for i, s in enumerate(ISIMLER):
        cx, cy = (i % 2 + .5) * W / 2, (i // 2 + .5) * W / 8; b = d.textbbox((0, 0), s, font=f); w = b[2] - b[0]; g = f
        if w > W * .44: g = ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", int(150 * W * .44 / w)); b = d.textbbox((0, 0), s, font=g)
        d.text((cx - (b[0] + b[2]) / 2, cy - (b[1] + b[3]) / 2), s, font=g, fill=255)
    a = cv2.resize(np.asarray(im), (N, N), interpolation=cv2.INTER_AREA) / 255.0; yaz("tabela", np.ones((N, N, 3)), np.zeros((N, N)), .4, 0, a)
def yon():
    """Yön panosu: 2 x 2 göze: A, B, C ve MARMARA haritası."""
    W = 2048; im = Image.new("RGB", (W, W), (14, 46, 58)); d = ImageDraw.Draw(im); H = W // 2; F = lambda s: ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", s)
    for i, (h, ad, renk) in enumerate([("A", "SAHİL", (24, 104, 176)), ("B", "ÇARŞI", (226, 122, 30)), ("", "MARMARA", (30, 168, 160))]):
        x, y = (i % 2) * H, (i // 2) * H; d.rectangle([x, y, x + H, y + H], fill=renk); d.text((x + H / 2, y + H * .42), h, font=F(720), fill="white", anchor="mm"); d.text((x + H / 2, y + H * .86), ad, font=F(150), fill="white", anchor="mm")
    x, y = H, H; d.rectangle([x, y, x + H, y + H], fill=(16, 62, 80)); d.text((x + H / 2, y + H * .20), "MARMARA", font=F(170), fill="white", anchor="mm")
    for i, (h, renk) in enumerate([("B", (226, 122, 30)), ("", (30, 168, 160)), ("A", (24, 104, 176))]):
        q = x + H * (.2 + .3 * i); d.ellipse([q - 120, y + H * .58 - 120, q + 120, y + H * .58 + 120], fill=renk); d.text((q, y + H * .58), h, font=F(170), fill="white", anchor="mm")
    yaz("yon", cv2.resize(np.asarray(im), (N, N), interpolation=cv2.INTER_AREA) / 255.0, np.zeros((N, N)), .3, 0)

def isaret():
    """Duvara boyanan harfler: A, B, sağ ok, halka (alfa: biçim)."""
    W = 2048; H = W // 2; im = Image.new("L", (W, W), 0); d = ImageDraw.Draw(im); F = ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", 1130)
    for i, h in enumerate("AB"): d.text((i * H + H / 2, H / 2 + 4), h, font=F, fill=255, anchor="mm", stroke_width=26, stroke_fill=255)
    y = H + H // 2; d.line([(130, y), (800, y)], fill=255, width=150); d.line([(560, y - 300), (860, y), (560, y + 300)], fill=255, width=150, joint="curve"); d.ellipse([H + 60, H + 60, W - 60, W - 60], outline=255, width=90)
    a = cv2.resize(np.asarray(im), (N, N), interpolation=cv2.INTER_AREA) / 255.0; yaz("isaret", np.ones((N, N, 3)), np.zeros((N, N)), .4, 0, a)

siva(); beton(); cim(); asfalt(); panel(); su(); tabela(); yon(); isaret()
doseme("tas_acik", 4, 8, [.80, .785, .755], .045, .0014, .5, seed=3)                       # 4,8 m: 120 x 60 cm plak
doseme("tas_gri", 6, 12, [.565, .57, .58], .06, .0016, .5, seed=5, puruz=.68)              # 3,6 m: 60 x 30 cm
doseme("kaplama", 2, 4, [.845, .84, .825], .018, .0011, 0, pah=.003, seed=8, puruz=.42, tane=.012)  # 4,8 m: 240 x 120 cm seramik cephe
ahsap("ahsap", 10, [.64, .44, .27], 81, .0045); ahsap("guverte", 7, [.67, .54, .41], 91, .004)
yaprak("yaprak_cinar", "cinar", 5); yaprak("yaprak_zeytin", "zeytin", 6)
# Toplu bakış
if not ONLY:
    ps = sorted((HERE / "doku").glob("*_renk.*")); im = np.full((260 * 4, 260 * 4, 3), 128, np.uint8)
    for i, p in enumerate(ps[:16]):
        a = cv2.imdecode(np.fromfile(p, np.uint8), -1); a = cv2.resize(a, (256, 256), interpolation=cv2.INTER_AREA)
        if a.shape[2] == 4: al = a[..., 3:] / 255; a = (a[..., :3] * al + np.array([200, 120, 60]) * (1 - al)).astype(np.uint8)
        im[i // 4 * 260:i // 4 * 260 + 256, i % 4 * 260:i % 4 * 260 + 256] = a
    cv2.imwrite(str(HERE / "cikti/dokular.jpg"), im)
