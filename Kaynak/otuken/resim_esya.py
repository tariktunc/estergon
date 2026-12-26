"""Sokak eşyasının resimleri: elde boyanmış dükkân tabelaları, püskürtme bölge harfleri, hurma ağacının dokusu, güneşte ağarmış tahta.
    python -X utf8 -I resim_esya.py <doku klasörü> <Varliklar/doku/ahsap_renk.jpg>
Tabelalarda üstte Türkçe, altta aynı sözcük Göktürk harfleriyle (sağdan sola; söz içindeki a/e yazılmaz)."""
import math, pathlib, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

out = pathlib.Path(sys.argv[1])
rng = np.random.default_rng(21)
FONTS = "C:/Windows/Fonts/"
K = 2  # Üst örnekleme


def noise(w, h, *scales):
    """0-1 arası bulutsu gürültü: (boy, pay) çiftleri."""
    total = np.zeros((h, w))
    for s, k in scales:
        sx, sy = s if isinstance(s, tuple) else (s, s)
        small = Image.fromarray((rng.random((max(2, h // sy + 2), max(2, w // sx + 2))) * 255).astype("uint8"))
        total += np.asarray(small.resize((w, h), Image.BICUBIC), float) / 255 * k
    return total / sum(k for _, k in scales)


def rust(w, h):
    n = noise(w, h, (40, 0.4), (12, 0.35), (4, 0.25))[:, :, None]
    return np.array([58, 40, 32]) * (1 - n) + np.array([136, 88, 58]) * n


# ---------------------------------------------------------------- Tabelalar
W, H = 1024, 256
SIGNS = [  # Türkçe, Göktürk harfleriyle, zemin, yazı, gölge, yazı tipi, resim
    ("DEMİRCİ", "𐰓𐰢𐰃𐰼𐰲𐰃", (196, 178, 140), (52, 44, 42), (150, 62, 36), "impact.ttf", "örs"),
    ("ÇÖREKÇİ", "𐰲𐰇𐰼𐰚𐰲𐰃", (166, 50, 34), (240, 214, 150), (70, 20, 16), "ariblk.ttf", "çörek"),
    ("KUMAŞÇI", "𐰸𐰆𐰢𐱁𐰲𐰃", (30, 92, 104), (238, 226, 196), (14, 46, 56), "trebucbd.ttf", "top"),
    ("ÇAY OCAĞI", "𐰲𐰖:𐰆𐰲𐰍𐰃", (212, 196, 158), (150, 36, 26), (60, 66, 50), "framd.ttf", "çay"),
    ("NALBANT", "𐰣𐰞𐰉𐰦", (44, 84, 58), (234, 208, 128), (18, 40, 28), "impact.ttf", "nal"),
    ("KÖMÜRCÜ", "𐰜𐰇𐰢𐰇𐰼𐰲𐰇", (222, 212, 186), (36, 36, 38), (150, 140, 118), "ariblk.ttf", "çuval"),
    ("BAKIRCI", "𐰉𐰶𐰃𐰺𐰲𐰃", (36, 62, 112), (226, 150, 84), (16, 26, 54), "framd.ttf", "güğüm"),
    ("BOZKURT HANI", "𐰉𐰆𐰔𐰸𐰆𐰺𐱃:𐰴𐰣𐰃", (30, 84, 110), (236, 224, 190), (12, 36, 50), "impact.ttf", "kurt"),
]


def picture(kind, size, ink, back):
    """Tabelanın iki başındaki basit resim."""
    im = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(im)
    u = size / 100
    P = lambda *a: [(x * u, y * u) for x, y in zip(a[::2], a[1::2])]
    B = lambda *a: [v * u for v in a]
    if kind == "örs":
        d.polygon(P(4, 34, 34, 34, 34, 28, 92, 28, 92, 46, 66, 50, 62, 66, 76, 74, 76, 84, 28, 84, 28, 74, 42, 66, 38, 50, 18, 46), fill=255)
        d.polygon(P(48, 20, 78, 4, 84, 14, 54, 26), fill=255)
    elif kind == "çörek":
        d.ellipse(B(8, 10, 92, 92), fill=255)
        d.ellipse(B(36, 38, 64, 64), fill=0)
        for a in range(0, 360, 24):
            x, y = 50 + 28 * math.cos(math.radians(a)), 51 + 27 * math.sin(math.radians(a))
            d.ellipse(B(x - 3, y - 2, x + 3, y + 2), fill=0)
    elif kind == "top":
        for i, y in enumerate((62, 40, 18)):
            d.rounded_rectangle(B(10 + 6 * i, y, 84 - 4 * i, y + 18), 9 * u, fill=255)
            d.ellipse(B(74 - 4 * i, y + 4, 84 - 4 * i, y + 14), fill=0)
        d.polygon(P(12, 78, 52, 78, 58, 94, 6, 94), fill=255)
    elif kind == "çay":
        d.polygon(P(32, 22, 68, 22, 62, 46, 68, 66, 62, 80, 38, 80, 32, 66, 38, 46), fill=255)
        d.ellipse(B(16, 80, 84, 92), fill=255)
        for x in (42, 56): d.line(P(x, 17, x + 5, 12, x - 1, 7, x + 4, 1), fill=255, width=int(3 * u))
        d.line(P(36, 32, 64, 32), fill=0, width=int(3 * u))
    elif kind == "nal":
        d.arc(B(14, 6, 86, 86), 110, 70, fill=255, width=int(17 * u))
        for s in (-1, 1): d.polygon(P(50 + s * 14, 74, 50 + s * 34, 74, 50 + s * 28, 94, 50 + s * 12, 94), fill=255)
        for a in (150, 185, 225, 270, 315, 355, 30):
            x, y = 50 + 27.5 * math.cos(math.radians(a)), 46 + 31.5 * math.sin(math.radians(a))
            d.ellipse(B(x - 3, y - 3, x + 3, y + 3), fill=0)
    elif kind == "çuval":
        d.polygon(P(26, 34, 40, 24, 62, 24, 74, 34, 88, 70, 82, 92, 18, 92, 12, 70), fill=255)
        d.polygon(P(38, 6, 64, 6, 58, 20, 42, 20), fill=255)
        for x, y, r in ((36, 62, 8), (54, 54, 9), (64, 72, 8), (44, 78, 7)): d.polygon(P(x - r, y, x - r * .3, y - r, x + r, y - r * .4, x + r * .6, y + r * .8, x - r * .5, y + r * .7), fill=0)
    elif kind == "güğüm":
        d.polygon(P(38, 10, 62, 10, 58, 30, 76, 54, 78, 76, 66, 92, 34, 92, 22, 76, 24, 54, 42, 30), fill=255)
        d.arc(B(52, 14, 94, 66), 250, 80, fill=255, width=int(6 * u))
        d.polygon(P(38, 10, 24, 4, 26, 12, 40, 20), fill=255)
        d.line(P(25, 56, 75, 56), fill=0, width=int(4 * u))
    elif kind == "kurt":  # Yandan kurt başı
        d.polygon(P(6, 60, 28, 44, 36, 28, 38, 6, 52, 24, 62, 4, 70, 30, 84, 48, 96, 94, 72, 82, 60, 94, 50, 78, 34, 76, 40, 70, 14, 70), fill=255)
        d.polygon(P(38, 42, 50, 38, 46, 46), fill=0)
    return im


def sign(turkish, runes, ground, ink, shade, face, kind, index):
    w, h = W * K, H * K
    im = Image.new("RGB", (w, h), ground)
    d = ImageDraw.Draw(im)
    a = np.asarray(im, float) * (0.94 + 0.1 * noise(w, h, ((500, 8), 0.6), ((90, 4), 0.4)))[:, :, None]  # Fırça izleri
    im = Image.fromarray(np.clip(a, 0, 255).astype("uint8"))
    d = ImageDraw.Draw(im)
    if index % 3 == 0: d.rounded_rectangle((26, 26, w - 26, h - 26), 30, outline=ink, width=9)
    elif index % 3 == 1:
        d.rectangle((20, 20, w - 20, h - 20), outline=ink, width=12)
        d.rectangle((42, 42, w - 42, h - 42), outline=shade, width=5)
    else:
        d.rectangle((0, 0, w, 34), fill=ink); d.rectangle((0, h - 34, w, h), fill=ink)
        d.rectangle((0, 42, w, 50), fill=shade); d.rectangle((0, h - 50, w, h - 42), fill=shade)
    # Resimler iki başta
    size = 300
    left = 62
    for x, flip in ((left, False), (w - left - size, True)):
        p = picture(kind, size, ink, ground)
        if flip: p = p.transpose(Image.FLIP_LEFT_RIGHT)
        im.paste(Image.new("RGB", p.size, shade), (x + 7, (h - size) // 2 + 7), p)
        im.paste(Image.new("RGB", p.size, ink), (x, (h - size) // 2), p)
    room = w - 2 * (left + size + 34)

    def write(text, name, tall, top, fill, drop, wobble, wide):
        """Harf harf boyar: her harf biraz oynak."""
        f = ImageFont.truetype(FONTS + name, 400, layout_engine=ImageFont.Layout.BASIC)
        glyphs = []
        for c in text:
            if c == " ": glyphs.append(None); continue
            box = f.getbbox(c, stroke_width=4 if "seguihis" in name else 0)
            g = Image.new("L", (box[2] - box[0] + 24, 640), 0)
            ImageDraw.Draw(g).text((12 - box[0], 60), c, font=f, fill=255, stroke_width=4 if "seguihis" in name else 0)
            glyphs.append(g)
        rows = [np.nonzero(np.asarray(g).max(1))[0] for g in glyphs if g]
        y0, y1 = min(r[0] for r in rows), max(r[-1] for r in rows)
        gap, blank = 14, 120
        length = sum(blank if g is None else g.width - 24 + gap for g in glyphs)
        k = tall / (y1 - y0)
        kx = min(k * wide, room / length)
        x = (w - length * kx) / 2
        for g in glyphs:
            if g is None: x += blank * kx; continue
            g2 = g.crop((0, y0 - 12, g.width, y1 + 12)).resize((max(1, int(g.width * kx)), int((y1 - y0 + 24) * k * rng.uniform(1 - wobble, 1 + wobble))), Image.LANCZOS)
            g2 = g2.rotate(rng.uniform(-1, 1) * wobble * 28, expand=True, resample=Image.BICUBIC)
            at = (int(x - 12 * kx), int(top - 12 * k + rng.uniform(-1, 1) * wobble * tall * 0.4))
            if drop: im.paste(Image.new("RGB", g2.size, shade), (at[0] + drop, at[1] + drop), g2)
            im.paste(Image.new("RGB", g2.size, fill), at, g2)
            x += (g.width - 24 + gap) * kx

    write(turkish, face, 224, 66, ink, 10, 0.035, 1.3)
    write(runes[::-1], "seguihis.ttf", 108, 334, ink, 0, 0.03, 1.3)

    # Eskime: güneş ağartması, dökülen boya, pas ve toz
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(1.2)), float)
    y, x = np.mgrid[0:h, 0:w]
    big, mid, fine = noise(w, h, (420, 0.6), (150, 0.4)), noise(w, h, (60, 0.5), (22, 0.5)), noise(w, h, (10, 0.5), (4, 0.5))
    grey = a.mean(2, keepdims=True)
    sun = (0.2 + 0.3 * big)[:, :, None]
    a = a * (1 - sun) + (grey * 0.45 + np.array([206, 192, 160]) * 0.55) * sun
    edge = np.minimum(np.minimum(x, w - 1 - x), np.minimum(y, h - 1 - y)) / 60
    patch = noise(w, h, (300, 0.7), (130, 0.3))
    worn = mid * 0.55 + fine * 0.45 + 0.17 * np.exp(-edge * 1.6) + 0.42 * (patch - 0.62)
    scratch = noise(w, h, ((240, 3), 0.5), ((90, 2), 0.5))
    chip = np.clip((worn - 0.655) * 24, 0, 1)[:, :, None]
    lip = np.clip((worn - 0.635) * 30, 0, 1)[:, :, None] * (1 - chip)
    a = a * (1 - 0.35 * lip) + np.array([214, 200, 170]) * 0.35 * lip
    under = rust(w, h)
    a = a * (1 - chip) + under * chip
    a = a * (1 - 0.3 * np.clip((scratch - 0.72) * 10, 0, 1))[:, :, None] + np.array([190, 176, 146]) * 0.3 * np.clip((scratch - 0.72) * 10, 0, 1)[:, :, None]
    # Vida başları ve onlardan aşağı akan pas
    flow = np.zeros((h, w))
    spots = [(rng.uniform(0.02, 0.98) * w, rng.uniform(0, 0.12) * h, rng.uniform(0.3, 0.9)) for _ in range(11)]
    screws = [(22, 22), (w - 22, 22), (22, h - 22), (w - 22, h - 22), (w // 2, 16), (w // 2, h - 16)]
    for sx, sy, k in spots + [(px, py, 1.0) for px, py in screws]:
        wide = rng.uniform(4, 13) * (1 + 0.4 * noise(1, h, (30, 1))[:, 0])
        shift = (noise(1, h, (70, 1))[:, 0] - 0.5) * 14
        fall = np.clip((y[:, 0] - sy) / 8, 0, 1) * np.exp(-np.clip(y[:, 0] - sy, 0, None) / (rng.uniform(60, 260) * k))
        flow = np.maximum(flow, np.exp(-((x - sx - shift[:, None]) / wide[:, None]) ** 2) * fall[:, None] * k)
    flow = np.clip(flow * (0.45 + 0.75 * mid), 0, 0.8)[:, :, None]
    a = a * (1 - flow) + (a * 0.35 + np.array([116, 60, 32]) * 0.65) * flow
    for px, py in screws:
        r = np.hypot(x - px, y - py)
        a[r < 9] = (96, 74, 58)
        a[(r < 6) & (y < py)] = (150, 132, 112)
    dust = (0.10 + 0.22 * np.clip(y / h - 0.55, 0, 1) + 0.12 * big)[:, :, None]
    a = a * (1 - dust) + np.array([188, 164, 124]) * dust
    a *= (0.93 + 0.12 * fine)[:, :, None]
    a[edge < 0.06] *= 0.6
    return Image.fromarray(np.clip(a, 0, 255).astype("uint8")).resize((W, H), Image.LANCZOS)


# ---------------------------------------------------------------- Şablonla püskürtülmüş harfler
def spray(kind):
    """Beyaz boya; rengi Decal'in modulate değeri verir."""
    s = 1024
    im = Image.new("L", (s, s), 0)
    d = ImageDraw.Draw(im)
    if kind == "ok":  # Sağa bakan ok
        d.polygon([(110, 420), (560, 420), (560, 270), (914, 512), (560, 754), (560, 604), (110, 604)], fill=255)
        d.rectangle((300, 380, 340, 644), fill=0)  # Şablonun köprüsü
    else:
        f = ImageFont.truetype(FONTS + "ariblk.ttf", 900)
        box = f.getbbox(kind)
        g = Image.new("L", (box[2] - box[0], box[3] - box[1]), 0)
        ImageDraw.Draw(g).text((-box[0], -box[1]), kind, font=f, fill=255)
        g = g.resize((700, 780), Image.LANCZOS)
        im.paste(g, (162, 122), g)
        bridge = {"A": [(490, 122, 534, 500), (490, 690, 534, 902)], "B": [(420, 122, 462, 902)], "C": [(490, 122, 534, 420), (490, 610, 534, 902)]}[kind]
        for b in bridge: d.rectangle(b, fill=0)
    y, x = np.mgrid[0:s, 0:s]
    hard = np.asarray(im.filter(ImageFilter.GaussianBlur(2.5)), float) / 255
    soft = np.asarray(im.filter(ImageFilter.GaussianBlur(26)), float) / 255
    cloud, grit = noise(s, s, (170, 0.6), (60, 0.4)), noise(s, s, (7, 0.6), (3, 0.4))
    a = hard * np.clip(0.62 + 0.75 * cloud, 0, 1)
    a = np.maximum(a, soft * 0.16 * (grit > 0.42))  # Şablondan taşan toz boya
    speck = (rng.random((s, s)) < 0.004 * soft / max(soft.max(), 0.01)).astype(float)
    speck = np.asarray(Image.fromarray((speck * 255).astype("uint8")).filter(ImageFilter.MaxFilter(5)), float) / 255
    a = np.maximum(a, speck * 0.7)
    worn = cloud * 0.35 + grit * 0.4 + noise(s, s, (26, 1)) * 0.25
    a *= np.clip((0.635 - worn) * 11, 0, 1)
    for _ in range(4 if kind != "ok" else 2):  # Akan damlalar
        columns = np.nonzero(hard[600:900].max(0) > 0.9)[0]
        px = int(rng.choice(columns))
        py = int(np.nonzero(hard[:, px] > 0.9)[0][-1])
        long = int(rng.uniform(30, 90))
        r = 5 * np.exp(-np.clip(y - py, 0, None) / (long * 1.6))
        a = np.maximum(a, ((np.abs(x - px) < r) & (y > py - 10) & (y < py + long)) * 0.75)
    tone = 0.84 + 0.16 * cloud
    rgba = np.dstack([tone, tone, tone, np.clip(a, 0, 0.94)])
    return Image.fromarray((rgba * 255).astype("uint8"), "RGBA").resize((512, 512), Image.LANCZOS)


# ---------------------------------------------------------------- Hurma: solda gövde (düşeyde döşenir), sağda yaprak
def tile_noise(w, h, freqs):
    """Düşeyde ve yatayda dikişsiz gürültü."""
    f = np.fft.fft2(rng.normal(size=(h, w)))
    fy, fx = np.fft.fftfreq(h)[:, None] * h, np.fft.fftfreq(w)[None] * w
    total = np.zeros((h, w))
    for (cx, cy), k in freqs:
        n = np.real(np.fft.ifft2(f * np.exp(-((fx / cx) ** 2 + (fy / cy) ** 2))))
        total += n / n.std() * k
    return total


def palm():
    w, h = 512, 1024
    y, x = np.mgrid[0:h, 0:w]
    across, down = 8, 14  # Budanmış yaprak dipleri: baklava dizisi
    cy = y / h * down
    row = np.floor(cy)
    best = np.zeros((h, w)); ident = np.zeros((h, w))
    wob = tile_noise(w, h, [((6, 10), 1.0)]) * 0.05
    for dr in (0, 1, 2):  # Üstteki dip alttakinin üstüne biner
        r = row - dr
        cx = x / w * across + 0.5 * (r % 2) + wob
        c = np.floor(cx)
        u, v = (cx - c - 0.5) * 2, (cy - r) / 1.9
        inside = 1 - np.abs(u) ** 1.7 - np.abs(v - 0.42) ** 2 * 3.0
        lift = np.where((inside > 0) & (v < 1), 0.35 + 0.65 * v + 0.25 * inside, 0)
        take = lift > best
        best = np.where(take, lift, best); ident = np.where(take, (r % down) * 31 + (c % across) * 7, ident)
    fibre = tile_noise(w, h, [((120, 14), 0.6), ((200, 60), 0.4)])
    cloud = tile_noise(w, h, [((5, 5), 1.0)])
    best, ident = best[::-1], ident[::-1]  # Diplerin ucu yukarı bakar, alttaki üsttekinin dibini örter
    height = best * 34 + fibre * 1.6
    pick = np.random.default_rng(3).random(1000)[(ident % 1000).astype(int)]
    base = np.array([124, 104, 82])[None, None] * (0.32 + 0.72 * best + 0.09 * fibre + 0.05 * cloud + 0.22 * (pick - 0.5))[:, :, None]
    base += np.clip(best - 0.9, 0, 1)[:, :, None] * np.array([60, 46, 28])
    leaf_n = tile_noise(w, h, [((90, 3), 0.7), ((30, 6), 0.3)])
    leaf = np.array([222, 224, 200])[None, None] * (0.86 + 0.09 * leaf_n)[:, :, None]
    color = np.concatenate([base, leaf], 1)
    tall = np.concatenate([height, leaf_n * 0.8], 1)
    gy = (np.roll(tall, -1, 0) - np.roll(tall, 1, 0)) / 2
    gx = np.zeros_like(tall)
    for a, b in ((0, w), (w, 2 * w)): gx[:, a:b] = (np.roll(tall[:, a:b], -1, 1) - np.roll(tall[:, a:b], 1, 1)) / 2
    n = np.dstack([-gx * 0.6, gy * 0.6, np.ones_like(tall)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(np.clip(color, 0, 255).astype("uint8")).save(out / "hurma_renk.jpg", quality=90)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype("uint8")).save(out / "hurma_normal.jpg", quality=92, subsampling=0)


sheet = Image.new("RGB", (W * 2, H * 4))
for i, s in enumerate(SIGNS): sheet.paste(sign(*s, i), (i % 2 * W, i // 2 * H))
sheet.save(out / "tabela_renk.jpg", quality=91)
strip = Image.new("RGBA", (2048, 512))
for i, (kind, name) in enumerate((("A", "a"), ("B", "b"), ("C", "c"), ("ok", "ok"))):
    p = spray(kind)
    p.save(out / f"isaret_{name}.png")
    strip.paste(p, (i * 512, 0))
strip.save(out / "isaret.png")
palm()
# Kasa ve palet tahtası: haritanın ahşabı, rengi güneşte uçmuş
wood = np.asarray(Image.open(sys.argv[2]).convert("RGB").resize((1024, 1024), Image.LANCZOS), float)
grey = wood.mean(2, keepdims=True)
wood = grey * 0.72 + wood * 0.28
wood = (wood - wood.mean()) * 0.85 + 128
Image.fromarray(np.clip(wood * [1.06, 0.99, 0.89], 0, 255).astype("uint8")).save(out / "tahta_renk.jpg", quality=89)
