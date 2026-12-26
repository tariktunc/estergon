"""İki askeri ("S.W.A.T. Operator" ve "FSB Operator", jeandiz, CC BY 4.0) oyunun kullandığı hâle getirir:
elde duran silah atılır, bütün parçalar tek ağda ve tek dokuda toplanır, iskelet hareket kayıtlarının
beklediği kemiklere bağlanır, kurum yazı ve armaları nötr takım işaretleriyle değişir.
hazirla.py çağırır. Gerekenler: numpy, opencv-python-headless, trimesh, embreex.
Kaynak/iskelet.json: hareket kayıtlarının (Rocketbox) dinlenme duruşu; kemiğin eksenleri ve yeri.
"""
import json
import struct

import cv2
import numpy as np

WIDTH, HEIGHT = 4096, 3072     # Ortak doku; iki takımın yerleşimi aynıdır, normal ve pürüz haritası paylaşılır.
SCALE = 0.975                  # Kask tepesi 1,80 m olsun.
CENTER = np.array([0.032, 0.0, 0.040])
UPPER_STRETCH, FORE_STRETCH = 1.22, 1.28   # Kaynak modelin kolları kısa; kumaş boyunca uzatılır.

FINGERS = {"Thumb": "0", "Index": "1", "Middle": "2", "Ring": "3", "Pinky": "4"}

# Parça: (kaynaktaki kesit u0, v0, u1, v1), (dokudaki yer x, y), (boyut w, h)
SLOTS = {
    "uniform": ((0, 0, 1, 1), (0, 0), (2048, 2048)),
    "helmet": ((0, 0, 1, 1), (2048, 0), (1024, 1024)),
    "nvg": ((0, 0, 1, 1), (3072, 0), (1024, 1024)),
    "boots": ((0, 0, 1, 1), (2048, 1024), (1024, 1024)),
    "gloves": ((0, 0, 1, 1), (3072, 1024), (1024, 1024)),
    "mask": ((0, 0, 0.625, 1), (0, 2048), (640, 1024)),
    "pouch": ((0, 0, 1, 1), (640, 2048), (1024, 1024)),
    "mag_mavi": ((0, 0, 1, 1), (1664, 2048), (768, 768)),
    "mag_kirmizi": ((0, 0, 1, 1), (2432, 2048), (768, 768)),
    "face": ((0, 0.375, 0.89, 0.64), (3200, 2048), (896, 266)),
    "eyes": ((0, 0, 1, 1), (3200, 2320), (448, 448)),
    "patch": ((0, 0, 1, 1), (3680, 2320), (416, 448)),
}
MATERIALS = {"boots": "boots", "helmet": "helmet", "face": "face", "eyes": "eyes", "mask": "mask", "night_vis_goggles": "nvg", "uniform": "uniform",
             "gloves": "gloves", "pouch": "pouch", "pouch.002": "pouch", "lambert1.003": "mag_mavi", "Magazine": "mag_kirmizi", "patch": "patch", "fsb_patch": "patch"}
RIGID = {"helmet", "nvg", "eyes"}


class Source:
    """Bir GLB dosyasının okunması için gereken en az şey."""
    TYPES = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
    SIZES = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}

    def __init__(self, path):
        data = open(path, "rb").read()
        size = struct.unpack("<I", data[12:16])[0]
        self.info, self.blob = json.loads(data[20:20 + size]), data[28 + size:]

    def read(self, index):
        a = self.info["accessors"][index]
        view = self.info["bufferViews"][a["bufferView"]]
        kind, width = self.TYPES[a["componentType"]], self.SIZES[a["type"]]
        item, start = np.dtype(kind).itemsize * width, view.get("byteOffset", 0) + a.get("byteOffset", 0)
        stride = view.get("byteStride") or item
        raw = np.frombuffer(self.blob, np.uint8, stride * (a["count"] - 1) + item, start)
        rows = np.lib.stride_tricks.as_strided(raw, (a["count"], item), (stride, 1))
        return np.ascontiguousarray(rows).view(kind).reshape(a["count"], width)

    def image(self, texture):
        view = self.info["bufferViews"][self.info["images"][self.info["textures"][texture["index"]]["source"]]["bufferView"]]
        start = view.get("byteOffset", 0)
        return cv2.imdecode(np.frombuffer(self.blob[start:start + view["byteLength"]], np.uint8), cv2.IMREAD_UNCHANGED)

    def nodes(self):
        """Düğümlerin adı, ağı ve sahnedeki dönüşümü; elde duran silahın düğümleri atlanır."""
        world = {}

        def walk(index, parent):
            node = self.info["nodes"][index]
            if node.get("name", "").startswith(("part_2_low", "Gun")):
                return
            m = np.eye(4)
            if "matrix" in node:
                m = np.array(node["matrix"], float).reshape(4, 4).T
            else:
                x, y, z, w = node.get("rotation", (0, 0, 0, 1))
                m[:3, :3] = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                                      [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                                      [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]) * node.get("scale", (1, 1, 1))
                m[:3, 3] = node.get("translation", (0, 0, 0))
            world[index] = parent @ m
            for child in node.get("children", []):
                walk(child, world[index])

        for root in self.info["scenes"][0]["nodes"]:
            walk(root, np.eye(4))
        return world


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def between(a, b):
    """a yönünü b yönüne götüren en küçük dönüş."""
    a, b = unit(a), unit(b)
    v, c = np.cross(a, b), a @ b
    k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + k + k @ k / (1 + c)


def frame(forward, side):
    x = unit(forward)
    z = unit(np.cross(x, side))
    return np.stack([x, np.cross(z, x), z], 1)


# ------------------------------------------------------------------ İskelet

