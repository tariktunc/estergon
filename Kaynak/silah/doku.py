"""Çok malzemeli modelin dokularını tek yaprağa toplar: doku adalarını bulur, dizer ve pişirir."""
import os

import cv2
import numpy as np

from ham import spots, sprinkle

EDGE, SOURCE = 3, 2048  # Adaların çevresinde bırakılan pay (piksel); kaynak dokunun en büyük boyu


def load(path):
    image = cv2.imdecode(np.fromfile(path, np.uint8), cv2.IMREAD_COLOR)
    assert image is not None, path
    return image[..., ::-1]


class Skin:
    """Bir malzemenin rengi, orm'u (AO, pürüz, metal) ve normali; istenen doku noktalarında okunur."""

    def __init__(self, note, folder):
        """note: ac.gd'nin yazdığı malzeme."""
        self.scale, self.move = np.array(note["olcek"]), np.array(note["kayma"])

        def read(key):
            image = load(f"{folder}/{note[key]}")
            return cv2.resize(image, (SOURCE, SOURCE), interpolation=cv2.INTER_AREA) if image.shape[0] > SOURCE else image

        color, normal = (read(k) if k in note else None for k in ("doku_renk", "doku_normal"))
        pick = lambda key, channel, value: np.full((1, 1), np.clip(value, 0, 1) * 255, np.float32) if key not in note else read(key)[..., channel] * np.float32(value)
        ao, rough, metal = pick("doku_ao", 0, 1), pick("doku_puruz", 1, note["puruz"]), pick("doku_metal", 2, note["metal"])
        self.flat, self.shaded = color is None, "doku_ao" in note  # Dokusuz mu; ortam gölgesi kendinde var mı
        color = np.full((1, 1, 3), 255, np.uint8) if color is None else color
        self.layers = [(color.astype(np.float32) / 255) ** 2.2 * np.array(note["renk"][:3], np.float32) ** 2.2, *(v.astype(np.float32) / 255 for v in (ao, rough, metal)),
                       np.array([[[0, 0, 1]]], np.float32) if normal is None else normal.astype(np.float32) / 127.5 - 1]
        self.size, self.small = 1 << 20 if self.flat else max(max(v.shape[:2]) for v in self.layers), {}

    def chart(self, meshes):
        """Kaynak dokudaki adaların haritası (kullanılmayan yer 0): silme ve yatıştırma komşu adanın rengini karıştırmasın."""
        if self.flat:
            return
        used = np.zeros((self.size, self.size), np.uint8)
        for m in meshes:
            uv = m.uv[m.faces] * self.scale + self.move
            uv = uv - np.floor(uv.min(1, keepdims=True))
            for corner in (uv * self.size - 0.5).round().astype(np.int32):
                cv2.fillConvexPoly(used, corner, 1)
        self.rooms = cv2.connectedComponents(used, connectivity=4)[1]

    def calm(self, bright, dark):
        """Çizik, aşınmış kenar ve ince yazıyı yatıştırır: çevresinin ortanca renginden daha açık ya da koyu olan yerin farkından verilen pay kalır."""
        if self.flat:
            return
        half = self.size // 2
        rooms = self.rooms[::2, ::2]
        order = np.argsort(rooms, axis=None, kind="stable")
        starts = np.searchsorted(rooms.reshape(-1)[order], np.arange(1, rooms.max() + 2))
        for k in (0, 2, 3):
            layer = self.layers[k]
            if layer.shape[0] * layer.shape[1] == 1:
                continue
            code = layer.clip(0, 1) ** (1 / 2.2) if k == 0 else layer
            small = (cv2.resize(code, (half, half), interpolation=cv2.INTER_AREA) * 255).round().astype(np.uint8)
            base = small.copy()
            for i, j in zip(starts[:-1], starts[1:]):
                if j - i < 20:
                    continue
                y, x = np.divmod(order[i:j], half)
                box = np.s_[max(y.min() - 12, 0):y.max() + 13, max(x.min() - 12, 0):x.max() + 13]
                mine = rooms[box] == rooms[y[0], x[0]]
                nearest = cv2.distanceTransformWithLabels((~mine).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)[1]
                row = np.zeros(nearest.max() + 1, int)
                row[nearest[mine]] = np.nonzero(mine.reshape(-1))[0]
                part = small[box]
                whole = part.reshape((-1,) + part.shape[2:])[row[nearest]]
                base[box][mine] = cv2.GaussianBlur(cv2.medianBlur(whole, 25), (0, 0), 2)[mine]
            free = (rooms == 0).astype(np.uint8)  # Ada dışı, kenarda karışmasın diye en yakın adanın rengini alır.
            nearest = cv2.distanceTransformWithLabels(free, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)[1]
            row = np.zeros(nearest.max() + 1, int)
            row[nearest[free == 0]] = np.nonzero(free.reshape(-1) == 0)[0]
            base = base.reshape((-1,) + base.shape[2:])[row[nearest]]
            base = cv2.resize(base, layer.shape[1::-1], interpolation=cv2.INTER_LINEAR).astype(np.float32) / 255
            away = code - base
            out = base + away * np.where(away > 0, bright, dark).astype(np.float32)
            self.layers[k] = out.clip(0, 1) ** 2.2 if k == 0 else out
        self.small.clear()

    def erase(self, mesh, step, facing, low, high, how=""):
        """facing yönüne bakan ve kutunun içinde kalan yüzeyin dokusunu çevresinden doldurur: yazı ve işaretler gider.
        how: "desen" pürtüklü yüzeyde aynı adanın en iyi uyan yerini kopyalar (bulanık dolgu leke kalırdı);
        "duz" yalnız kutunun içinde kalan küçük adayı (rozet) tek renge çevirir, çevresine dokunmaz."""
        if self.flat:
            return
        middle = mesh.points[mesh.faces]
        mine = (middle.max(1) > low).all(1) & (middle.min(1) < high).all(1) & (mesh.normals[mesh.faces].mean(1) @ facing > 0.35)
        if not mine.any():
            return
        mesh = mesh.part(mine)
        face, share = sprinkle(mesh, step)
        p = spots(mesh, face, share)
        inside = ((p > low) & (p < high)).all(1)
        if not inside.any():
            return
        uv = np.einsum("ni,nij->nj", share[inside], mesh.uv[mesh.faces[face[inside]]]) * self.scale + self.move
        if how == "duz":
            return self.plain(uv)
        away = self.twin(uv) if how == "desen" else None
        for k, layer in enumerate(self.layers):
            h, w = layer.shape[:2]
            if h * w == 1:
                continue
            mask = np.zeros((h, w), np.uint8)
            x, y = (np.mod(uv[:, 0], 1) * w).astype(int).clip(0, w - 1), (np.mod(uv[:, 1], 1) * h).astype(int).clip(0, h - 1)
            mask[y, x] = 1
            mask = cv2.dilate(cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8)), np.ones((5, 5), np.uint8))  # Sık dokuda noktaların arası boş kalmasın.
            if away is not None:
                soft = cv2.GaussianBlur(mask.astype(np.float32), (0, 0), 1.5).reshape((h, w) + (1,) * (layer.ndim - 2))
                other = np.roll(layer, (-round(away[0] * h), -round(away[1] * w)), (0, 1))
                self.layers[k] = layer * (1 - soft) + other * soft
                self.small.clear()
                continue
            y0, y1, x0, x1 = max(y.min() - 60, 0), y.max() + 60, max(x.min() - 60, 0), x.max() + 60
            rooms = self.rooms if h == self.size else cv2.resize(self.rooms.astype(np.float32), (w, h), interpolation=cv2.INTER_NEAREST).astype(int)
            own = np.isin(rooms[y0:y1, x0:x1], np.unique(rooms[y, x])) & (mask[y0:y1, x0:x1] == 0)
            part = layer[y0:y1, x0:x1]
            if part.ndim == 2 or k == 0:  # Çevredeki başka yazı ve parlak yama da dolguya karışmaz.
                gray = np.atleast_3d(part).mean(-1)
                near = own & (cv2.dilate(mask[y0:y1, x0:x1], np.ones((41, 41), np.uint8)) > 0)  # İki renkli adada silinen yer kendi yanındaki renkle dolar.
                usual = np.median(gray[near if near.any() else own]) if own.any() else 0
                own &= np.abs(gray - usual) < 0.5 * usual + 0.02
            keep = own.astype(np.float32)
            wide = lambda a: cv2.GaussianBlur(a, (0, 0), 24, borderType=cv2.BORDER_REPLICATE)
            weight = wide(keep) + 1e-3  # Geniş yamanın ortasına çevrenin rengi yetişmezse ortancası dolar.
            fill = np.stack([(wide(c * keep) + 1e-3 * np.median(c[own] if own.any() else c)) / weight for c in np.moveaxis(np.atleast_3d(part), 2, 0)], -1).reshape(part.shape)
            keep = 1 - mask[y0:y1, x0:x1].astype(np.float32)
            soft = cv2.GaussianBlur(1 - keep, (0, 0), 1.5).reshape(keep.shape + (1,) * (part.ndim - 2))
            soft = np.maximum(soft, (1 - keep).reshape(soft.shape))
            layer = self.layers[k] = layer.copy()
            self.small.clear()
            layer[y0:y1, x0:x1] = part * (1 - soft) + fill * soft

    def plain(self, uv):
        """Çoğu bu noktalarda kalan adalar tek renk ve düz olur."""
        x, y = ((np.mod(uv[:, k], 1) * self.size).astype(int).clip(0, self.size - 1) for k in (0, 1))
        mask = np.zeros(self.rooms.shape, np.uint8)
        mask[y, x] = 1
        mask = cv2.dilate(cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8)), np.ones((5, 5), np.uint8)) > 0
        for room in np.unique(self.rooms[y, x]):
            mine = self.rooms == room
            if room == 0 or (mine & mask).sum() < 0.7 * mine.sum():
                continue
            mine |= (cv2.dilate(mine.astype(np.uint8), np.ones((9, 9), np.uint8)) > 0) & (self.rooms == 0)
            for layer in self.layers:
                h, w = layer.shape[:2]
                if h * w > 1:
                    spot = cv2.resize(mine.astype(np.uint8), (w, h), interpolation=cv2.INTER_NEAREST) > 0
                    layer[spot] = layer[spot].mean(0)
        self.small.clear()

    def twin(self, uv):
        """Silinecek yerin çevresine en çok benzeyen yer aynı adada aranır; oraya olan uzaklık (dokunun boyuna oranla)."""
        layer = self.layers[4] if self.layers[4].shape[0] > 1 else self.layers[0]
        h, w = layer.shape[:2]
        rooms = self.rooms if h == self.size else cv2.resize(self.rooms.astype(np.float32), (w, h), interpolation=cv2.INTER_NEAREST).astype(int)
        x, y = (np.mod(uv[:, 0], 1) * w).astype(int).clip(0, w - 1), (np.mod(uv[:, 1], 1) * h).astype(int).clip(0, h - 1)
        mask = np.zeros((h, w), np.uint8)
        mask[y, x] = 1
        mask = cv2.dilate(cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8)), np.ones((9, 9), np.uint8))
        near = np.s_[max(y.min() - 24, 0):y.max() + 25, max(x.min() - 24, 0):x.max() + 25]
        home = np.isin(rooms, np.unique(rooms[y, x]))
        hole, ring = mask[near].astype(np.float32), (home[near] & (mask[near] == 0)).astype(np.float32)
        fits = cv2.matchTemplate((home & (mask == 0)).astype(np.float32), hole, cv2.TM_CCORR) > hole.sum() - 0.5
        if not fits.any():
            return None
        ring = np.repeat(ring[..., None], layer.shape[2], 2)
        gap = cv2.matchTemplate(layer.astype(np.float32), layer[near].astype(np.float32), cv2.TM_SQDIFF, mask=ring)
        a, b = np.unravel_index(np.where(fits, gap, np.inf).argmin(), gap.shape)
        return (a - near[0].start) / h, (b - near[1].start) / w

    def measure(self, meshes):
        """Kullanılan yüzeyin ortalama parlaklığı ve pürüzü."""
        uv = np.concatenate([m.uv[m.faces].mean(1) for m in meshes])
        area = np.concatenate([np.linalg.norm(np.cross(*(np.moveaxis(m.points[m.faces][:, 1:] - m.points[m.faces][:, :1], 1, 0))), axis=1) for m in meshes])
        pick = np.random.default_rng(1).choice(len(uv), 20000, p=area / area.sum())
        color, _, rough, *_ = self.read(uv[pick, 0].reshape(200, 100), uv[pick, 1].reshape(200, 100), 4)
        self.tone = float(color.mean()), float(rough.mean())

    def level(self, k, soft):
        """k. katmanın küçültülmüş ve kenarları sarılmış hâli."""
        layer = self.layers[k]
        down = int(np.clip(np.log2(max(soft * max(layer.shape[:2]) / self.size, 1)), 0, np.log2(max(min(layer.shape[:2]), 1))))
        if (k, down) not in self.small:
            if down:
                layer = cv2.resize(layer, (layer.shape[1] >> down, layer.shape[0] >> down), interpolation=cv2.INTER_AREA)
            self.small[k, down] = layer if layer.shape[0] * layer.shape[1] == 1 else np.pad(layer, ((1, 1), (1, 1)) + ((0, 0),) * (layer.ndim - 2), "wrap")
        return self.small[k, down]

    def read(self, u, v, soft):
        """u, v: aynı boyda iki tablo. soft: bir çıktı pikselinin kaç doku pikseline yayıldığı; büyükse küçültülmüş doku okunur."""
        u, v = u * self.scale[0] + self.move[0], v * self.scale[1] + self.move[1]
        out = []
        for k in range(len(self.layers)):
            layer = self.level(k, soft)
            h, w = layer.shape[:2]
            if h * w == 1:
                out.append(np.broadcast_to(layer.reshape(layer.shape[2:]), u.shape + layer.shape[2:]).copy())
                continue
            x, y = np.mod(u, 1) * (w - 2) + 0.5, np.mod(v, 1) * (h - 2) + 0.5
            out.append(cv2.remap(layer, x.astype(np.float32), y.astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE))
        return out


