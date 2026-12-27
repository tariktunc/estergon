"""BOZKIR dokuları: hepsi kodla çizilir, dışarıdan dosya kullanılmaz.
Kullanım: python -X utf8 doku.py DOKU_KLASORU HAM_KLASORU
Her yüzey üç resimdir: _renk (sRGB), _normal (OpenGL yönü), _orm (r oyuk karanlığı, g pürüz, b metal). HAM: çizicinin okuduğu ham kopya."""
import sys, pathlib, numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont
OUT, RAW = map(pathlib.Path, sys.argv[1:3]); OUT.mkdir(parents=True, exist_ok=True); RAW.mkdir(parents=True, exist_ok=True)
N = 1024
rng = np.random.default_rng(2045)

def noise(p, lo=1, hi=512, ax=1.0, ay=1.0):
    """Kenarı birleşen gürültü; p büyüdükçe yumuşar, ax/ay yönlü uzatır."""
    f = np.fft.fft2(rng.standard_normal((N, N))); k = np.fft.fftfreq(N) * N; kx, ky = np.meshgrid(k * ax, k * ay)
    r = np.hypot(kx, ky); r[0, 0] = 1; g = r ** -p * (r >= lo) * (r <= hi); g[0, 0] = 0
    a = np.real(np.fft.ifft2(f * g)); return a / a.std()

def blur(a, s): 
    b = np.pad(a, 32, mode="wrap"); return cv2.GaussianBlur(b, (0, 0), s)[32:-32, 32:-32]