def bone_of(name):
    """Kaynaktaki (Mixamo) kemik adının oyundaki karşılığı."""
    name = name.split(":")[-1].rsplit("_", 1)[0]
    for side, short in (("Left", "L "), ("Right", "R ")):
        if name.startswith(side):
            rest = name[len(side):]
            for finger, number in FINGERS.items():
                if finger in rest:
                    joint = min(int(rest[-1]), 3) - 1
                    return f"Bip01 {short}Finger{number}{joint or ''}"
            return "Bip01 " + short + {"Shoulder": "Clavicle", "Arm": "UpperArm", "ForeArm": "Forearm", "Hand": "Hand", "UpLeg": "Thigh",
                                       "Leg": "Calf", "Foot": "Foot", "ToeBase": "Toe0", "Toe_End": "Toe0"}[rest]
    return "Bip01 " + {"Hips": "Pelvis", "HeadTop_End": "Head"}.get(name, name) if name != "GLTF_created_0" else "Bip01"


class Skeleton:
    """Oyunun kemikleri, kaynak modelin eklem yerlerinde. bind: ağın durduğu poz; rest: hareketlerin beklediği dinlenme pozu."""

    def __init__(self, table, joints):
        self.names = [row["ad"] for row in table]
        self.parent = [self.names.index(row["ust"]) if row["ust"] else -1 for row in table]
        old = np.array([row["yer"] for row in table], float)
        axes = [np.array(row["yon"], float).reshape(3, 3).T for row in table]
        at = {name: i for i, name in enumerate(self.names)}
        p = np.array([joints.get(name, np.zeros(3)) for name in self.names])
        hip = (p[at["Bip01 L Thigh"]] + p[at["Bip01 R Thigh"]]) / 2
        p[at["Bip01"]] = p[at["Bip01 Pelvis"]] = hip
        p[at["Bip01 Spine"]] = hip + (0, 0.115, 0)
        for eye in ("LEye", "REye"):
            p[at[f"Bip01 {eye}"]] = joints[eye]

        # Her kemik için: dinlenme pozundan ağın pozuna götüren dönüş.
        turn = [np.eye(3)] * len(self.names)
        direction = lambda q, a, b: q[at[b]] - q[at[a]]
        for s in ("L", "R"):
            n = {k: f"Bip01 {s} {k}" for k in ("UpperArm", "Forearm", "Hand", "Thigh", "Calf", "Foot", "Toe0", "Finger1", "Finger2", "Finger4")}
            a, b, c = n["UpperArm"], n["Forearm"], n["Hand"]

            def bend(q):  # Dirseğin büküldüğü yön
                line = unit(direction(q, a, c))
                return direction(q, a, b) - line * (direction(q, a, b) @ line)

            for x, y in ((a, b), (b, c)):
                turn[at[x]] = frame(direction(p, x, y), bend(p)) @ frame(direction(old, x, y), bend(old)).T
            palm = lambda q: frame(direction(q, n["Hand"], n["Finger2"]), direction(q, n["Finger4"], n["Finger1"]))
            turn[at[n["Hand"]]] = palm(p) @ palm(old).T
            for a, b in ((n["Thigh"], n["Calf"]), (n["Calf"], n["Foot"])):
                turn[at[a]] = between(direction(old, a, b), direction(p, a, b))
            flat = lambda q: direction(q, n["Foot"], n["Toe0"]) * (1, 0, 1)
            turn[at[n["Foot"]]] = turn[at[n["Toe0"]]] = between(flat(old), flat(p))
            for f in "01234":
                chain = [f"Bip01 {s} Finger{f}{j}" for j in ("", "1", "2")]
                last = joints[f"{s} Finger{f}3"]
                for j, bone in enumerate(chain):
                    base = turn[self.parent[at[bone]]]
                    if j < 2:
                        turn[at[bone]] = between(base @ direction(old, bone, chain[j + 1]), direction(p, bone, chain[j + 1])) @ base
                    else:  # Uç boğumun eski yönü önceki boğumunkidir.
                        turn[at[bone]] = between(base @ direction(old, chain[1], bone), last - p[at[bone]]) @ base

        self.bind = np.tile(np.eye(4), (len(p), 1, 1))
        self.rest = np.tile(np.eye(4), (len(p), 1, 1))
        for i in range(len(p)):
            self.bind[i, :3, :3], self.bind[i, :3, 3] = turn[i] @ axes[i], p[i]
            up = self.parent[i]
            self.rest[i, :3, :3] = axes[i]
            self.rest[i, :3, 3] = p[i] if up < 0 else self.rest[up, :3, 3] + turn[up].T @ (p[i] - p[up])
        self.at = at
        # Burulma kemikleri: bileğin ve omuzun dönüşü kumaşa yayılır.
        for s in ("L", "R"):
            for name, up, along in ((f"Bip01 {s} UpperArmTwist", f"Bip01 {s} UpperArm", 0.0), (f"Bip01 {s} ForeTwist", f"Bip01 {s} Forearm", 0.5)):
                end = f"Bip01 {s} " + ("Forearm" if "Upper" in name else "Hand")
                i = at[up]
                self.names.append(name)
                self.parent.append(i)
                for pose in ("bind", "rest"):
                    m = getattr(self, pose)
                    extra = m[i].copy()
                    extra[:3, 3] += (m[at[end], :3, 3] - m[i, :3, 3]) * along
                    setattr(self, pose, np.concatenate([m, extra[None]]))
                at[name] = len(self.names) - 1


# ------------------------------------------------------------------ Ağ

