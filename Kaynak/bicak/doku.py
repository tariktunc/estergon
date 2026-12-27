"""Çok malzemeli modelin dokularını tek yaprağa toplar: doku adalarını bulur, dizer ve pişirir."""
import cv2
import numpy as np

EDGE, SOURCE = 3, 2048  # Adaların çevresinde bırakılan pay (piksel); kaynak dokunun en büyük boyu


def load(path):
    image = cv2.imdecode(np.fromfile(path, np.uint8), cv2.IMREAD_COLOR)
    assert image is not None, path
    return image[..., ::-1]


def rgb(code):
    """Yazılı renk (sRGB) doğrusal, 0-1."""
    return (np.array([int(code[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255) ** 2.2


class Skin:
    """Bir malzemenin rengi, orm'u (AO, pürüz, metal) ve normali; istenen doku noktalarında okunur."""

    def __init__(self, note, folder):
        """note: ac.gd'nin yazdığı malzeme."""
        self.scale, self.move = np.array(note["olcek"]), np.array(note["kayma"])

        def read(key):
            image = load(f"{folder}/{note[key]}")
            return cv2.resize(image, (SOURCE, SOURCE), interpolation=cv2.INTER_AREA) if image.shape[0] > SOURCE else image

        full = lambda v: np.full((SOURCE, SOURCE), v, np.float32)
        pick = lambda key, channel, value: full(value) if key not in note else read(key)[..., channel].astype(np.float32) / 255 * value
        self.shaded = "doku_ao" in note  # Ortam gölgesi kendinde var mı
        self.layers = [(read("doku_renk").astype(np.float32) / 255) ** 2.2 * np.array(note["renk"][:3], np.float32) ** 2.2, pick("doku_ao", 0, 1),
                       pick("doku_puruz", 1, note["puruz"]), pick("doku_metal", 2, note["metal"]), read("doku_normal").astype(np.float32) / 127.5 - 1]
        self.size, self.small = SOURCE, {}

    def clean(self, meshes, look):
        """Yeniden boyar: her nokta tablodaki en yakın eski rengin yenisini alır; çizik, leke ve ince yazı komşularına uyar, işaretler silinir.
        meshes: [(ham parçanın adı, Mesh)]."""
        size = self.size
        used, allowed = np.zeros((size, size), np.uint8), np.ones((len(look.renk), size, size), bool)
        for name, m in meshes:
            uv = m.uv[m.faces] * self.scale + self.move
            mine = np.zeros((size, size), np.uint8)
            for corner in ((uv - np.floor(uv.min(1, keepdims=True))) * size - 0.5).round().astype(np.int32):
                cv2.fillConvexPoly(mine, corner, 1)
            used |= mine
            for key, rows in look.yalniz.items():
                if key in name:
                    for k in set(range(len(look.renk))) - set(rows):
                        allowed[k][mine > 0] = False
            if any(key in name for key in look.duz):
                self.layers[4][cv2.dilate(mine, np.ones((5, 5), np.uint8)) > 0] = 0, 0, 1
        old = np.concatenate([self.layers[0].clip(0, 1) ** (1 / 2.2), 0.5 * self.layers[3][..., None]], 2)
        keys = np.stack([np.append(rgb(row[0]) ** (1 / 2.2), 0.5 * row[1]) for row in look.renk])
        kind = np.stack([np.where(may, np.square(old - key).sum(2), 9) for key, may in zip(keys, allowed)]).argmin(0).astype(np.uint8)
        nearest = cv2.distanceTransformWithLabels(1 - used, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)[1]  # Ada dışı en yakın adaya uyar.
        row = np.zeros(nearest.max() + 1, int)
        row[nearest[used > 0]] = np.nonzero(used.reshape(-1))[0]
        kind = cv2.medianBlur(kind.reshape(-1)[row[nearest]], look.yatis)
        for k, least in look.leke.items():  # Küçük lekeler çevresinin rengini alır.
            _, label, about, _ = cv2.connectedComponentsWithStats(((kind == k) & (used > 0)).astype(np.uint8))
            spot = np.isin(label, np.nonzero(about[:, cv2.CC_STAT_AREA] < least)[0]) & (label > 0)
            edge = cv2.distanceTransformWithLabels(spot.astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)[1]
            row = np.zeros(edge.max() + 1, int)
            row[edge[~spot]] = np.nonzero(~spot.reshape(-1))[0]
            kind = kind.reshape(-1)[row[edge]]
        for x0, y0, x1, y1, fresh in look.sil:
            box = np.s_[int(y0 * size):int(y1 * size), int(x0 * size):int(x1 * size)]
            mine = used[box] > 0
            kind[box][mine] = fresh
            self.layers[4][box][mine] = 0, 0, 1
        color, rough, metal = np.stack([rgb(r[2]) for r in look.renk]), *(np.array([r[k] for r in look.renk], np.float32) for k in (3, 4))
        self.layers[0], self.layers[2], self.layers[3] = color[kind], rough[kind], metal[kind]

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
    def __init__(self, material, mesh, faces):
        self.used = np.unique(mesh.faces[faces])
        mesh = mesh.part(faces)
        self.material, self.mesh = material, mesh
        self.low, self.high = mesh.uv.min(0), mesh.uv.max(0)
        p, q = mesh.points[mesh.faces], mesh.uv[mesh.faces]
        cross = lambda a, b: a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]
        self.area = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1).sum() / 2
        flat = np.abs(cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0])).sum() / 2
        self.density = np.sqrt(self.area / max(flat, 1e-12))  # Bir doku birimi kaç metre