def save(name, color, height, rough, ao=None, metal=None, strength=1.0):
    color = np.clip(color, 0, 1); gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength; gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack([-gx, gy, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=2, keepdims=True); n = n * .5 + .5
    ao = np.ones((N, N)) if ao is None else ao; metal = np.zeros((N, N)) if metal is None else metal
    orm = np.dstack([np.clip(ao, 0, 1), np.clip(rough * np.ones((N, N)), 0, 1), metal])
    b = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    for k, a in (("renk", color), ("normal", n), ("orm", orm)): Image.fromarray(b(a)).save(OUT / f"{name}_{k}.jpg", quality=92)
    b(color).tofile(RAW / f"{name}_renk.raw"); np.dstack([b(n[..., 0]), b(n[..., 1]), b(orm[..., 1]), b(orm[..., 0])]).tofile(RAW / f"{name}_nro.raw"); print(name, color.mean((0, 1)).round(3))

def lines(period_x, period_y, w, stagger=False):
    """Derz: 1 taş, 0 derz; kenarları yumuşak."""
    y, x = np.mgrid[0:N, 0:N].astype(float); row = np.floor(y / period_y); xx = x + (row % 2) * period_x / 2 if stagger else x
    dx = np.minimum(xx % period_x, period_x - xx % period_x); dy = np.minimum(y % period_y, period_y - y % period_y)
    ident = (np.floor(xx / period_x) % (N / period_x)) * 37 + row; return np.clip(np.minimum(dx, dy) / w, 0, 1), ident

def per_cell(ident, amount):
    u, inv = np.unique(ident, return_inverse=True); return (rng.random(len(u)) * 2 - 1)[inv].reshape(ident.shape) * amount

flat = lambda v: np.ones((N, N, 3)) * np.array(v)
# Açık beton: 4 m, 2 x 4 m'lik düzgün levha, çok hafif bulut
c, g = noise(1.6, 1, 60), noise(.4, 60, 512); j, i = lines(512, 1024, 2.6)
save("beton", flat([.86, .845, .82]) * (1 + .014 * c + .005 * g + per_cell(i, .012))[..., None] * (.72 + .28 * j)[..., None], .05 * g + 1.5 * j, .74 + .04 * c, .7 + .3 * j, strength=.35)
# Beyaz seramik cephe: 2,4 m, ince derzli 1,2 x 0,6 levha
c, g = noise(1.8, 1, 30), noise(.2, 90, 512); j, i = lines(512, 256, 2.2)
save("seramik", flat([.90, .895, .88]) * (1 + .008 * c + .004 * g + per_cell(i, .012))[..., None] * (.70 + .30 * j)[..., None], .05 * g + 1.5 * j, .42 + .03 * c, .7 + .3 * j, strength=.4)
# Kum tonunda döşeme: 4 m, şaşırtmalı 2 x 1 m büyük plak
c, g = noise(1.4, 2, 80), noise(.1, 120, 512); j, i = lines(512, 256, 2.4, True); s = np.clip(noise(.0, 200, 512) - 1.6, 0, 1)
save("zemin", flat([.690, .612, .500]) * (1 + .020 * c + .018 * g + per_cell(i, .030) - .07 * s)[..., None] * (.74 + .26 * j)[..., None], .12 * g + 1.4 * j, .84 + .03 * c, .72 + .28 * j, strength=.35)
# Yürüyüş şeridi: açık, fırçalı beton, 3 m
c, g = noise(1.4, 2, 80), noise(.3, 60, 512, .06, 1.); j, i = lines(1024, 512, 2.6)
save("serit", flat([.83, .785, .70]) * (1 + .016 * c + .014 * g + per_cell(i, .015))[..., None] * (.76 + .24 * j)[..., None], .35 * g + 1.4 * j, .82 + .03 * c, .74 + .26 * j, strength=.35)
# İnce ahşap: 2 m, 12,5 cm dikey lata
y, x = np.mgrid[0:N, 0:N].astype(float); p = 64; e = np.minimum(x % p, p - x % p); j = np.clip((e - 1.2) / 3.2, 0, 1); board = np.floor(x / p)
g = noise(1.0, 3, 512, 1., .045); g2 = noise(.5, 60, 512, 1., .03); tone = per_cell(board, .11); mix = np.clip(.5 + .16 * g + tone, 0, 1)[..., None]
wood = np.array([.60, .465, .335]) * (1 - mix) + np.array([.78, .655, .505]) * mix
save("ahsap", wood * (1 + .035 * g2)[..., None] * (.26 + .74 * j)[..., None], .22 * g2 + 3.2 * j, .60 + .05 * g, .45 + .55 * j, strength=.45)
# Güneş paneli: 2 m, iki yan yana 1 x 2 m modül; koyu göz, ince gümüş hat, açık çerçeve
j, i = lines(512, 1024, 7.); fr = 1 - np.clip(j * 1.2, 0, 1); cx, ci = lines(512 / 6, 1024 / 12, 1.8); bus = np.clip(np.abs((x % (512 / 18)) - 512 / 36) / 1.0, 0, 1)
cell = np.array([.045, .075, .150]) * (1 + per_cell(ci, .10))[..., None] * (1 + .03 * noise(.8, 4, 200))[..., None]
col = cell * np.minimum(cx, .75 + .25 * bus)[..., None] + np.array([.34, .37, .42]) * (1 - np.minimum(cx, .82 + .18 * bus))[..., None] * .6
save("panel", col * (1 - fr)[..., None] + np.array([.62, .64, .66]) * fr[..., None], 1.0 * (1 - j), .16 + .3 * fr, metal=.5 * fr, strength=.4)
# Bozkır toprağı: 8 m, kuru ot lekeli
c, m, g = noise(1.5, 2, 40), noise(.9, 8, 200), noise(.1, 100, 512); k = np.clip(.5 + .28 * c + .16 * m, 0, 1)[..., None]
save("bozkir", (np.array([.66, .585, .44]) * k + np.array([.50, .49, .345]) * (1 - k)) * (1 + .05 * g + .05 * m)[..., None], .5 * g + .6 * m, .95, .85 + .1 * g, strength=.5)
# Çakıl örtü: 1,5 m, peyzaj yatağı
pts = rng.random((2600, 2)) * N; d1 = np.full((N, N), 1e9); idn = np.zeros((N, N))
for n, (px, py) in enumerate(pts):
    r = 34; xs = (np.arange(int(px) - r, int(px) + r)); ys = (np.arange(int(py) - r, int(py) + r)); X, Y = np.meshgrid(xs, ys); d = np.hypot(X - px, Y - py); a = np.ix_(ys % N, xs % N); cur = d1[a]; m = d < cur; cur[m] = d[m]; d1[a] = cur; t = idn[a]; t[m] = n; idn[a] = t
h = np.clip(1 - (d1 / 14) ** 2, 0, 1)
save("cakil", flat([.70, .62, .51]) * (1 + per_cell(idn, .16))[..., None] * (.5 + .5 * np.sqrt(h))[..., None], 7 * blur(np.sqrt(h), 1.2), .9, .45 + .55 * h, strength=.35)
# Havalandırma ızgarası: 1 m, 6,25 cm yatay kanat
p = 64; t = (y % p) / p; h = np.where(t < .72, t / .72, 1 - (t - .72) / .28)
save("izgara", flat([.60, .62, .64]) * (.35 + .65 * np.clip(1.15 - t, 0, 1))[..., None], 10 * h, .5, .4 + .6 * h, strength=.25)
# Sıva: 3 m, ince taneli, çok hafif mala izi; yatay fuga 1,5 m
c, m, g = noise(1.7, 1, 40), noise(.9, 10, 200, 1., .5), noise(0., 90, 512); j, i = lines(1024, 512, 3.2)
save("siva", flat([.885, .865, .83]) * (1 + .016 * c + .012 * m + .012 * g)[..., None] * (.80 + .20 * j)[..., None], .10 * g + .10 * m + 1.4 * j, .88 + .03 * m, .8 + .2 * j, strength=.5)
# Asfalt: 2 m, açık gri, ince agrega
c, g, v = noise(1.6, 1, 30), noise(0., 120, 512), np.clip(noise(0., 150, 512) - 1.3, 0, 2)
save("asfalt", flat([.40, .405, .415]) * (1 + .035 * c + .05 * g)[..., None] + (.13 * v)[..., None], .35 * g + .3 * v, .88 - .05 * v, .92 + .04 * g, strength=.6)
# Fırçalı metal: 2 m, 1 m'lik levha
c, g = noise(1.5, 1, 20), noise(.35, 40, 512, .04, 1.); j, i = lines(512, 512, 2.6)
save("metal", flat([.66, .675, .69]) * (1 + .02 * c + .025 * g + per_cell(i, .02))[..., None] * (.6 + .4 * j)[..., None], .18 * g + 1.6 * j, .40 + .05 * g, .7 + .3 * j, metal=.6 * np.ones((N, N)), strength=.35)
# Leke: büyük yüzeylerde yinelenmeyi kırar
a = blur(noise(1.5, 1, 40), 2); np.repeat((np.clip(.5 + .2 * a, 0, 1) * 255).astype(np.uint8)[..., None], 3, 2).tofile(RAW / "leke_renk.raw"); Image.fromarray((np.clip(.5 + .2 * a, 0, 1) * 255).astype(np.uint8)).save(OUT / "leke.jpg", quality=92)

# Yazı levhası: 2048; satır satır, koordinatlar Yazi.cs ile aynı (satır yüksekliği 256; büyük harfler 512)
im = Image.new("L", (2048, 2048), 0); dr = ImageDraw.Draw(im); font = lambda s: ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", s)
def put(t, x0, y0, w, h, s):
    f = font(s); b = dr.textbbox((0, 0), t, font=f)
    while b[2] - b[0] > w - 20: s -= 4; f = font(s); b = dr.textbbox((0, 0), t, font=f)
    dr.text((x0 + (w - b[2] - b[0]) / 2, y0 + (h - b[3] - b[1]) / 2), t, 255, font=f)
for k, t in enumerate("AB"): put(t, k * 512, 0, 512, 512, 560)
for k, yon in ((2, 1), (3, -1)):                       # yön okları: sağ, sol; uçları yuvarlak
    n = lambda u, v: (k * 512 + 256 + yon * u, 256 + v); q = [n(-170, 0), n(165, 0)]; dr.line(q, 255, 62); dr.line([n(20, -150), n(170, 0), n(20, 150)], 255, 62, joint="curve")
    for u, v in ((-170, 0), (170, 0), (20, -150), (20, 150)): a, b = n(u, v); dr.ellipse([a - 31, b - 31, a + 31, b + 31], 255)
for k, t in enumerate(["ARAŞTIRMA MERKEZİ", "ENERJİ MERKEZİ", "BOZKIR YERLEŞKESİ", "SERAMİK ATÖLYESİ", "TOHUM EVİ", "LABORATUVAR"]): put(t, 0, 512 + k * 256, 2048, 256, 210)
a = np.array(im); rgba = np.dstack([np.full_like(a, 255)] * 3 + [a]); Image.fromarray(rgba).save(OUT / "yazi_renk.png"); rgba.tofile(RAW / "yazi_renk.raw"); print("yazı")