class Part:
    def __init__(self, kind, name, position, normal, tangent, uv, faces, weights):
        self.kind, self.name, self.position, self.normal, self.tangent, self.uv, self.faces, self.weights = kind, name, position, normal, tangent, uv, faces, weights

    def subdivide(self):
        """Üçgenleri dörde böler; yeni köşeler komşu normallerin eğrisine oturur, böylece köşeli kumaş yuvarlanır."""
        _, weld = np.unique(np.round(self.position, 5), axis=0, return_inverse=True)
        weld = weld.ravel()
        smooth = np.zeros((weld.max() + 1, 3))
        np.add.at(smooth, weld, self.normal)
        smooth = unit(smooth)[weld]
        edges = np.sort(np.concatenate([self.faces[:, [0, 1]], self.faces[:, [1, 2]], self.faces[:, [2, 0]]]), 1)
        edges, index = np.unique(edges, axis=0, return_inverse=True)
        a, b = edges.T
        pa, pb, na, nb = self.position[a], self.position[b], smooth[a], smooth[b]
        lift = lambda d, n: (d * n).sum(1, keepdims=True) * n
        middle = (pa + pb) / 2 - (lift(pb - pa, na) + lift(pa - pb, nb)) / 8
        count = len(self.position)
        new = count + index.ravel().reshape(3, -1)
        f0, f1, f2 = self.faces.T
        ab, bc, ca = new
        self.faces = np.concatenate([np.stack(t, 1) for t in ((f0, ab, ca), (ab, f1, bc), (ca, bc, f2), (ab, bc, ca))])
        self.position = np.concatenate([self.position, middle])
        self.normal = np.concatenate([self.normal, unit(self.normal[a] + self.normal[b])])
        self.tangent = np.concatenate([self.tangent, np.concatenate([unit(self.tangent[a, :3] + self.tangent[b, :3]), self.tangent[a, 3:]], 1)])
        self.uv = np.concatenate([self.uv, (self.uv[a] + self.uv[b]) / 2])
        self.weights = np.concatenate([self.weights, (self.weights[a] + self.weights[b]) / 2])


def nearest(points, targets, count):
    d = ((points[None] - targets[:, None]) ** 2).sum(-1)
    return np.argsort(d, 1)[:, :count]


