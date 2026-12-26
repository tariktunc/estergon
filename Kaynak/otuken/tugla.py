"""tugla.gd'nin çizdiği ham resmi döşenebilir yapar: iri ton farkını alır, kenarları kaydırıp karıştırır.
    python -X utf8 -I tugla.py <çalışma klasörü> <doku klasörü>"""
import pathlib, sys
import numpy as np
from PIL import Image, ImageFilter

work, out = map(pathlib.Path, sys.argv[1:3])


def tile(a, band=150):
    """Sağ ve alt kenarı, resmin öbür ucuna yumuşak geçişle bağlar."""
    for axis in (0, 1):
        a = np.moveaxis(a, axis, 0)
        n = len(a) - band
        w = np.linspace(0, 1, band).reshape(-1, *[1] * (a.ndim - 1))
        w = w * w * (3 - 2 * w)
        head = a[:band] * w + a[n:] * (1 - w)
        a = np.moveaxis(np.concatenate([head, a[band:n]]), 0, axis)
    return a


color = Image.open(work / "tugla_renk.png").convert("RGB")
a = np.asarray(color, float) / 255
low = np.asarray(color.filter(ImageFilter.GaussianBlur(110)), float) / 255
a = np.clip(a * (low.mean((0, 1)) / np.maximum(low, 0.02)) ** 0.85, 0, 1)
n = np.asarray(Image.open(work / "tugla_normal.png").convert("RGB"), float) / 255 * 2 - 1
n = tile(n); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray((tile(a) * 255).astype("uint8")).resize((1024, 1024), Image.LANCZOS).save(out / "tugla_tarama_renk.jpg", quality=92)
Image.fromarray(((n * 0.5 + 0.5) * 255).astype("uint8")).resize((1024, 1024), Image.LANCZOS).save(out / "tugla_tarama_normal.jpg", quality=94, subsampling=0)
print(a.mean((0, 1)))