def islands(mesh):
    """Üçgenlerin doku adaları: aynı yer ve aynı doku noktasını paylaşanlar komşudur. Her üçgenin ada numarası."""
    key = np.concatenate([(mesh.points * 1e5).round(), (mesh.uv * 1e5).round()], 1).astype(np.int64)
    corner = np.unique(key, axis=0, return_inverse=True)[1].reshape(-1)[mesh.faces]
    label = np.arange(corner.max() + 1)
    while True:  # En küçük numara komşulara yayılır.
        low = label[corner].min(1)
        fresh = label.copy()
        np.minimum.at(fresh, corner.reshape(-1), np.repeat(low, 3))
        fresh = fresh[fresh]
        if (fresh == label).all():
            break
        label = fresh
    return np.unique(label[corner[:, 0]], return_inverse=True)[1].reshape(-1)


class Island:
    def __init__(self, material, mesh, faces, weight):
        self.used = np.unique(mesh.faces[faces])
        mesh = mesh.part(faces)
        weight = weight(mesh.points.mean(0), mesh.normals.mean(0)) if weight else 1.0
        self.material, self.mesh = material, mesh
        self.low, self.high = mesh.uv.min(0), mesh.uv.max(0)
        p, q = mesh.points[mesh.faces], mesh.uv[mesh.faces]
        cross = lambda a, b: a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]
        self.area = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1).sum() / 2
        flat = np.abs(cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0])).sum() / 2
        self.density = np.sqrt(self.area / max(flat, 1e-12)) * weight  # Bir doku birimi kaç (ağırlıklı) metre