def load_parts(source, team, names):
    """Kaynaktaki parçalar, ağın durduğu pozda; elde duran silah ve kopya parçalar dışarıda."""
    info, world = source.info, source.nodes()
    skin = info["skins"][0]
    inverse = source.read(skin["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)
    move = np.stack([world[j] for j in skin["joints"]]) @ inverse
    target = [names.index(bone_of(info["nodes"][j]["name"])) for j in skin["joints"]]
    parts, loose, posed = [], [], []
    for index, node in enumerate(info["nodes"]):
        if "mesh" not in node or index not in world:
            continue
        # İskelete bağlı ağların adı hemen önceki boş düğümdedir.
        label = info["nodes"][index - 1]["name"] if "skin" in node else next(n["name"] for n in info["nodes"] if index in n.get("children", []))
        for shape in info["meshes"][node["mesh"]]["primitives"]:
            kind = MATERIALS[info["materials"][shape["material"]]["name"]]
            get = lambda key: source.read(shape["attributes"][key]).astype(float)
            position, normal, uv = get("POSITION"), get("NORMAL"), get("TEXCOORD_0")
            tangent = get("TANGENT") if "TANGENT" in shape["attributes"] else np.tile((1.0, 0, 0, 1), (len(position), 1))
            faces = source.read(shape["indices"]).reshape(-1, 3).astype(int)
            weights = np.zeros((len(position), len(names)))
            part = Part(kind, label, position, normal, tangent, np.where(uv > 1.0005, uv - 1, uv), faces, weights)
            if "skin" in node:
                joints, amount = source.read(shape["attributes"]["JOINTS_0"]), get("WEIGHTS_0")
                for k in range(4):
                    np.add.at(weights, (np.arange(len(position)), np.array(target)[joints[:, k]]), amount[:, k])
                full = np.zeros((len(position), 4, 4))
                for k in range(4):
                    full += move[joints[:, k]] * amount[:, k, None, None]
                if kind == "uniform":
                    place = (full[:, :3, :3] @ position[..., None])[..., 0] + full[:, :3, 3]
                    posed.append((label, place, full, weights))
                parts.append(part)
            else:
                loose.append((part, world[index]))
    # İskelete bağlı olmayan parçalar: altlarındaki kumaşın ters dönüşümüyle ağın pozuna gelir ve ona bağlanır.
    for part, matrix in loose:
        place = part.position @ matrix[:3, :3].T + matrix[:3, 3]
        arm = part.kind == "patch" and abs(place[:, 0].mean()) > 0.2
        under = [p for p in posed if ("sol_8" in p[0]) == arm]
        points = np.concatenate([p[1] for p in under])
        near = nearest(points, place.mean(0, keepdims=True), 10)[0]
        back = np.linalg.inv(np.concatenate([p[2] for p in under])[near].mean(0)) @ matrix
        part.position = part.position @ back[:3, :3].T + back[:3, 3]
        part.normal = unit(part.normal @ np.linalg.inv(back[:3, :3]))
        part.tangent[:, :3] = unit(part.tangent[:, :3] @ back[:3, :3].T)
        part.weights[:] = np.concatenate([p[3] for p in under])[near].mean(0)
        parts.append(part)
    return parts, {bone_of(info["nodes"][j]["name"]) if not info["nodes"][j]["name"].split("_")[0].endswith("4") else bone_tip(info["nodes"][j]["name"]): np.linalg.inv(inverse[k])[:3, 3]
                   for k, j in reversed(list(enumerate(skin["joints"])))}


def bone_tip(name):
    """Parmak ucu (kemik değil, yalnızca yer)."""
    side = "L" if "Left" in name else "R"
    return f"{side} Finger{next(n for f, n in FINGERS.items() if f in name)}3"


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def raise_goggles(part):
    """Gece görüş dürbününü miğferdeki menteşesinden alnın üstüne kaldırır; gözler ve nişangâh açık kalır."""
    c, s = np.cos(np.radians(106)), np.sin(np.radians(106))   # Dikten biraz geriye yatık: miğfere yaslanır, vuruş kutusundan taşmaz.
    turn = np.array([[1, 0, 0], [0, c, s], [0, -s, c]], float)
    part.position = (part.position - (0, 1.765, 0.185)) @ turn.T + (0, 1.750, 0.162)
    part.normal = part.normal @ turn.T
    part.tangent[:, :3] = part.tangent[:, :3] @ turn.T


def arm(joints, side):
    shoulder, elbow, wrist = (joints[f"Bip01 {side} {k}"] for k in ("UpperArm", "Forearm", "Hand"))
    return shoulder, unit(elbow - shoulder), np.linalg.norm(elbow - shoulder), elbow, unit(wrist - elbow), np.linalg.norm(wrist - elbow)


def stretch(parts, joints, at):
    """Kısa kolları gerçek ölçüsüne uzatır (köşeler ve eklemler)."""
    shift = {}
    for side in ("L", "R"):
        shoulder, u, long_u, elbow, f, long_f = arm(joints, side)
        hand = (UPPER_STRETCH - 1) * long_u * u + (FORE_STRETCH - 1) * long_f * f
        holds = [i for name, i in at.items() if name.startswith((f"Bip01 {side} Hand", f"Bip01 {side} Finger"))]
        for part in parts:
            p = part.position
            du = (UPPER_STRETCH - 1) * np.clip((p - shoulder) @ u, 0, long_u)[:, None] * u
            df = (UPPER_STRETCH - 1) * long_u * u + (FORE_STRETCH - 1) * np.clip((p - elbow) @ f, 0, long_f)[:, None] * f
            w = part.weights
            part.position = p + du * w[:, [at[f"Bip01 {side} UpperArm"]]] + df * w[:, [at[f"Bip01 {side} Forearm"]]] + hand * w[:, holds].sum(1, keepdims=True)
        shift[f"Bip01 {side} Forearm"] = (UPPER_STRETCH - 1) * long_u * u
        for name in joints:
            if name.startswith((f"Bip01 {side} Hand", f"Bip01 {side} Finger", f"{side} Finger")):
                shift[name] = hand
    for name, d in shift.items():
        joints[name] = joints[name] + d


def spread_twist(part, joints, at):
    """Ön kolun bileğe, üst kolun omuza yakın kısmı burulma kemiklerine geçer."""
    for side in ("L", "R"):
        shoulder, u, long_u, elbow, f, long_f = arm(joints, side)
        for bone, twist, share in (("Forearm", "ForeTwist", smoothstep(0.1, 0.95, (part.position - elbow) @ f / long_f)),
                                   ("UpperArm", "UpperArmTwist", 1 - smoothstep(0.05, 0.8, (part.position - shoulder) @ u / long_u))):
            a, b = at[f"Bip01 {side} {bone}"], at[f"Bip01 {side} {twist}"]
            part.weights[:, b] += part.weights[:, a] * share
            part.weights[:, a] *= 1 - share


# ------------------------------------------------------------------ Doku

def to_atlas(kind, uv):
    (u0, v0, u1, v1), (x, y), (w, h) = SLOTS[kind]
    return np.stack([x + (uv[:, 0] - u0) / (u1 - u0) * w, y + (uv[:, 1] - v0) / (v1 - v0) * h], 1)


def raster(parts, arms):
    """Dokunun her noktasının modeldeki yeri, normali, hangi parçaya ait olduğu ve kol kemiklerine (arms) ne kadar bağlı olduğu."""
    h, w = HEIGHT, WIDTH
    place, facing, owner = np.zeros((h, w, 3), np.float32), np.zeros((h, w, 3), np.float32), np.full((h, w), -1, np.int16)
    sleeve = np.zeros((h, w), np.float32)
    for number, part in enumerate(parts):
        uv = to_atlas(part.kind, part.uv) - 0.5
        bound = part.weights[:, arms].sum(1)
        for tri in part.faces:
            a, b, c = uv[tri]
            x0, y0 = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int), 0)
            x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1
            x1, y1 = min(x1, w), min(y1, h)
            area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
            if x1 <= x0 or y1 <= y0 or abs(area) < 1e-9:
                continue
            gx, gy = np.meshgrid(np.arange(x0, x1), np.arange(y0, y1))
            wb = ((gx - a[0]) * (c[1] - a[1]) - (gy - a[1]) * (c[0] - a[0])) / area
            wc = ((b[0] - a[0]) * (gy - a[1]) - (b[1] - a[1]) * (gx - a[0])) / area
            slack = 0.7 * max(np.abs(b - a).max(), np.abs(c - a).max()) / abs(area)   # Kenardaki yarım noktalar da dolsun.
            inside = (wb >= -slack) & (wc >= -slack) & (wb + wc <= 1 + slack)
            if not inside.any():
                continue
            wb, wc = np.clip(wb[inside], 0, 1)[:, None], np.clip(wc[inside], 0, 1)[:, None]
            yy, xx = gy[inside], gx[inside]
            pa, pb, pc = part.position[tri]
            na, nb, nc = part.normal[tri]
            sa, sb, sc = bound[tri]
            place[yy, xx] = pa + (pb - pa) * wb + (pc - pa) * wc
            facing[yy, xx] = na + (nb - na) * wb + (nc - na) * wc
            sleeve[yy, xx] = (sa + (sb - sa) * wb + (sc - sa) * wc)[:, 0]
            owner[yy, xx] = number
    return place, unit(facing), owner, sleeve


def occlusion(parts, place, facing, owner, rays=40, reach=0.16):
    """Parçaların birbirine düşürdüğü temas gölgesi (0 kapalı, 1 açık)."""
    from embreex.mesh_construction import TriangleMesh
    from embreex.rtcore_scene import EmbreeScene
    scene = EmbreeScene()
    TriangleMesh(scene, np.concatenate([p.position[p.faces] for p in parts]).astype(np.float32))
    mask = owner >= 0
    p, n = place[mask], facing[mask]
    rng = np.random.default_rng(3)
    total = np.zeros(len(p), np.float32)
    for _ in range(rays):
        d = unit(n + unit(rng.normal(size=n.shape)) * 0.98).astype(np.float32)
        far = scene.run((p + n * 0.0025).astype(np.float32), d, dists=np.full(len(p), reach, np.float32), query="DISTANCE")
        total += np.clip(far / reach, 0, 1)
    out = np.ones(mask.shape, np.float32)
    out[mask] = total / rays
    return blur_inside(out, mask, 1.6)


