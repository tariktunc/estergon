"""Pozlu asker ağlarını pencere açmadan çizer ve kasabanın renkleriyle farkını ölçer.
Önce: Godot --headless --path . -- --test=durus --klasor=KLASOR   (KLASOR/*.ag yazar)
Işık, oyundaki güneş, gök ışığı ve ton eşlemenin (TownLight.cs) yaklaşığıdır; oyunun kendi görüntüsü değildir.
Gerekenler: numpy, opencv-python-headless.
"""
import struct

import cv2
import numpy as np

SUN = np.array([-0.306, 0.695, 0.651])            # Güneşe doğru (askerin yüzü -Z)
SUN_COLOR = np.array([1.0, 0.730, 0.468]) * 4.3   # ffdeb6, doğrusal
SKY, GROUND = np.array([0.76, 0.74, 0.76]) * 2.4, np.array([0.74, 0.54, 0.35]) * 3.4   # Oyunun eski ekran görüntülerindeki askere göre ayarlandı


class Figure:
    """Oyunun yazdığı pozlu ağ: asker (konum, normal, doku yeri, üçgen) ve silahı."""

    def __init__(self, path):
        data, at = open(path, "rb").read(), 8
        count, faces = struct.unpack("<2i", data[:8])

        def take(n, kind, width):
            nonlocal at
            out = np.frombuffer(data, kind, n * width, at).reshape(n, width)
            at += n * width * 4
            return out

        self.p, self.n, self.uv = take(count, "<f4", 3), take(count, "<f4", 3), take(count, "<f4", 2)
        self.faces, self.bind = take(faces, "<i4", 3), take(count, "<f4", 3)
        gun, gun_faces = struct.unpack("<2i", data[at:at + 8])
        at += 8
        self.gun, self.gun_faces = take(gun, "<f4", 3), take(gun_faces, "<i4", 3)


def linear(c):
    c = np.asarray(c, np.float32) / 255
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def screen(c):
    """AgX benzeri ton eşleme, karşıtlık ve doygunluk; 0-255 sRGB döner."""
    inset = np.array([[0.5449, 0.3738, 0.0814], [0.1404, 0.7541, 0.1054], [0.0888, 0.1789, 0.7322]])
    outset = np.array([[1.9646, -0.8559, -0.1089], [-0.2993, 1.3265, -0.0271], [-0.1644, -0.2382, 1.4027]])
    low, high = -12.47393, 4.026069
    x = np.clip((np.log2(np.maximum(c * 1.02 @ inset.T, 1e-10)) - low) / (high - low), 0, 1)
    x = 0.021 * x + 4.0111 * x ** 2 - 25.682 * x ** 3 + 70.359 * x ** 4 - 74.778 * x ** 5 + 27.069 * x ** 6
    s = np.clip(np.maximum(x, 0) @ outset.T, 0, 1)    # Bu ton eşlemenin çıktısı zaten ekran değeridir.
    s = 0.5 + (s - 0.5) * 1.18
    gray = s.mean(-1, keepdims=True)
    return np.clip(gray + (s - gray) * 1.08, 0, 1) * 255


