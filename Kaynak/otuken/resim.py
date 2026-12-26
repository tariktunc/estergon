"""Kilim desenleri (2 × 2'lik tek resim) ve Orhun yazıtı dikilitaşının oyma dokusu.
    python -X utf8 -I resim.py <doku klasörü>
Yazıt: Kül Tigin yazıtının doğu yüzünün ilk satırları (8. yüzyıl)."""
import pathlib, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

out = pathlib.Path(sys.argv[1])
rng = np.random.default_rng(8)


def normal(height, strength):
    gy, gx = np.gradient(height)
    n = np.dstack([-gx * strength, gy * strength, np.ones_like(height)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).astype("uint8"))


def kilim(ground, field, line, light, dark, kind):
    w, h = 56, 88
    y, x = np.mgrid[0:h, 0:w]
    ax, ay = np.abs(x - (w - 1) / 2), np.abs(y - (h - 1) / 2)
    a = np.zeros((h, w, 3)); a[:] = field
    step = (ax // 2 + ((ay + 11 * kind) % 22 if kind != 2 else ay * 0.6) // 2).astype(int)
    for k, c in ((14, ground), (11, line), (9, dark), (7, light), (4, ground), (2, line)):
        a[step % (18 if kind else 16) < k] = c
    if kind == 1: a[(ax // 3 + ay // 3) % 6 == 0] = light
    hook = ((ax // 2 + ay // 2) % 11 == 3) & ((ay // 2) % 3 != 1)
    a[hook] = dark
    edge = np.minimum(np.minimum(x, w - 1 - x), np.minimum(y, h - 1 - y))
    a[edge < 9] = ground
    a[(edge < 9) & (((x // 2 + y // 2) % 5 == 0) | ((x // 2 - y // 2) % 5 == 0))] = light
    a[(edge == 8) | (edge == 2)] = dark
    a[edge < 2] = line
    a = a.repeat(9, 0).repeat(9, 1)
    a *= 0.86 + 0.14 * np.sin(np.arange(a.shape[0]) * 2.1)[:, None, None]
    a *= rng.normal(1, 0.06, a.shape[:2])[:, :, None]
    fade = Image.fromarray((rng.random((9, 6)) * 255).astype("uint8")).resize((a.shape[1], a.shape[0]), Image.BICUBIC)
    a *= (0.72 + 0.36 * np.asarray(fade, float) / 255)[:, :, None]
    return Image.fromarray(np.clip(a, 0, 255).astype("uint8")).resize((512, 1024), Image.LANCZOS)


red, blue, cream, black, teal, ochre, brown = (124, 28, 22), (26, 44, 78), (196, 172, 130), (34, 24, 20), (30, 92, 92), (172, 112, 38), (84, 48, 30)
sheet = Image.new("RGB", (2048, 1024))
for i, colors in enumerate([(red, blue, ochre, cream, black, 0), (blue, red, cream, ochre, black, 1), (teal, brown, cream, ochre, black, 2), (brown, red, teal, cream, black, 0)]):
    sheet.paste(kilim(*colors), (i * 512, 0))
sheet.save(out / "kilim_renk.jpg", quality=90)

# ---- Dikilitaş
W, H = 768, 1920
LINES = ["𐰇𐰔𐰀:𐰚𐰇𐰚:𐱅𐰭𐰼𐰃:𐰽𐰺𐰀:𐰖𐰍𐰕:𐰘𐰼:𐰶𐰃𐰞𐰦𐰸𐰑𐰀", "𐰚𐰃𐰤:𐰺𐰀:𐰚𐰃𐰾𐰃:𐰆𐰍𐰞𐰃:𐰶𐰃𐰞𐰣𐰢𐰾:𐰚𐰃𐰾𐰃", "𐰆𐰍𐰞𐰃𐰦𐰀:𐰇𐰔𐰀:𐰲𐰇𐰢𐰯𐰀𐰢:𐰉𐰆𐰢𐰣:𐰴𐰍𐰣", "𐰃𐰾𐱅𐰢𐰃:𐰴𐰍𐰣:𐰆𐰞𐰺𐰢𐰾:𐰆𐰞𐰺𐰯𐰣:𐱅𐰇𐰼𐰜", "𐰉𐰆𐰑𐰣𐰭:𐰃𐰠𐰃𐰤:𐱅𐰇𐰼𐰇𐰾𐰃𐰤:𐱃𐰆𐱃𐰀:𐰋𐰃𐰼𐰢𐰾"]
font = ImageFont.truetype("C:/Windows/Fonts/seguihis.ttf", 104)
text = Image.new("L", (H, W), 0)
draw = ImageDraw.Draw(text)
for i, line in enumerate(LINES):
    shown = line[::-1]  # Sağdan sola
    wide = draw.textlength(shown, font=font)
    strip = Image.new("L", (int(wide) + 20, 150), 0)
    ImageDraw.Draw(strip).text((10, 10), shown, font=font, fill=255, stroke_width=1, stroke_fill=255)
    text.paste(strip.resize((H - 340, 124), Image.LANCZOS), (150, 60 + i * 130))
text = np.asarray(text.rotate(90, expand=True), float) / 255  # Satırlar taşta yukarıdan aşağı iner
noise = sum(np.asarray(Image.fromarray((rng.random((H // s + 2, W // s + 2)) * 255).astype("uint8")).resize((W, H), Image.BICUBIC), float) / 255 * k for s, k in ((160, 0.4), (40, 0.3), (9, 0.2), (3, 0.1)))
text = np.asarray(Image.fromarray((text * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(1.6)), float) / 255 * np.clip((noise - 0.28) * 6, 0, 1)
height = noise * 9 - text * 11
stone = np.array([150, 138, 120])[None, None] * (0.62 + 0.7 * noise)[:, :, None] * (1 - 0.62 * text)[:, :, None]
stone += (np.clip(noise - 0.62, 0, 1) * 160)[:, :, None] * np.array([0.6, 0.55, 0.3])
Image.fromarray(np.clip(stone, 0, 255).astype("uint8")).save(out / "yazit_renk.jpg", quality=92)
normal(height, 0.55).save(out / "yazit_normal.jpg", quality=94, subsampling=0)