def blur_inside(image, mask, sigma):
    m = mask.astype(np.float32)
    top, low = cv2.GaussianBlur(image * (m if image.ndim == 2 else m[..., None]), (0, 0), sigma), cv2.GaussianBlur(m, (0, 0), sigma)
    return np.where(mask if image.ndim == 2 else mask[..., None], top / np.maximum(low if image.ndim == 2 else low[..., None], 1e-4), image)


def pad(image, mask, steps=14):
    """Boş kalan yerlere en yakın rengi yayar; uzaktan bakınca dikişler belli olmaz."""
    image, mask = image.astype(np.float32), mask.copy()
    for _ in range(steps):
        grown = cv2.dilate(mask.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool)
        ring = grown & ~mask
        m = mask.astype(np.float32)
        top, low = cv2.blur(image * (m if image.ndim == 2 else m[..., None]), (3, 3)), cv2.blur(m, (3, 3))
        image[ring] = (top[ring].T / np.maximum(low[ring], 1e-4)).T
        mask = grown
    return np.clip(image, 0, 255).astype(np.uint8)


def noise(p, size, seed, octaves=3):
    """Uzayda düzgün değişen gürültü; doku dikişlerinde kesilmez."""
    if p.ndim == 3:   # Dokunun boş yerleri hesaplanmaz.
        used, whole = np.any(p != 0, -1), np.full(p.shape[:-1], 0.5, np.float32)
        whole[used] = noise(p[used], size, seed, octaves)
        return whole
    rng, out, weight = np.random.default_rng(seed), np.zeros(len(p), np.float32), 0.0
    for o in range(octaves):
        grid, q = rng.random((32, 32, 32), np.float32), p / size * 2 ** o + 100
        i = np.floor(q).astype(np.int32)
        t = (q - i).astype(np.float32)
        t = t * t * (3 - 2 * t)
        (tx, ty, tz), (x, y, z), value = t.T, i.T, 0
        for dx in (0, 1):
            for dy in (0, 1):
                low, high = grid[(x + dx) & 31, (y + dy) & 31, z & 31], grid[(x + dx) & 31, (y + dy) & 31, (z + 1) & 31]
                value = value + (tx if dx else 1 - tx) * (ty if dy else 1 - ty) * (low + (high - low) * tz)
        out += value * 0.5 ** o
        weight += 0.5 ** o
    return out / weight


def hexa(code):
    return np.array([int(code[i:i + 2], 16) for i in (4, 2, 0)], np.float32)


# Renkler: kumaş deseninin tonları (koyudan açığa), yelek ve cepler, kask, bot, eldiven, maske, takım rengi.
LOOKS = {
    "mavi": dict(camo=("151b25", "242d39", "333f50", "47566c"), vest="1b1d20", strap="2b2f36", helmet="1f2226", boots="191817", gloves="2b2e34", mask="1a1d23", team="2b66c9"),
    "kirmizi": dict(camo=("2a2c1c", "4a4f30", "6f6b45", "9a8a5e"), vest="4d4f35", strap="5c5d40", helmet="4b5036", boots="6a5238", gloves="4a4334", mask="35372a", team="b8291f"),
}
GARMENT = ("sol_8", "sol_10", "sol_39", "sol_4_", "sol_5_", "sol_6_")   # Ceket, pantolon ve yaka; kalan parçalar yelek ve teçhizat.


def camouflage(p, look):
    """Dört tonlu, iri ve ince lekeli kumaş; noktalar uzayda hesaplandığı için dikişlerde bozulmaz."""
    tones = [hexa(c) for c in look["camo"]]
    q = p * (1, 0.8, 1)
    out = np.broadcast_to(tones[1], p.shape).copy()
    for tone, size, seed, cut in ((2, 0.105, 5, 0.53), (0, 0.075, 11, 0.60), (3, 0.060, 23, 0.645)):
        value = noise(q, size, seed, 4)
        out += (tones[tone] - out) * smoothstep(cut - 0.008, cut + 0.008, value)[..., None]
    return out


def detail(gray, sigma=24):
    """Kaynak dokudaki ince ayrıntı (dikiş, yıpranma): çevresine göre parlaklık."""
    gray = gray.astype(np.float32) + 6
    return np.clip(gray / cv2.GaussianBlur(gray, (0, 0), sigma), 0.55, 1.7)


def emblem(team, width, height):
    """Kurumlarla ilgisi olmayan arma: mavi takımda pusula yıldızı, kırmızı takımda iki ok başı."""
    look, k = LOOKS[team], 4
    w, h = width * k, height * k
    edge, light = hexa("c9c6bb").tolist(), hexa("dcd8cc").tolist()
    image = np.full((h, w, 3), hexa(look["team"]) * 0.82, np.float32)
    cv2.rectangle(image, (7 * k, 7 * k), (w - 7 * k, h - 7 * k), edge, 3 * k)
    c, r = np.array([w / 2, h / 2]), min(w, h) * 0.34
    if team == "kirmizi":
        shapes = [np.array([(-1, y + 0.55), (0, y - 0.15), (1, y + 0.55), (1, y + 0.15), (0, y - 0.55), (-1, y + 0.15)]) for y in (-0.4, 0.35)]
    else:
        a = np.arange(8) * np.pi / 4
        shapes = [np.stack([np.sin(a), -np.cos(a)], 1) * np.where(np.arange(8) % 2, 0.30, 1.1)[:, None]]
    cv2.fillPoly(image, [(c + shape * r).astype(np.int32) for shape in shapes], light, cv2.LINE_AA)
    return cv2.resize(image, (width, height), interpolation=cv2.INTER_AREA)