def shelve(sizes, wide):
    """Dikdörtgenleri (en, boy) wide genişliğinde raflara dizer; köşeler ve gereken boy."""
    at, x, y, tall = np.zeros((len(sizes), 2), int), 0, 0, 0
    for k in np.lexsort((-sizes[:, 0], -sizes[:, 1])):
        w, h = sizes[k]
        if x + w > wide:
            x, y, tall = 0, y + tall, 0
        at[k], x, tall = (x, y), x + w, max(tall, h)
    return at, y + tall


def bake(surfaces, skins, size, paint=None, weight=None):
    """surfaces: [(yüzey adı, Mesh)]. Hepsini tek yaprağa taşır. Döner: her ağın köşelerinin yeni doku noktaları; renk, orm, normal (doğrusal, 0-1).
    paint(yüzey adı, renk, pürüz, metal): pişerken rengi düzelten işlev. weight(nokta, yön): yüzeyin göze yakınlığına göre doku payı."""
    for skin in set(skins.values()):
        skin.measure([m for name, m in surfaces if skins[name] is skin])
    every, home = [], []
    for k, (name, mesh) in enumerate(surfaces):
        label = islands(mesh)
        order = np.argsort(label, kind="stable")
        for faces in np.split(order, np.nonzero(np.diff(label[order]))[0] + 1):
            every.append(Island(name, mesh, faces, weight))
            home.append(k)
    # Aynı doku bölgesini kullanan adalar (sağ ve sol yan gibi) yaprakta da aynı yeri paylaşır.
    slots, slot = {}, []
    for island in every:
        key = (island.material, *(np.concatenate([island.low, island.high]) * 512).round().astype(int))
        slots.setdefault(key, []).append(island)
        slot.append(key)
    keys = list(slots)
    group = [max(slots[k], key=lambda i: i.density) for k in keys]
    span = np.array([i.high - i.low for i in group])
    density = np.array([i.density for i in group])[:, None]
    limit = np.array([skins[i.material].size * np.abs(skins[i.material].scale) for i in group])  # Kaynağından ince pişirmek boşunadır.

    def fit(k):
        wide = np.ceil(np.minimum(span * density * k, span * limit)).astype(int).clip(1) + 2 * EDGE
        turned = wide[:, 1] > wide[:, 0]
        return np.where(turned[:, None], wide[:, ::-1], wide), turned

    low, high = 10.0, 40000.0
    for _ in range(24):
        k = np.sqrt(low * high)
        sizes, _ = fit(k)
        if sizes[:, 0].max() <= size and shelve(sizes, size)[1] <= size:
            low = k
        else:
            high = k
    sizes, turned = fit(low)
    at, tall = shelve(sizes, size)
    print(f"    {len(every)} ada, {len(keys)} yer, santimetrede {low / 100:.0f} piksel, doluluk %{100 * (sizes.prod(1)).sum() / size / size:.0f}")

    color, pack, bump = np.zeros((size, size, 3), np.float32), np.zeros((size, size, 3), np.float32), np.zeros((size, size, 3), np.float32)
    color[:], pack[:], bump[:] = 0.02, (1, 0.6, 0), (0, 0, 1)
    place = {}
    for key, island, (w, h), flip, (x, y), room in zip(keys, group, sizes, turned, at, span):
        w0, h0 = (h, w) if flip else (w, h)
        step = room / (np.array([w0, h0]) - 2 * EDGE)
        fine = 3
        gx, gy = (np.arange(n * fine) + 0.5 for n in (w0, h0))
        u, v = np.meshgrid(island.low[0] + (gx / fine - EDGE) * step[0], island.low[1] + (gy / fine - EDGE) * step[1])
        skin = skins[island.material]
        values = skin.read(u, v, (step * np.abs(skin.scale)).max() * skin.size / fine if room.any() else skin.size / 4)
        c, ao, rough, metal, n = (cv2.resize(a, (w0, h0), interpolation=cv2.INTER_AREA) for a in values)
        if paint:
            c, rough, metal = paint(island.material, c, rough, metal)
        o = np.stack([ao, rough, metal], -1)
        if not room.any():
            n[:] = 0, 0, 1
        if flip:  # Çeyrek dönüş: doku noktası da, normalin yönü de döner.
            c, o, n = (np.rot90(a) for a in (c, o, n))
            n = np.stack([-n[..., 1], n[..., 0], n[..., 2]], -1)
        color[y:y + h, x:x + w], pack[y:y + h, x:x + w], bump[y:y + h, x:x + w] = c, o, n
        place[key] = (x, y, w0, h0, flip, step, island.low)

    # Yaprağın boş yerleri en yakın adanın rengiyle dolar: uzaktan (küçültülmüş dokuda) ada kenarları kararmaz.
    free = np.ones((size, size), np.uint8)
    for x, y, w0, h0, flip, *_ in place.values():
        w, h = (h0, w0) if flip else (w0, h0)
        free[y:y + h, x:x + w] = 0
    nearest = cv2.distanceTransformWithLabels(free, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)[1]
    row = np.zeros(nearest.max() + 1, int)
    row[nearest[free == 0]] = np.nonzero(free.reshape(-1) == 0)[0]
    color, pack, bump = (a.reshape(-1, 3)[row[nearest]] for a in (color, pack, bump))

    out = [np.zeros((len(m.points), 2)) for _, m in surfaces]
    for island, k, key in zip(every, home, slot):
        x, y, w0, h0, flip, step, low_ = place[key]
        uv = (island.mesh.uv - low_) / np.maximum(step, 1e-12) + EDGE
        if not np.ptp(island.mesh.uv, 0).any():  # Düz boyalı parça: köşeler yamanın içinde azıcık ayrılır ki yüzeyin yönü (teğet) belli olsun.
            uv = uv + 0.5 + island.mesh.points @ np.array([[1, 0.2], [0.3, 1], [0.5, -0.4]]) % 0.05 * 20
        out[k][island.used] = (np.stack([uv[:, 1], w0 - uv[:, 0]], -1) if flip else uv) + (x, y)
    return [uv / size for uv in out], color, pack, bump


def coded(color, pack, bump):
    """Doğrusal resimlerin dosyaya yazılan 8 bitlik hâli."""
    bump = bump / np.linalg.norm(bump, axis=2, keepdims=True).clip(1e-6)
    return ((color.clip(0, 1) ** (1 / 2.2) * 255).round().astype(np.uint8), (pack.clip(0, 1) * 255).round().astype(np.uint8), ((bump * 0.5 + 0.5) * 255).round().astype(np.uint8))