def shelve(sizes, wide):
    """Dikdörtgenleri (en, boy) wide genişliğinde raflara dizer; köşeler ve gereken boy."""
    at, x, y, tall = np.zeros((len(sizes), 2), int), 0, 0, 0
    for k in np.lexsort((-sizes[:, 0], -sizes[:, 1])):
        w, h = sizes[k]
        if x + w > wide:
            x, y, tall = 0, y + tall, 0
        at[k], x, tall = (x, y), x + w, max(tall, h)
    return at, y + tall


def bake(surfaces, skins, size):
    """surfaces: [(yüzey adı, Mesh)]. Hepsini tek yaprağa taşır. Döner: her ağın köşelerinin yeni doku noktaları; renk, orm, normal (doğrusal, 0-1)."""
    every, home = [], []
    for k, (name, mesh) in enumerate(surfaces):
        label = islands(mesh)
        order = np.argsort(label, kind="stable")
        for faces in np.split(order, np.nonzero(np.diff(label[order]))[0] + 1):
            every.append(Island(name, mesh, faces))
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
        out[k][island.used] = (np.stack([uv[:, 1], w0 - uv[:, 0]], -1) if flip else uv) + (x, y)
    return [uv / size for uv in out], color, pack, bump


def coded(color, pack, bump):
    """Doğrusal resimlerin dosyaya yazılan 8 bitlik hâli."""
    bump = bump / np.linalg.norm(bump, axis=2, keepdims=True).clip(1e-6)
    return ((color.clip(0, 1) ** (1 / 2.2) * 255).round().astype(np.uint8), (pack.clip(0, 1) * 255).round().astype(np.uint8), ((bump * 0.5 + 0.5) * 255).round().astype(np.uint8))


def places(meshes, uvs, size):
    """Yaprağın her pikselinin modeldeki yeri (boşta sonsuz): çevresine göre boyanan bantlar için."""
    out = np.full((size, size, 3), np.inf, np.float32)
    for m, uv in zip(meshes, uvs):
        for p, q in zip(m.points[m.faces], uv[m.faces] * size - 0.5):
            (x0, y0), (x1, y1) = np.floor(q.min(0)).astype(int).clip(0), np.ceil(q.max(0)).astype(int).clip(0, size - 1)
            det = (q[1, 0] - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (q[1, 1] - q[0, 1])
            if abs(det) < 1e-9:
                continue
            x, y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
            b = ((x - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (y - q[0, 1])) / det
            c = ((q[1, 0] - q[0, 0]) * (y - q[0, 1]) - (x - q[0, 0]) * (q[1, 1] - q[0, 1])) / det
            wide = 1.5 / max(np.sqrt(abs(det)), 1)
            inside = (b > -wide) & (c > -wide) & (b + c < 1 + wide)
            out[y[inside], x[inside]] = p[0] + b[inside, None] * (p[1] - p[0]) + c[inside, None] * (p[2] - p[0])
    return out