BACK, SHOULDER = (416, 150), (208, 260)   # Sırt ve kol armasının dokudaki boyu


def place_patches(parts):
    """Armaların kesitini düz bir dikdörtgene çevirir: yatay eksen sağa, dikey eksen yukarı."""
    for part in parts:
        if part.kind != "patch":
            continue
        n = unit(part.normal.mean(0))
        right = unit(np.cross((0, 1, 0), n))
        flat = np.stack([part.position @ right, -part.position @ np.cross(n, right)], 1)
        flat = (flat - flat.min(0)) / np.ptp(flat, axis=0)
        (_, _), (w, h) = SLOTS["patch"][1:]
        back = abs(part.position[:, 0].mean()) < 0.15
        box, top = (BACK, 0) if back else (SHOULDER, BACK[1] + 6)
        part.uv = (flat * (box[0] - 2, box[1] - 2) + (1, top + 1)) / (w, h)


def paint(team, source, parts, joints, place, owner, sleeve, shade):
    """Takımın renk dokusu."""
    look, images = LOOKS[team], {}
    for m in source.info["materials"]:
        kind = MATERIALS.get(m["name"])
        if kind and "baseColorTexture" in m["pbrMetallicRoughness"]:
            images[kind] = source.image(m["pbrMetallicRoughness"]["baseColorTexture"])[..., :3]
    atlas = np.zeros((HEIGHT, WIDTH, 3), np.float32)
    labels = [p.name for p in parts]
    for kind, image in images.items():
        (u0, v0, u1, v1), (x, y), (w, h) = SLOTS[kind]
        ih, iw = image.shape[:2]
        cut = image[int(v0 * ih):int(v1 * ih), int(u0 * iw):int(u1 * iw)]
        base = cv2.resize(cut, (w, h), interpolation=cv2.INTER_CUBIC).astype(np.float32)
        p, who, area = place[y:y + h, x:x + w], owner[y:y + h, x:x + w], (slice(y, y + h), slice(x, x + w))
        gray = base @ np.array([0.114, 0.587, 0.299], np.float32)
        fine = detail(gray)[..., None]
        broad = (0.86 + 0.28 * noise(p, 0.16, 41))[..., None]
        if kind == "uniform":
            cloth = np.isin(who, [i for i, n in enumerate(labels) if n.startswith(GARMENT)])[..., None]
            strap = (noise(p, 0.05, 7)[..., None] * 0.18 + 0.91)
            gear = hexa(look["vest"]) * strap * np.clip(fine, 0.8, 1.35)
            color = np.where(cloth, camouflage(p, look) * np.clip(fine, 0.9, 1.1), gear)
            for side in ("L", "R"):   # Üst kolda takım renginde kumaş bant
                shoulder, u, long_u, *_ = arm(joints, side)
                t = (p - shoulder) @ u / long_u
                near = (sleeve[y:y + h, x:x + w] > 0.35) & (np.sign(p[..., 0] - CENTER[0]) == (1 if side == "L" else -1))
                wave = t + (noise(p, 0.03, 3, 2) - 0.5) * 0.03
                band = smoothstep(0.42, 0.43, wave) * (1 - smoothstep(0.66, 0.67, wave)) * near
                _, piece, box, _ = cv2.connectedComponentsWithStats((band > 0).astype(np.uint8))
                band *= (box[:, cv2.CC_STAT_AREA] > 900)[piece]   # Dikişte kalan kırıntılar silinir.
                seam = np.clip(1 - np.abs(np.abs(wave - 0.545) - 0.105) / 0.012, 0, 1) * near
                tape = hexa(look["team"]) * (0.92 + 0.16 * noise(p, 0.02, 9, 2)[..., None]) * (1 - 0.35 * seam[..., None])
                color = color + (tape - color) * band[..., None]
        elif kind == "helmet":
            shell = np.clip(gray / 62, 0.45, 1.5)[..., None]
            color = hexa(look["helmet"]) * shell * broad
            for x0, y0, x1, y1 in ((28, 150, 120, 398), (128, 188, 182, 358)):   # Arkadaki cırt bantlar takım renginde
                felt = np.zeros((h, w), np.float32)
                felt[y0:y1, x0:x1] = smoothstep(4, 16, (base[..., 2] - base[..., 0]) if team == "kirmizi" else (base[..., 2] - base[..., 0]) + 6)[y0:y1, x0:x1]
                felt = cv2.GaussianBlur(felt, (0, 0), 1.2)[..., None]
                color += (hexa(look["team"]) * np.clip(fine, 0.7, 1.3) * 0.9 - color) * felt
        elif kind == "boots":
            color = hexa(look["boots"]) * np.clip(gray / np.median(gray[who >= 0]), 0.35, 1.9)[..., None]
        elif kind in ("gloves", "mask", "pouch"):
            tone = hexa(look["vest" if kind == "pouch" else kind])
            color = tone * np.clip(0.35 + 0.65 * gray / np.median(gray[who >= 0]), 0.5, 2.2)[..., None] * broad
        elif kind == "face":
            color = base * 0.86
        else:
            color = base.copy()
        atlas[area] = color
    # Armalar
    x, y = SLOTS["patch"][1]
    atlas[y:y + BACK[1], x:x + BACK[0]] = emblem(team, *BACK)
    atlas[y + BACK[1] + 6:y + BACK[1] + 6 + SHOULDER[1], x:x + SHOULDER[0]] = emblem(team, *SHOULDER)

    # Temas gölgesi, kumaş taneciği ve dizden aşağı artan toz: asker kasabanın içinde dursun.
    grain = np.random.default_rng(5).normal(0, 1, atlas.shape[:2]).astype(np.float32)
    grain = (cv2.GaussianBlur(grain, (0, 0), 0.7) * 0.09 + 1)[..., None]
    atlas *= (0.42 + 0.58 * shade ** 1.2)[..., None] * grain
    low = 1 - smoothstep(0.02, 0.55, place[..., 1] + (noise(place, 0.10, 31) - 0.5) * 0.5)
    dust = np.clip(low * 0.36 + 0.07 * noise(place, 0.05, 37), 0, 0.6) * (owner >= 0)
    (x, y), (w, h) = SLOTS["boots"][1:]
    dust[y:y + h, x:x + w] *= 0.6
    x, y = SLOTS["face"][1]
    dust[y:, x:] = 0
    atlas += (hexa("a08c6c") * (0.75 + 0.25 * shade[..., None]) - atlas) * dust[..., None]
    return atlas