def rasterize(xy, depth, faces, height, width):
    """Her ekran noktasında görünen üçgen ve ağırlıkları. Üçgenler boylarına göre öbek öbek çizilir."""
    z, face, bary = np.full(height * width, np.inf), np.full(height * width, -1), np.zeros((height * width, 2), np.float32)
    a, b, c = (xy[faces[:, k]] for k in range(3))
    d = depth[faces]
    area = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (c[:, 0] - a[:, 0])
    low = np.floor(np.minimum(np.minimum(a, b), c)).astype(int)
    size = (np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) - low).max(1) + 1
    good = np.abs(area) > 1e-9
    for step in (2, 3, 4, 6, 8, 12, 18, 28, 48, 90, 180, 400):
        pick = np.nonzero(good & (size <= step))[0]
        good[pick] = False
        gy, gx = (g.ravel() for g in np.mgrid[:step, :step])
        for part in np.array_split(pick, max(1, len(pick) * step * step // 3_000_000)):
            if len(part) == 0:
                continue
            x, y = low[part, 0, None] + gx, low[part, 1, None] + gy
            dx, dy, ar = x - a[part, 0, None], y - a[part, 1, None], area[part, None]
            wb = (dx * (c[part, 1] - a[part, 1])[:, None] - dy * (c[part, 0] - a[part, 0])[:, None]) / ar
            wc = ((b[part, 0] - a[part, 0])[:, None] * dy - (b[part, 1] - a[part, 1])[:, None] * dx) / ar
            inside = (wb >= -1e-4) & (wc >= -1e-4) & (wb + wc <= 1.0001) & (x >= 0) & (y >= 0) & (x < width) & (y < height)
            row, col = np.nonzero(inside)
            wb, wc, at = wb[row, col], wc[row, col], (y[row, col] * width + x[row, col])
            if len(at) == 0:
                continue
            tri = part[row]
            deep = d[tri, 0] * (1 - wb - wc) + d[tri, 1] * wb + d[tri, 2] * wc
            order = np.lexsort((deep, at))
            at, deep, tri, wb, wc = at[order], deep[order], tri[order], wb[order], wc[order]
            first = np.r_[True, at[1:] != at[:-1]]
            at, deep, tri, wb, wc = at[first], deep[first], tri[first], wb[first], wc[first]
            win = deep < z[at]
            at = at[win]
            z[at], face[at], bary[at, 0], bary[at, 1] = deep[win], tri[win], wb[win], wc[win]
    return z.reshape(height, width), face.reshape(height, width), bary.reshape(height, width, 2)


def look(eye, target, fov, size):
    """Kamera: dünyadaki noktayı ekran noktasına ve uzaklığa çevirir."""
    eye, target = np.array(eye, float), np.array(target, float)
    f = target - eye
    f /= np.linalg.norm(f)
    r = np.cross(f, (0, 1, 0))
    r /= np.linalg.norm(r)
    u, k = np.cross(r, f), size[0] / 2 / np.tan(np.radians(fov) / 2)
    return lambda p: (np.stack([size[1] / 2 + (p - eye) @ r / ((p - eye) @ f) * k, size[0] / 2 - (p - eye) @ u / ((p - eye) @ f) * k], 1), (p - eye) @ f)


def sample(image, uv):
    """Dokunun uv noktalarındaki rengi; uzaktan bakınca kırpışmasın diye doku önce ekrandaki yoğunluğa küçültülmüş olmalıdır."""
    h, w = image.shape[:2]
    x, y = np.clip(uv[:, 0] * w - 0.5, 0, w - 1.001), np.clip(uv[:, 1] * h - 0.5, 0, h - 1.001)
    i, j = x.astype(int), y.astype(int)
    tx, ty = (x - i)[:, None], (y - j)[:, None]
    return (image[j, i] * (1 - tx) + image[j, i + 1] * tx) * (1 - ty) + (image[j + 1, i] * (1 - tx) + image[j + 1, i + 1] * tx) * ty


def draw(figure, texture, camera, size, orm=None, back=None, lift=0.16, shade=False, gun=True, plain=None):
    """Askeri çizer; (resim, asker maskesi). shade: bina gölgesinde. plain: doku yerine tek renk (ağın biçimi görünsün)."""
    points = np.concatenate([figure.p, figure.gun]) if gun else figure.p
    faces = np.concatenate([figure.faces, figure.gun_faces + len(figure.p)]) if gun else figure.faces
    xy, depth = camera(points)
    _, face, bary = rasterize(xy, depth, faces, *size)
    seen = face >= 0
    tri, w = faces[face[seen]], np.concatenate([1 - bary[seen].sum(1, keepdims=True), bary[seen]], 1)
    place = (points[tri] * w[..., None]).sum(1)
    body = face[seen] < len(figure.faces)
    flat = np.cross(points[tri[:, 1]] - points[tri[:, 0]], points[tri[:, 2]] - points[tri[:, 0]])
    normal = flat / np.maximum(np.linalg.norm(flat, axis=1, keepdims=True), 1e-12)
    albedo = np.tile(linear((44, 44, 46)), (len(place), 1))
    corners = tri[body]
    normal[body] = (figure.n[corners] * w[body][..., None]).sum(1)
    normal /= np.maximum(np.linalg.norm(normal, axis=1, keepdims=True), 1e-9)
    uv = (figure.uv[corners] * w[body][..., None]).sum(1)
    closed = np.ones(len(place))
    if plain is not None:
        albedo[body] = linear(plain)
    else:
        albedo[body] = linear(sample(texture, uv)[:, ::-1])
        if orm is not None:
            closed[body] = sample(orm, uv)[:, 2] / 255
    # Askerin kendi gölgesi: güneşten bakıp en yakın yüzeyi bulur.
    side = np.cross(SUN, (0, 1, 0))
    side /= np.linalg.norm(side)
    up, middle = np.cross(side, SUN), points.mean(0)
    flatten = lambda p: (np.stack([(p - middle) @ side, (p - middle) @ up], 1) * 220 + 300, -(p - middle) @ SUN)
    shadow, _, _ = rasterize(*flatten(points), faces, 600, 600)
    at, far = flatten(place + normal * 0.012)
    at = np.clip(at.round().astype(int), 0, 599)
    lit = (far < cv2.erode(np.where(np.isinf(shadow), 99, shadow).astype(np.float32), np.ones((1, 1)))[at[:, 1], at[:, 0]] + 0.02) * (0.0 if shade else 1.0)
    sun = SUN_COLOR * (np.clip(normal @ SUN, 0, 1) * lit)[:, None]
    ambient = (SKY * (0.5 + 0.5 * normal[:, [1]]) + GROUND * (0.5 - 0.5 * normal[:, [1]])) * closed[:, None]
    rims = sum(np.array([0.74, 0.79, 0.87]) * 0.7 * np.clip(normal @ d, 0, 1)[:, None] for d in (np.array([0.85, 0.47, 0.23]), np.array([-0.85, 0.47, -0.23])))
    light = albedo * (sun + ambient + rims) + np.where(body[:, None], albedo * lift, 0)
    image = np.full((*size, 3), 90, np.float32) if back is None else back.astype(np.float32).copy()
    image[seen] = screen(light)[:, ::-1]
    mask = np.zeros(size, bool)
    mask[seen] = body
    return image.astype(np.uint8), mask


def lab(bgr):
    """0-255 BGR renkleri CIE Lab'a çevirir."""
    return cv2.cvtColor((np.asarray(bgr, np.float32).reshape(-1, 1, 3) / 255), cv2.COLOR_BGR2Lab).reshape(-1, 3)


def delta(a, b):
    """CIEDE2000 renk farkı (Lab, yayınlanır)."""
    a, b = np.broadcast_arrays(np.asarray(a, float), np.asarray(b, float))
    (l1, a1, b1), (l2, a2, b2) = np.moveaxis(a, -1, 0), np.moveaxis(b, -1, 0)
    c = (np.hypot(a1, b1) + np.hypot(a2, b2)) / 2
    g = 0.5 * (1 - np.sqrt(c ** 7 / (c ** 7 + 25 ** 7)))
    a1, a2 = a1 * (1 + g), a2 * (1 + g)
    c1, c2, h1, h2 = np.hypot(a1, b1), np.hypot(a2, b2), np.degrees(np.arctan2(b1, a1)) % 360, np.degrees(np.arctan2(b2, a2)) % 360
    dh = (h2 - h1 + 180) % 360 - 180
    dl, dc, dH = l2 - l1, c2 - c1, 2 * np.sqrt(c1 * c2) * np.sin(np.radians(dh / 2))
    l, cm, h = (l1 + l2) / 2, (c1 + c2) / 2, np.where(c1 * c2 == 0, h1 + h2, (h1 + dh / 2) % 360)
    t = 1 - 0.17 * np.cos(np.radians(h - 30)) + 0.24 * np.cos(np.radians(2 * h)) + 0.32 * np.cos(np.radians(3 * h + 6)) - 0.20 * np.cos(np.radians(4 * h - 63))
    sl, sc, sh = 1 + 0.015 * (l - 50) ** 2 / np.sqrt(20 + (l - 50) ** 2), 1 + 0.045 * cm, 1 + 0.015 * cm * t
    rt = -np.sin(np.radians(60 * np.exp(-((h - 275) / 25) ** 2))) * 2 * np.sqrt(cm ** 7 / (cm ** 7 + 25 ** 7))
    return np.sqrt((dl / sl) ** 2 + (dc / sc) ** 2 + (dH / sh) ** 2 + rt * (dc / sc) * (dH / sh))