def surface_maps(blue, red, owner, shade):
    """Paylaşılan normal ve pürüz haritaları. Pürüz haritasında kırmızı: temas gölgesi, yeşil: pürüz, mavi: metal."""
    normal = np.zeros((HEIGHT, WIDTH, 3), np.float32)
    normal[...] = (255, 128, 128)
    rough = np.full((HEIGHT, WIDTH), 210, np.float32)
    done = set()
    for source in (blue, red):
        for m in source.info["materials"]:
            kind = MATERIALS.get(m["name"])
            if kind is None or kind in done or kind in ("patch", "eyes"):
                continue
            done.add(kind)
            (u0, v0, u1, v1), (x, y), (w, h) = SLOTS[kind]
            for texture, into in ((m["normalTexture"], normal), (m["pbrMetallicRoughness"]["metallicRoughnessTexture"], rough)):
                image = source.image(texture)[..., :3]
                ih, iw = image.shape[:2]
                image = cv2.resize(image[int(v0 * ih):int(v1 * ih), int(u0 * iw):int(u1 * iw)], (w, h), interpolation=cv2.INTER_CUBIC).astype(np.float32)
                into[y:y + h, x:x + w] = image if into is normal else image[..., 1]
            part = rough[y:y + h, x:x + w]
            low, high = {"uniform": (200, 245), "pouch": (205, 245), "gloves": (150, 215), "mask": (225, 250), "boots": (140, 225), "helmet": (120, 190), "face": (120, 165),
                         "mag_mavi": (95, 170), "mag_kirmizi": (95, 170)}.get(kind, (part.min(), part.max()))
            inside = owner[y:y + h, x:x + w] >= 0
            a, b = np.percentile(part[inside], (2, 98)) if inside.any() else (0, 255)
            part[:] = np.clip(low + (part - a) / max(b - a, 8) * (high - low), 0, 255)
    x, y = SLOTS["eyes"][1]
    rough[y:y + SLOTS["eyes"][2][1], x:x + SLOTS["eyes"][2][0]] = 40
    v = normal / 127.5 - 1
    normal = (unit(v) + 1) * 127.5
    orm = np.stack([np.zeros_like(rough), rough, shade * 255], -1)
    return normal, orm


# ------------------------------------------------------------------ Yazma

def write_glb(path, name, parts, skeleton):
    """Tek ağ, tek malzeme, tek iskelet."""
    count = 0
    chunks = {k: [] for k in ("POSITION", "NORMAL", "TANGENT", "TEXCOORD_0", "JOINTS_0", "WEIGHTS_0", "faces")}
    for part in parts:
        order = np.argsort(-part.weights, 1)[:, :4]
        amount = np.take_along_axis(part.weights, order, 1)
        amount[amount < 0.01] = 0
        amount /= amount.sum(1, keepdims=True)
        chunks["POSITION"].append((part.position - CENTER) * SCALE)
        chunks["NORMAL"].append(part.normal)
        chunks["TANGENT"].append(part.tangent)
        chunks["TEXCOORD_0"].append(to_atlas(part.kind, part.uv) / (WIDTH, HEIGHT))
        chunks["JOINTS_0"].append(np.where(amount > 0, order, 0))
        chunks["WEIGHTS_0"].append(amount)
        chunks["faces"].append(part.faces + count)
        count += len(part.position)
    fit = np.eye(4)
    fit[:3, 3] = -CENTER
    place = lambda m: np.concatenate([np.concatenate([m[:, :3, :3], ((m[:, :3, 3] - CENTER) * SCALE)[..., None]], 2), np.tile([[[0, 0, 0, 1.0]]], (len(m), 1, 1))], 1)
    bind, rest = place(skeleton.bind), place(skeleton.rest)

    views, accessors, blob = [], [], b""

    def add(data, kind, form, target=None, limits=False):
        nonlocal blob
        raw = np.ascontiguousarray(data).tobytes()
        views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(raw)} | ({"target": target} if target else {}))
        accessors.append({"bufferView": len(views) - 1, "componentType": kind, "count": len(data), "type": form}
                         | ({"min": data.min(0).tolist(), "max": data.max(0).tolist()} if limits else {}))
        blob += raw + b"\0" * (-len(raw) % 4)
        return len(accessors) - 1

    stack = lambda key, kind: np.concatenate(chunks[key]).astype(kind)
    attributes = {"POSITION": add(stack("POSITION", np.float32), 5126, "VEC3", 34962, True), "NORMAL": add(stack("NORMAL", np.float32), 5126, "VEC3", 34962),
                  "TANGENT": add(stack("TANGENT", np.float32), 5126, "VEC4", 34962), "TEXCOORD_0": add(stack("TEXCOORD_0", np.float32), 5126, "VEC2", 34962),
                  "JOINTS_0": add(stack("JOINTS_0", np.uint8), 5121, "VEC4", 34962), "WEIGHTS_0": add(stack("WEIGHTS_0", np.float32), 5126, "VEC4", 34962)}
    faces = add(stack("faces", np.uint32).reshape(-1), 5125, "SCALAR", 34963)
    inverse = add(np.linalg.inv(bind).transpose(0, 2, 1).reshape(-1, 16).astype(np.float32), 5126, "MAT4")

    nodes = [{"name": name, "mesh": 0, "skin": 0}]
    for i, label in enumerate(skeleton.names):
        up = skeleton.parent[i]
        local = rest[i] if up < 0 else np.linalg.inv(rest[up]) @ rest[i]
        children = [k + 1 for k, q in enumerate(skeleton.parent) if q == i]
        nodes.append({"name": label, "translation": local[:3, 3].tolist(), "rotation": quaternion(local[:3, :3])} | ({"children": children} if children else {}))
    info = {"asset": {"version": "2.0", "generator": "Kasaba Cephesi hazirla.py"}, "scene": 0, "scenes": [{"nodes": [0, 1]}], "nodes": nodes,
            "meshes": [{"name": name, "primitives": [{"attributes": attributes, "indices": faces, "material": 0}]}], "materials": [{"name": "asker", "doubleSided": True}],
            "skins": [{"joints": list(range(1, len(nodes))), "skeleton": 1, "inverseBindMatrices": inverse}],
            "accessors": accessors, "bufferViews": views, "buffers": [{"byteLength": len(blob)}]}
    text = json.dumps(info, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    with open(path, "wb") as f:
        f.write(struct.pack("<4sIII4s", b"glTF", 2, 28 + len(text) + len(blob), len(text), b"JSON") + text + struct.pack("<I4s", len(blob), b"BIN\0") + blob)
    return count, sum(len(f) for f in chunks["faces"])


def quaternion(m):
    values, vectors = np.linalg.eigh(np.array([[m[0, 0] - m[1, 1] - m[2, 2], m[0, 1] + m[1, 0], m[0, 2] + m[2, 0], m[2, 1] - m[1, 2]],
                                               [m[0, 1] + m[1, 0], m[1, 1] - m[0, 0] - m[2, 2], m[1, 2] + m[2, 1], m[0, 2] - m[2, 0]],
                                               [m[0, 2] + m[2, 0], m[1, 2] + m[2, 1], m[2, 2] - m[0, 0] - m[1, 1], m[1, 0] - m[0, 1]],
                                               [m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], m[0, 0] + m[1, 1] + m[2, 2]]]))
    return vectors[:, -1].tolist()


# ------------------------------------------------------------------ Akış

def soldiers(source_folder, out_folder, table_path, save):
    """save(yol, resim, tür, kalite): dokuyu yazar (hazirla.py)."""
    table = json.load(open(table_path, encoding="utf-8"))
    sources = {"mavi": Source(f"{source_folder}asker_swat/asker_swat.glb"), "kirmizi": Source(f"{source_folder}asker_fsb/asker_fsb.glb")}
    names, models = [row["ad"] for row in table], {}
    for team, source in sources.items():
        parts, joints = load_parts(source, team, names)
        eyes = next(p for p in parts if p.kind == "eyes")
        eyes.faces = eyes.faces[~((eyes.uv[eyes.faces, 0] > 0.86) & (eyes.uv[eyes.faces, 1] < 0.14)).all(1)]   # Saydam ön katman
        for name, side in (("LEye", 1), ("REye", -1)):
            joints[name] = eyes.position[(eyes.position[:, 0] - CENTER[0]) * side > 0.01].mean(0)
        place_patches(parts)
        raise_goggles(next(p for p in parts if p.kind == "nvg"))
        if team == "kirmizi":   # Dürbün yalnızca mavi takımda: takımlar gölgesinden de ayrılsın.
            parts = [p for p in parts if p.kind != "nvg"]
        models[team] = parts, joints
    everything = models["mavi"][0] + [p for p in models["kirmizi"][0] if p.kind == "mag_kirmizi"]
    place, facing, owner, sleeve = raster(everything, [i for i, n in enumerate(names) if "UpperArm" in n or "Forearm" in n])
    half = [m[::2, ::2] for m in (place, facing, owner)]
    shade = cv2.resize(occlusion(models["mavi"][0], *half), (WIDTH, HEIGHT), interpolation=cv2.INTER_LINEAR)
    covered = owner >= 0
    normal, orm = surface_maps(sources["mavi"], sources["kirmizi"], owner, shade)
    save("asker/asker_normal.jpg", cv2.resize(pad(normal, covered), (WIDTH * 3 // 4, HEIGHT * 3 // 4), interpolation=cv2.INTER_AREA), "normal", 95)
    save("asker/asker_orm.jpg", pad(cv2.resize(orm, (WIDTH // 2, HEIGHT // 2), interpolation=cv2.INTER_AREA), covered[::2, ::2]), "veri", 94)

    for team, source in sources.items():
        parts, joints = models[team]
        color = paint(team, source, everything, joints, place, owner, sleeve, shade)
        save(f"asker/{team}_renk.jpg", pad(color, covered), "renk", 94)
        at = {n: i for i, n in enumerate(names)}
        stretch(parts, joints, at)
        skeleton = Skeleton(table, joints)
        for part in parts:
            part.weights = np.pad(part.weights, ((0, 0), (0, len(skeleton.names) - len(names))))
            if part.kind in RIGID:
                part.weights[:] = 0
                part.weights[:, at["Bip01 Head"]] = 1
            elif part.kind in ("pouch", "mag_mavi", "mag_kirmizi"):
                part.weights[:] = part.weights.mean(0)
            for _ in range(2 if part.name.startswith(("sol_8", "sol_10", "sol_39", "sol_7_low")) else 0):
                part.subdivide()
            spread_twist(part, joints, skeleton.at)
        print(team, "köşe, üçgen:", write_glb(f"{out_folder}asker/{team}.glb", team, parts, skeleton))
