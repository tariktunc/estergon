"""Birinci şahıs silahlarını hazırlar (hazirla.py çağırır).

Her silah için tek glb çıkar: ortak eldivenli kollar, silahın parçaları ve hareketleri. Her şey gözün uzayındadır:
birim metre, göz (0,0,0), sağ +X, yukarı +Y, ileri -Z. Kemikler ve silah birbirine bağlı değildir; hepsinin yeri doğrudan
gözün uzayında yazılır, böylece oyun iki hareketi karıştırınca el silahtan ayrılmaz.
"""
import json
import re
import struct

import cv2
import numpy as np

FPS = 60
TYPES = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
SIZES = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


# ------------------------------------------------------------------ Matris yardımcıları (ilk eksen zaman)

def rotation(q):
    x, y, z, w = np.moveaxis(q / np.linalg.norm(q, axis=-1, keepdims=True), -1, 0)
    return np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 2 * (x * y + z * w), 1 - 2 * (x * x + z * z),
                     2 * (y * z - x * w), 2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1).reshape(q.shape[:-1] + (3, 3))


def quaternion(m):
    """Dönüş matrislerinden dörtlü; ardışık kareler aynı yarım kürede kalır."""
    out = np.empty((len(m), 4))
    for i, r in enumerate(m):
        k = np.array([[r[0, 0] - r[1, 1] - r[2, 2], 0, 0, 0], [r[1, 0] + r[0, 1], r[1, 1] - r[0, 0] - r[2, 2], 0, 0],
                      [r[2, 0] + r[0, 2], r[2, 1] + r[1, 2], r[2, 2] - r[0, 0] - r[1, 1], 0],
                      [r[2, 1] - r[1, 2], r[0, 2] - r[2, 0], r[1, 0] - r[0, 1], r[0, 0] + r[1, 1] + r[2, 2]]])
        out[i] = np.linalg.eigh(k)[1][:, -1]
        if i and out[i] @ out[i - 1] < 0:
            out[i] *= -1
    return out if out[0, 3] >= 0 else -out


def rigid(m):
    """Ölçeği ve kaymayı atar: aynı yer, en yakın dönüş."""
    u, _, v = np.linalg.svd(m[..., :3, :3])
    out = m.copy()
    out[..., :3, :3] = u @ v
    return out


def pose(r, t):
    m = np.zeros(np.broadcast_shapes(r.shape[:-2], t.shape[:-1]) + (4, 4))
    m[..., :3, :3], m[..., :3, 3], m[..., 3, 3] = r, t, 1
    return m


def unit(v):
    return v / np.linalg.norm(v, axis=-1, keepdims=True)


def swing(a, b):
    """a yönünü b yönüne götüren en kısa dönüş."""
    v, c = np.cross(a, b), np.einsum("...i,...i", a, b)[..., None, None]
    k = np.zeros(v.shape[:-1] + (3, 3))
    k[..., 0, 1], k[..., 0, 2], k[..., 1, 2] = -v[..., 2], v[..., 1], -v[..., 0]
    k -= np.swapaxes(k, -1, -2)
    return np.eye(3) + k + k @ k / (1 + c)


def turn(axis, angle):
    """Eksen çevresinde açı kadar dönüş."""
    half = np.asarray(angle)[..., None] / 2
    return rotation(np.concatenate([unit(axis) * np.sin(half), np.cos(half)], -1))


# ------------------------------------------------------------------ glb okuma ve yazma

class Model:
    """İndirilen glb: ağlar, dokular ve her hareketin istenen anlarında düğümlerin yeri."""

    def __init__(self, path, eye, bent=None):
        """eye: gözün dosyadaki yeri (metre) ve dosya biriminin metreye oranı. Dosyada ileri +Z'dir. bent: köşeleri bozan düğüm."""
        data = open(path, "rb").read()
        size = struct.unpack("<I", data[12:16])[0]
        self.info, self.blob = json.loads(data[20:20 + size]), data[28 + size:]
        self.nodes = self.info["nodes"]
        self.parent = {c: i for i, n in enumerate(self.nodes) for c in n.get("children", [])}
        self.names = {re.sub(r"_0*\d+$", "", n.get("name", "")): i for i, n in enumerate(self.nodes)}
        self.view = np.diag([-1.0, 1, -1, 1]) @ pose(np.eye(3), -np.array(eye[0], float)) @ np.diag([1 / eye[1]] * 3 + [1])
        self.bent = None if bent is None else np.diag([0.01, 0.01, 0.01, 1]) @ np.array(self.nodes[bent]["matrix"]).reshape(4, 4).T
        self.clips = {}
        for a in self.info.get("animations", []):
            tracks = {}
            for c in a["channels"]:
                s = a["samplers"][c["sampler"]]
                tracks.setdefault(c["target"]["node"], {})[c["target"]["path"]] = (self.read(s["input"])[:, 0].astype(float), self.read(s["output"]).astype(float))
            self.clips[a["name"].split("|")[-1]] = tracks

    def read(self, index):
        a = self.info["accessors"][index]
        v = self.info["bufferViews"][a["bufferView"]]
        kind, n = np.dtype(TYPES[a["componentType"]]), SIZES[a["type"]]
        start, step = v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", 0) or kind.itemsize * n
        raw = np.frombuffer(self.blob, np.uint8, step * (a["count"] - 1) + kind.itemsize * n, start)
        return raw[np.arange(a["count"])[:, None] * step + np.arange(kind.itemsize * n)].copy().view(kind)

    def image(self, material, slot):
        m = next(m for m in self.info["materials"] if m["name"] == material)
        texture = {**m, **m["pbrMetallicRoughness"]}[slot]["index"]
        v = self.info["bufferViews"][self.info["images"][self.info["textures"][texture]["source"]]["bufferView"]]
        start = v.get("byteOffset", 0)
        return cv2.imdecode(np.frombuffer(self.blob[start:start + v["byteLength"]], np.uint8), cv2.IMREAD_COLOR)

    def length(self, clip):
        return max(t[0][-1] for tracks in self.clips[clip].values() for t in tracks.values())

    def _local(self, node, clip, times):
        n = self.nodes[node]
        if "matrix" in n:
            return np.array(n["matrix"], float).reshape(1, 4, 4).swapaxes(1, 2)
        tracks = self.clips[clip].get(node, {}) if clip else {}

        def value(path, rest):
            if path not in tracks:
                return np.array(n.get(path, rest), float)[None]
            t, v = tracks[path]
            k = np.clip(np.searchsorted(t, times, "right") - 1, 0, max(len(t) - 2, 0))
            a, b = v[k], v[np.minimum(k + 1, len(t) - 1)]
            f = np.clip((times - t[k]) / np.maximum(t[np.minimum(k + 1, len(t) - 1)] - t[k], 1e-9), 0, 1)[:, None]
            if path == "rotation":  # Kareler sık: doğrusal karışım yeter.
                b = np.where((a * b).sum(-1, keepdims=True) < 0, -b, b)
            return a + (b - a) * f

        r = rotation(value("rotation", [0, 0, 0, 1])) * value("scale", [1, 1, 1])[:, None, :]
        return pose(r, value("translation", [0, 0, 0]))

    def world(self, name, clip=None, times=np.zeros(1), cache=None):
        """Düğümün gözün uzayındaki yeri (zaman, 4, 4)."""
        node = name if isinstance(name, int) else self.names[name]
        cache = {} if cache is None else cache
        if node not in cache:
            above = self.world(self.parent[node], clip, times, cache) if node in self.parent else self.view[None]
            cache[node] = above @ self._local(node, clip, times)
        return cache[node]

    def skin(self, mesh):
        """Ağın köşeleri ve kemik ağırlıkları; kemikler ad olarak döner."""
        p = self.info["meshes"][mesh]["primitives"][0]
        a = {k: self.read(v) for k, v in p["attributes"].items()}
        weights = a["WEIGHTS_0"].astype(float)
        names = {i: n for n, i in self.names.items()}
        skin = self.info["skins"][0]
        inverse = self.read(skin["inverseBindMatrices"]).reshape(-1, 4, 4).swapaxes(1, 2).astype(float)
        points, normals = a["POSITION"].astype(float), a["NORMAL"].astype(float)
        if self.bent is not None:
            # fps_uzi'nin köşeleri eksen eksen ölçeklenip aynalanmış; katsayılar vida deliklerinin ve parmakların yuvarlaklığından ölçüldü.
            true = np.array([1, -1, 1]) / (np.linalg.norm(self.bent[:3, :3], axis=0) * 100 - 101)
            points, normals = points * true + self.bent[:3, 3], unit(normals * true)
            inverse = inverse @ np.linalg.inv(self.bent)
        return Mesh(points, normals, a["TEXCOORD_0"].astype(float), self.read(p["indices"]).reshape(-1, 3).astype(int),
                    a["JOINTS_0"].astype(int), weights / weights.sum(1, keepdims=True)), [names[j] for j in skin["joints"]], inverse


    def placed(self, node, onto):
        """İskeletsiz dosyadaki parça; köşeleri onto düğümünün uzayındadır."""
        child = next(c for c in self.nodes[self.names[node]]["children"] if "mesh" in self.nodes[c])
        p = self.info["meshes"][self.nodes[child]["mesh"]]["primitives"][0]
        points, normals, uv = (self.read(p["attributes"][k]).astype(float) for k in ("POSITION", "NORMAL", "TEXCOORD_0"))
        return Mesh(points, normals, uv, self.read(p["indices"]).reshape(-1, 3).astype(int)).moved(np.linalg.inv(self.world(onto)[0]) @ self.world(child)[0])


class Mesh:
    def __init__(self, points, normals, uv, faces, joints=None, weights=None):
        self.points, self.normals, self.uv, self.faces, self.joints, self.weights = points, normals, uv - np.floor(uv.min(0) + 1e-4), faces, joints, weights

    def moved(self, m):
        r = m[:3, :3] / np.cbrt(np.linalg.det(m[:3, :3]))
        return Mesh(self.points @ m[:3, :3].T + m[:3, 3], self.normals @ r.T, self.uv, self.faces, self.joints, self.weights)

    def part(self, faces):
        """Yalnızca verilen üçgenler ve onların köşeleri."""
        used, index = np.unique(self.faces[faces], return_inverse=True)
        pick = lambda v: None if v is None else v[used]
        return Mesh(self.points[used], self.normals[used], self.uv[used], index.reshape(-1, 3), pick(self.joints), pick(self.weights))


class Writer:
    """Yeni glb: düğümler, ağlar, tek iskelet ve hareketler."""

    def __init__(self):
        self.info = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"name": "silah_kok", "children": []}],
                     "meshes": [], "materials": [], "accessors": [], "bufferViews": [], "animations": []}
        self.blob = bytearray()

    def data(self, values, kind, shape, bounds=False):
        values = np.ascontiguousarray(values, kind)
        self.info["bufferViews"].append({"buffer": 0, "byteOffset": len(self.blob), "byteLength": values.nbytes})
        a = {"bufferView": len(self.info["bufferViews"]) - 1, "componentType": next(k for k, t in TYPES.items() if t == kind), "count": len(values), "type": shape}
        if bounds:
            a |= {"min": np.atleast_1d(values.min(0)).tolist(), "max": np.atleast_1d(values.max(0)).tolist()}
        self.info["accessors"].append(a)
        self.blob += values.tobytes() + bytes(-values.nbytes % 4)
        return len(self.info["accessors"]) - 1

    def node(self, name, parent=0, **rest):
        self.info["nodes"].append({"name": name, **rest})
        self.info["nodes"][parent].setdefault("children", []).append(len(self.info["nodes"]) - 1)
        return len(self.info["nodes"]) - 1

    def mesh(self, name, surfaces):
        """surfaces: (malzeme adı, Mesh) listesi."""
        parts = []
        for material, m in surfaces:
            if {"name": material} not in self.info["materials"]:
                self.info["materials"].append({"name": material})
            a = {"POSITION": self.data(m.points, np.float32, "VEC3", True), "NORMAL": self.data(unit(m.normals), np.float32, "VEC3"),
                 "TEXCOORD_0": self.data(m.uv, np.float32, "VEC2")}
            if m.joints is not None:
                a |= {"JOINTS_0": self.data(m.joints, np.uint16, "VEC4"), "WEIGHTS_0": self.data(m.weights, np.float32, "VEC4")}
            parts.append({"attributes": a, "indices": self.data(m.faces.reshape(-1), np.uint32, "SCALAR"), "material": self.info["materials"].index({"name": material})})
        self.info["meshes"].append({"name": name, "primitives": parts})
        return len(self.info["meshes"]) - 1

    def clip(self, name, tracks):
        """tracks: {düğüm: (zaman, 4, 4)}. Kımıldamayan düğüme tek anahtar yazılır."""
        channels, samplers, count = [], [], len(next(iter(tracks.values())))
        every, once = (self.data(np.arange(n) / FPS, np.float32, "SCALAR", True) for n in (count, 1))
        for node, m in tracks.items():
            for path, values, shape in (("translation", m[:, :3, 3], "VEC3"), ("rotation", quaternion(m[:, :3, :3]), "VEC4")):
                still = np.ptp(values, axis=0).max() < 1e-5
                samplers.append({"input": once if still else every, "output": self.data(values[:1] if still else values, np.float32, shape)})
                channels.append({"sampler": len(samplers) - 1, "target": {"node": node, "path": path}})
        self.info["animations"].append({"name": name, "channels": channels, "samplers": samplers})

    def save(self, path):
        self.info["buffers"] = [{"byteLength": len(self.blob)}]
        text = json.dumps(self.info, separators=(",", ":"), ensure_ascii=False).encode()
        text += b" " * (-len(text) % 4)
        with open(path, "wb") as f:
            f.write(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + len(self.blob)))
            f.write(struct.pack("<I4s", len(text), b"JSON") + text)
            f.write(struct.pack("<I4s", len(self.blob), b"BIN\0") + self.blob)


# ------------------------------------------------------------------ Kollar (fps_uzi içindeki eldivenli eller)

FINGERS = {"thumb": "thumb", "f_index": "index", "f_middle": "middle", "f_ring": "ring", "f_pinky": "pinky"}
SLEEVE, GLOVE = 3, 7  # fps_uzi.glb'deki ağ sıraları


class Arms:
    """Eldivenli kolların ağı ve kemiklerin bağlama duruşu (metre)."""

    crop = 0.516  # Ceket dokusunun yalnızca üst yarısı kollara ait.

    def __init__(self, uzi):
        self.surfaces, self.bind, meshes = [], {}, []
        for material, index in (("kol_kumas", SLEEVE), ("kol_eldiven", GLOVE)):
            mesh, names, inverse = uzi.skin(index)
            base = uzi.world("DEF-spine.003")[0] @ inverse[names.index("DEF-spine.003")]
            for i, name in enumerate(names):
                if re.match(r"DEF-.*\.[LR](\.|$)", name):
                    self.bind[name] = rigid(base @ np.linalg.inv(inverse[i]))
            meshes.append((material, mesh.moved(base), [self.home(n) for n in names]))
        self.bones = sorted({names[j] for _, m, names in meshes for j in np.unique(m.joints[m.weights > 1e-3])})
        for material, m, names in meshes:
            table = np.array([self.bones.index(n) if n in self.bones else 0 for n in names])
            m.joints = np.where(m.weights > 0, table[m.joints], 0)
            if material == "kol_kumas":  # Modelde sol kol sıvalıdır; sağdaki uzun kol aynalanıp sola da takılır.
                right = np.array([".R" in b for b in self.bones])
                m.uv = m.uv / [1, self.crop]
                m = m.part(right[m.joints[m.faces, m.weights[m.faces].argmax(-1)]].all(1))
                left = Mesh(m.points * [-1, 1, 1] + [self.bind["DEF-hand.L"][0, 3] + self.bind["DEF-hand.R"][0, 3], 0, 0], m.normals * [-1, 1, 1], m.uv, m.faces[:, ::-1],
                            np.array([self.bones.index(b.replace(".R", ".L")) for b in self.bones])[m.joints], m.weights)
                self.surfaces.append((material, left))
            self.surfaces.append((material, m))

    @staticmethod
    def home(name):
        """Gövdeye bağlı birkaç köşe en yakın üst kola verilir."""
        return f"DEF-upper_arm.{name[-1] if name[-2:] == '.R' else 'L'}" if re.match(r"DEF-(shoulder|spine|breast)", name) else name

    def follow(self, uzi, clip, times):
        """Kolların kendi hareketi."""
        cache = {}
        return {b: rigid(uzi.world(b, clip, times, cache)) for b in self.bones}

    def write(self, out, parent, size):
        """Ağı ve iskeleti dosyaya koyar; kemik adından düğüme sözlük döner. size: kolun boy oranı."""
        root = out.node("kol", parent)
        joints = {b: out.node(b.replace(".", "_"), root) for b in self.bones}
        grow = np.diag([size] * 3 + [1.0])
        inverse = np.stack([np.linalg.inv(pose(self.bind[b][:3, :3], self.bind[b][:3, 3] * size)) for b in self.bones])
        out.info["skins"] = [{"joints": list(joints.values()), "inverseBindMatrices": out.data(inverse.swapaxes(1, 2).reshape(-1, 16), np.float32, "MAT4")}]
        out.node("kollar", parent, skin=0, mesh=out.mesh("kollar", join([(material, m.moved(grow)) for material, m in self.surfaces])))
        return joints


def hand_frame(wrist, index, middle, pinky):
    """Elin yönü: +Y orta parmağın köküne, +X serçeden işarete, Z ikisine dik."""
    y = unit(middle - wrist)
    z = unit(np.cross(index - pinky, y))
    return np.stack([np.cross(y, z), y, z], -1)


JOINTS = {"hand": "wrist", "lowerarm": "elbow", "upperarm": "arm", "index": "point", "pinky": "pink"}


def joint(rig, side, bone):
    """Kemiğin kaynak iskeletteki adı: Unreal (index_01_l) ya da Maya (L_point1) düzeni."""
    if rig == "unreal":
        return f"{bone}_{side.lower()}"
    name, _, number = bone.partition("_0")
    return f"{side}_{JOINTS.get(name, name)}{number}"


def retarget(arms, manny, rig, clip, times, size, droop):
    """Kaynak iskeletin hareketini eldivenli kollara aktarır: bilek, parmak kökleri ve parmak yönleri kaynakla aynıdır, uzunluklar kendi kolumuzundur.
    droop: dirseklerin kaynaktakinden ne kadar aşağıda durduğu."""
    skin, cache, out = manny.info["skins"][0], {}, {}
    names = {i: n for n, i in manny.names.items()}
    inverse = manny.read(skin["inverseBindMatrices"]).reshape(-1, 4, 4).swapaxes(1, 2).astype(float)
    rest = {names[j]: rigid(np.linalg.inv(m)) for j, m in zip(skin["joints"], inverse)}
    knuckles = ("hand", "index_01", "middle_01", "pinky_01")
    for side in "LR":
        bind = {b: arms.bind[b] for b in arms.bind if re.search(rf"\.{side}(\.|$)", b)}
        at = lambda b: bind[f"DEF-{b}.{side}"][:3, 3]
        src = lambda b: rigid(manny.world(joint(rig, side, b), clip, times, cache))
        old = lambda b: rest[joint(rig, side, b)]
        along = unit(old("index_01")[:3, :3].T @ (old("index_02") - old("index_01"))[:3, 3])
        ours = hand_frame(*(at(b) for b in ("hand", "f_index.01", "f_middle.01", "f_pinky.01")))
        align = hand_frame(*(old(b)[:3, 3] for b in knuckles)) @ ours.T

        def turned(bone, source):
            """Kaynak kemiğin bağlama duruşundan beri yaptığı dönüş, bizim kemiğe; kemik ekseni kaynağınkiyle çakışır."""
            r = align @ bind[f"DEF-{bone}.{side}"][:3, :3]
            r = swing(r[:, 1], old(source)[:3, :3] @ along) @ r
            return src(source)[:, :3, :3] @ old(source)[:3, :3].T @ r

        # Avuç: Unreal'da tarak kemikleri de bükülür; el parmak köklerine göre döner, her tarak kendi köküne yönelir.
        palm = hand_frame(*(src(b)[:, :3, 3] for b in knuckles)) @ ours.T
        reach = np.linalg.norm(at("f_middle.01") - at("hand")) * size
        wrist = src("hand")[:, :3, 3]
        ahead = src("middle_01")[:, :3, 3] - wrist
        wrist = wrist - unit(ahead) * (reach - np.linalg.norm(ahead, axis=1, keepdims=True)) * 0.5
        hand = palm @ bind[f"DEF-hand.{side}"][:3, :3]
        out[f"DEF-hand.{side}"] = pose(hand, wrist)
        for k, (ours_name, source) in enumerate(FINGERS.items()):
            root = palm @ (at(f"{ours_name}.01") - at("hand")) * size
            if k:
                bend = swing(unit(root), unit(src(f"{source}_01")[:, :3, 3] - src("hand")[:, :3, 3]))
                b = f"DEF-palm.0{k}.{side}"
                out[b] = pose(bend @ palm @ bind[b][:3, :3], wrist + np.einsum("nij,nj->ni", bend, palm @ (bind[b][:3, 3] - at("hand")) * size))
                root = np.einsum("nij,nj->ni", bend, root)
            root = wrist + root
            for i in (1, 2, 3):
                r = turned(f"{ours_name}.0{i}", f"{source}_0{i}")
                out[f"DEF-{ours_name}.0{i}.{side}"] = pose(r, root)
                if i < 3:
                    root = root + r[:, :, 1] * np.linalg.norm(at(f"{ours_name}.0{i + 1}") - at(f"{ours_name}.0{i}")) * size

        # Ön ve üst kol kaynağın yönünde; bileğin burulması ön kolun iki parçasına yayılır.
        end, tip = wrist, "hand"
        for ours_name, source in (("forearm", "lowerarm"), ("upper_arm", "upperarm")):
            line = unit(unit(src(tip)[:, :3, 3] - src(source)[:, :3, 3]) + (0, droop, 0))
            r = turned(ours_name, source)
            r = swing(r[:, :, 1], line) @ r
            angle = np.zeros(len(times))
            if tip == "hand":
                far = hand @ bind[f"DEF-hand.{side}"][:3, :3].T @ bind[f"DEF-forearm.{side}.001"][:3, :3]
                far = swing(far[:, :, 1], line) @ far
                x, y = r[:, :, 0], far[:, :, 0]
                angle = np.unwrap(np.arctan2(np.einsum("ni,ni->n", np.cross(x, y), line), np.einsum("ni,ni->n", x, y)))
            middle, start = (np.linalg.norm(at(tip if tip == "hand" else "forearm") - bind[b][:3, 3]) * size
                             for b in (f"DEF-{ours_name}.{side}.001", f"DEF-{ours_name}.{side}"))
            out[f"DEF-{ours_name}.{side}.001"] = pose(turn(line, angle * 0.7) @ r, end - line * middle)
            out[f"DEF-{ours_name}.{side}"] = pose(turn(line, angle * 0.2) @ r, end - line * start)
            end, tip = end - line * start, source
    return {b: out[b] for b in arms.bones}


# ------------------------------------------------------------------ Parmakların silaha oturması

class Surface:
    """Silahın bir parçasının yüzeyi: noktanın yüzeye işaretli uzaklığı (içeride eksi)."""

    def __init__(self, meshes):
        points, normals, dice = [], [], np.random.default_rng(3)
        for m in meshes:
            p = m.points[m.faces]
            area = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1) / 2
            face = np.repeat(np.arange(len(p)), 1 + (area / 2e-6).astype(int))  # iki milimetrekareye bir nokta
            a, b = dice.random((2, len(face), 1))
            a, b = np.where(a + b > 1, 1 - a, a), np.where(a + b > 1, 1 - b, b)
            points.append(p[face, 0] * a + p[face, 1] * b + p[face, 2] * (1 - a - b))
            normals.append(m.normals[m.faces].mean(1)[face])
        self.points, self.normals = np.concatenate(points), unit(np.concatenate(normals))
        self.tree = cv2.flann_Index(self.points.astype(np.float32), {"algorithm": 1, "trees": 2})

    def distance(self, p):
        index = self.tree.knnSearch(np.ascontiguousarray(p.reshape(-1, 3), np.float32), 1, params={"checks": 24})[0][:, 0]
        away = p.reshape(-1, 3) - self.points[index]
        flat, far = np.einsum("ni,ni->n", away, self.normals[index]), np.linalg.norm(away, axis=1)
        return np.where(far < 0.004, flat, np.where(far < 0.015, np.sign(flat) * far, far)).reshape(p.shape[:-1])


def settle(arms, surfaces, moves, bones, size):
    """Aktarılan parmakları silaha oturtur: metale gireni açar, yakında boşta kalanı yüzeye değene kadar kapatır."""
    glove = next(m for material, m in arms.surfaces if material == "kol_eldiven")
    count, angles = len(moves[""]), np.radians(np.arange(-36, 37, 4))
    frames = np.unique(np.r_[np.arange(0, count, 8), count - 1])
    for side in "LR":
        for finger in FINGERS:
            chain = [f"DEF-{finger}.0{k}.{side}" for k in (1, 2, 3)]
            old = [bones[b] for b in chain]
            curl = np.cross(old[0][:, :3, 1], old[1][:, :3, 1])
            hinge = old[1][:, :3, 0] * np.sign(np.einsum("ni,ni->", curl, old[1][:, :3, 0]))
            local = []
            for b in chain:
                grip = (glove.weights * (glove.joints == arms.bones.index(b))).sum(1) > 0.6
                p = np.unique(glove.points[grip].round(4), axis=0)
                p = p[::1 + len(p) // 40]
                local.append(np.einsum("ij,nj->ni", arms.bind[b][:3, :3].T, (p - arms.bind[b][:3, 3]) * size))

            def bent(angle, at):
                """Üç boğum aynı yönde angle kadar daha kapanır."""
                out, total, root = [], np.zeros(len(at)), old[0][at, :3, 3]
                for k in range(3):
                    total = total + angle * (0.6, 1.0, 0.8)[k]
                    r = turn(hinge[at], total) @ old[k][at, :3, :3]
                    out.append(pose(r, root))
                    if k < 2:
                        root = root + np.einsum("nij,nj->ni", r, np.einsum("nji,nj->ni", old[k][at, :3, :3], old[k + 1][at, :3, 3] - old[k][at, :3, 3]))
                return out

            gap, deep = np.empty((2, len(angles), len(frames)))
            for i, angle in enumerate(angles):
                skin = np.concatenate([np.einsum("nij,kj->nki", b[:, :3, :3], v) + b[:, None, :3, 3] for b, v in zip(bent(np.full(len(frames), angle), frames), local)], 1)
                near = []
                for part, surface in surfaces.items():
                    place = np.linalg.inv(moves[""][frames] @ moves[part][frames] if part else moves[""][frames])
                    near.append(surface.distance(np.einsum("nij,nkj->nki", place[:, :3, :3], skin) + place[:, None, :3, 3]))
                near = np.min(near, axis=0) * 1000
                gap[i], deep[i] = near.min(1), np.maximum(-1.5 - near, 0).mean(1)
            zero = len(angles) // 2
            best = angles[(deep + np.abs(np.degrees(angles))[:, None] * 0.02).argmin(0)]
            for f in np.nonzero((gap[zero] > 0.5) & (gap[zero] < 20))[0] if (side, finger) != ("R", "f_index") else ():
                held = np.nonzero(gap[zero:, f] <= 0.5)[0]
                best[f] = angles[zero + held[0]] if len(held) else 0
            print(f"  {finger}.{side} {np.degrees(best).min():.0f}..{np.degrees(best).max():.0f} derece; duruşta {np.degrees(best[0]):.0f}, en yakın nokta {gap[zero, 0]:.1f} mm, ortalama batma {deep[zero, 0]:.2f} -> {deep[np.abs(angles - best[0]).argmin(), 0]:.2f} mm")
            smooth = np.interp(np.arange(count), frames, cv2.GaussianBlur(best[None].astype(np.float32), (5, 1), 1.0, borderType=cv2.BORDER_REPLICATE)[0])
            for b, m in zip(chain, bent(smooth, np.arange(count))):
                bones[b] = m


# ------------------------------------------------------------------ Silahlar

class Gun:
    def __init__(self, path, eye, body, parts, clips, meshes, **rest):
        """parts: oyunun tanıdığı oynak parçaların yeni adları. clips: hareketin kaynağı ya da (kaynak, kaynaktaki anlar, oyundaki anlar).
        meshes: {ağ: (malzeme adı, kaynaktaki malzeme)}. look: ağların alınacağı ayrı, hareketsiz dosya; ağlar orada düğüm adıyla bulunur.
        sight: nişan çizgisinin gövdeye göre iki noktası (göz ve arpacık). stance: silahın kalçada kendi yerinde dönüşü (derece; sola, yukarı, sola yatma).
        run, lift: ödünç koşu hareketinin payı ve yükseltilmesi (uzun silah ekrandan taşmasın).
        show: şarjör değişiminde silahın şarjör yuvası görünecek biçimde kalkık durduğu süre."""
        self.path, self.eye, self.body, self.parts, self.meshes = path, eye, body, parts, meshes
        self.clips = {c: v if isinstance(v, tuple) else (v, None, None) for c, v in clips.items()}
        self.look, self.rig, self.stance = rest.get("look"), rest.get("rig", "unreal"), rest.get("stance", (0, 0))
        self.drop, self.size, self.droop, self.bent = rest.get("drop", ()), rest.get("size", 1.0), rest.get("droop", 0), rest.get("bent")
        self.lens, self.sight, self.cycle = rest.get("lens"), rest.get("sight"), rest.get("cycle")
        self.run, self.lift, self.show = rest.get("run"), rest.get("lift"), rest.get("show")


SWAP = ("allanims", (1.633, 3.233, 0.333, 1.6), (0, 1.62, 1.621, 2.9))  # Şarjör değişir, sonra kol çekilir.
GUNS = {
    "makineli": Gun("fps_uzi/fps_uzi.glb", ((0, 1.4742, 0.0221), 1), "UZI Body", {"UZI Mag": "sarjor", "UZI Bullets": "mermiler"},
                    {"Idle": "Idle", "Walk": "Walk", "Run": "Run", "Aim": "Aim_In", "Fire": "Fire", "Reload": "Reload",
                     # Oyundaki süreye sığması için beklemeler kısalır; silah, indirme hareketinin tersiyle kalkar.
                     "ReloadEmpty": ("Reload_Empty", (0, 0.5, 1.0, 1.25, 1.5, 1.9, 2.25, 2.6, 3.3), (0, 0.28, 0.55, 0.70, 0.76, 0.95, 1.13, 1.35, 1.8)),
                     "Draw": ("Unequip", (0.7, 0), (0, 0.7))},
                    {8: ("makineli", "material_7"), 9: ("makineli_sarjor", "UZI_Magazine_and_Bullet")}, bent=19, sight=((-0.0076, 0.0503, 0.300), (-0.0076, 0.0476, -0.1484))),
    # Yalnızca silahı ve hareketleri alınır; modeldeki Epic mankeninin kolları oyuna girmez. Büyüteç ve susturucu takılmaz.
    "karabina": Gun("fps_ar15/fps_ar15.glb", ((-0.012, 1.588, -0.090), 2.286), "body", {"mag": "sarjor", "mag_2": "yedek"},
                    {"Reload": "Reload", "ReloadEmpty": "Full_Reload", "Draw": "Draw_2"},
                    {2: ("karabina_ust", "texture_set_2"), 3: ("karabina_alt", "texture_set_1")}, stance=(6, 3, -7),
                    drop=("scope_2", "silencer"), size=0.92, droop=0.45, lens="scope", sight=((0, 0.0970, 0.080), (0, 0.0970, -1)), run=0.7, lift=0.03, cycle="bolt"),
    # Hareketi elimizdeki eski tüfekten, görünüşü onunla köşe köşe aynı olan M24'ten gelir. Susturucu, lazer ve ikinci nişangâh takılmaz.
    "keskin": Gun("fps_keskin/keskin.glb", ((0.085, 0.225, -0.330), 114), "base", {"clip": "sarjor", "bullet": "mermiler"},
                  {"Reload": SWAP, "ReloadEmpty": SWAP, "Fire": ("allanims", (0.012, 0.30, 1.6), (0, 0.22, 1.3)),
                   "Draw": ("allanims", (3.6, 3.42, 3.30, 3.24), (0, 0.25, 0.45, 0.7))},
                  {part: ("keskin", "sniper") for part in ("base", "boltrear", "bolt", "cheekrest", "trigger", "clip", "bullet")}
                  | {"MainScope_Lowpoly": ("keskin_durbun", "Scope.002"), "ScopeGlass_Lowpoly": ("mercek", None)}, stance=(3, 0),
                  look="silah_m24/silah_m24.glb", rig="maya", size=1.0, sight=((0, 0.1231, 0.090), (0, 0.1231, -1)), run=0.7, lift=0.03, show=1.62),
}
FLIP = np.diag([-1.0, 1, -1, 1])  # Silah düğümünde ileri -Z olsun diye.


def build(source):
    """source: indirilen klasörü. Her silah için adını, yazılmaya hazır modelini ve dokularını (renk, orm, normal) verir."""
    uzi, own = None, None
    for name, gun in GUNS.items():
        model = Model(source + gun.path, gun.eye, gun.bent)
        slots = ("baseColorTexture", "metallicRoughnessTexture", "normalTexture")
        look = Model(source + gun.look, ((0, 0, 0), 1)) if gun.look else None
        textures = {material: [(look or model).image(texture, slot) for slot in slots] for material, texture in dict(gun.meshes.values()).items() if texture}
        if uzi is None:
            uzi = model
            arms = Arms(uzi)
            textures["kol_eldiven"] = [model.image("Gloves", slot) for slot in slots]
            textures["kol_kumas"] = [image[:round(len(image) * arms.crop)] for image in (model.image("Cloths", slot) for slot in slots)]
        times = {}
        for c, (src, then, now) in gun.clips.items():
            grid = np.arange(round((now[-1] if now else model.length(src)) * FPS) + 1) / FPS
            times[c] = np.interp(grid, now, then) if now else grid
        gun.clips = {c: src for c, (src, _, _) in gun.clips.items()}
        first = next(iter(gun.clips))
        at = model.world(gun.body, gun.clips[first], times[first][:1])[0, :3, 3]
        turned = np.linalg.multi_dot([turn(np.eye(3)[axis], np.radians(angle)) for axis, angle in zip((1, 0, 2), gun.stance)])
        model.view = pose(turned, at - turned @ at) @ model.view
        moves = {c: {"": rigid(model.world(gun.body, src, times[c])) @ FLIP} for c, src in gun.clips.items()}
        surfaces = pieces(model, look, gun, times, moves)
        bones = {c: arms.follow(uzi, src, times[c]) if model is uzi else retarget(arms, model, gun.rig, src, times[c], gun.size, gun.droop) for c, src in gun.clips.items()}
        if model is uzi:
            own = {c: m[""] for c, m in moves.items()}
            aimed = level(gun, own["Aim"])
            bones["Aim"] = {b: aimed @ np.linalg.inv(own["Aim"]) @ m for b, m in bones["Aim"].items()}
            moves["Aim"][""] = aimed
        else:
            solid = {part: Surface([m for _, m in list_]) for part, list_ in surfaces.items() if sum(len(m.faces) for _, m in list_) > 1000}
            for c in gun.clips:
                print(name, c)
                settle(arms, solid, moves[c], bones[c], gun.size)
            if gun.show:
                present(gun, moves, bones)
            borrow(gun, surfaces, own, moves, bones)

        out = Writer()
        nodes = {"": out.node("govde", 0, mesh=out.mesh("govde", join(surfaces.pop(""))))}
        for part, list_ in surfaces.items():
            tidy = gun.parts.get(part, re.sub(r"\W+", "_", part))
            nodes[part] = out.node(tidy, nodes[""], mesh=out.mesh(tidy, join(list_)))
        joints = arms.write(out, nodes[""], gun.size)
        for c in moves:
            place = np.linalg.inv(moves[c][""])
            out.clip(c, {nodes[p]: m for p, m in moves[c].items()} | {joints[b]: place @ m for b, m in bones[c].items()})
        yield name, out, textures


def pieces(model, look, gun, times, moves):
    """Silahı kemiklerine göre parçalara ayırır; parçaların gövdeye göre hareketini moves'a yazar. Hiç oynamayan parça gövdeye katılır."""
    surfaces, first = {}, next(iter(gun.clips))
    for index, (material, texture) in gun.meshes.items():
        if look:
            names, inverse = [index if index in model.names else gun.body], np.eye(4)[None]
            mesh = look.placed(index, names[0])
            bone = np.zeros(len(mesh.faces), int)
        else:
            mesh, names, inverse = model.skin(index)
            bone = mesh.joints[np.arange(len(mesh.joints)), mesh.weights.argmax(1)][mesh.faces[:, 0]]
            mesh.joints = mesh.weights = None
        glass = np.zeros(len(bone), bool)
        if gun.lens in names:  # Cam, dokuda pürüzsüz tek renk bir yamadır.
            pack, spot = model.image(texture, "metallicRoughnessTexture"), mesh.uv[mesh.faces].mean(1)
            pixel = pack[tuple((spot[:, i] * pack.shape[1 - i]).astype(int).clip(0, pack.shape[1 - i] - 1) for i in (1, 0))]
            middle = np.abs(mesh.points[mesh.faces][:, :, 0]).max(1) < 0.018
            glass = middle & (bone == names.index(gun.lens)) & (pixel[:, 1] < 25) & (pixel[:, 0] > 200)
        for b in np.unique(bone):
            part = "" if names[b] == gun.body else names[b]
            if part in gun.drop:
                continue
            for c, src in gun.clips.items():
                if part:
                    moves[c][part] = np.linalg.inv(moves[c][""]) @ rigid(model.world(part, src, times[c]))
            # Parçanın ölçeği ve bağlama duruşu köşelere işlenir.
            start = model.world(names[b], gun.clips[first], times[first][:1])[0]
            shape = np.linalg.inv(moves[first][""][0] @ moves[first][part][0] if part else moves[first][""][0]) @ start @ inverse[b]
            for kind, chosen in ((material, (bone == b) & ~glass), ("cam", (bone == b) & glass)):
                if chosen.any():
                    surfaces.setdefault(part, []).append((kind, mesh.part(chosen).moved(shape)))
    if gun.bent:
        for _, m in surfaces[""]:
            widen(m.points, (-0.0076, 0.0445, -0.1484), (0.0025, 0.0032, 0.0015), (2.0, 1.0))  # Arpacık iğnesi kalınlaşır, gez deliği genişler:
            widen(m.points, (-0.0076, 0.0494, 0.1405), (0.0036, 0.0036, 0.0020), (1.35, 1.35))  # oyunda uzaktan seçilsin.
    for part in [p for p in surfaces if p]:
        if np.ptp(np.concatenate([moves[c][part] for c in gun.clips]), axis=0).max() < 2e-3:
            surfaces[""] += [(material, m.moved(moves[first][part][0])) for material, m in surfaces.pop(part)]
            for c in gun.clips:
                del moves[c][part]
    print("parçalar:", {p or "govde": sum(len(m.faces) for _, m in list_) for p, list_ in surfaces.items()})
    return surfaces


def widen(points, middle, reach, scale):
    """Ortası ve yarıçapları verilen bölgedeki köşeleri ortadan dışarı (sağa sola, yukarı aşağı) büyütür."""
    away = points - middle
    inside = (np.square(away[:, :2] / reach[:2]).sum(1) < 1) & (np.abs(away[:, 2]) < reach[2])
    points[inside, :2] += away[inside, :2] * (np.array(scale) - 1)


def level(gun, path):
    """Nişan hareketini, sonunda göz ile nişan çizgisi tam ortada buluşacak biçimde düzeltir."""
    eye, front = np.array(gun.sight)
    turned = swing(unit(front - eye), np.array([0.0, 0, -1]))
    end = pose(turned, -turned @ eye)
    share = np.linspace(0, 1, len(path))[:, None]
    share = share * share * (3 - 2 * share)
    turns = quaternion(np.stack([np.eye(3), end[:3, :3] @ path[-1, :3, :3].T]))
    middle = path[:, :3, 3] + (end[:3, 3] - path[-1, :3, 3]) * share
    return pose(rotation(turns[0] * (1 - share) + turns[1] * share) @ path[:, :3, :3], middle)


def present(gun, moves, bones):
    """Şarjör değişirken silahı ellerle birlikte biraz kaldırıp yana yatırır."""
    for c in ("Reload", "ReloadEmpty"):
        path = moves[c][""]
        t = np.arange(len(path)) / FPS
        share = np.minimum(t / 0.35, (gun.show - t) / 0.35).clip(0, 1)[:, None]
        share = share * share * (3 - 2 * share)
        turned = turn(np.array([[0.0, 0, -1]]), np.radians(22) * share[:, 0]) @ turn(np.array([[1.0, 0, 0]]), np.radians(13) * share[:, 0])
        at = path[0, :3, 3]
        step = pose(turned, at - turned @ at + np.array([0.01, 0.045, -0.02]) * share)
        moves[c][""] = step @ path
        bones[c] = {b: step @ m for b, m in bones[c].items()}


def borrow(gun, surfaces, own, moves, bones):
    """Modelde olmayan hareketler: duruş, yürüme, koşma ve (cycle varsa) tepme makineliden alınır; eller duruştaki gibi silahta kalır."""
    still, hands = {p: m[:1] for p, m in moves["Reload"].items()}, {b: m[:1] for b, m in bones["Reload"].items()}
    home = still[""][0]
    paths = {c: pose(own[c][:, :3, :3] @ own["Idle"][0, :3, :3].T @ home[:3, :3], home[:3, 3] + own[c][:, :3, 3] - own["Idle"][0, :3, 3])
             for c in ("Idle", "Walk", "Run", *(["Fire"] if gun.cycle else []))}
    paths["Aim"] = level(gun, np.repeat(home[None], 31, 0))
    paths["Run"][:, :3, 3] = home[:3, 3] + (paths["Run"][:, :3, 3] - home[:3, 3]) * gun.run + (0, gun.lift, 0)
    for c, path in paths.items():
        moves[c] = {"": path} | {p: np.repeat(m, len(path), 0) for p, m in still.items() if p}
        carried = {b: path @ np.linalg.inv(home) @ m for b, m in hands.items()}
        for side in "LR":
            reach(carried, hands, side)
        bones[c] = carried
    if not gun.cycle:
        return
    # Atışta sürgü, boş şarjörde takıldığı yere kadar gidip gelir.
    closed, back = still[gun.cycle][0], moves["ReloadEmpty"][gun.cycle][0]
    for i, k in enumerate((0.3, 0.8, 1.0, 0.7, 0.3)):
        moves["Fire"][gun.cycle][i, :3, 3] = closed[:3, 3] * (1 - k) + back[:3, 3] * k


def reach(bones, rest, side):
    """Omuz yerinde kalır, bilek silahla gider; dirsek iki kemikli çözümle bulunur."""
    upper, lower = f"DEF-upper_arm.{side}", f"DEF-forearm.{side}"
    shoulder, wrist = rest[upper][0, :3, 3], bones[f"DEF-hand.{side}"][:, :3, 3]
    a, b = (np.linalg.norm(rest[x][0, :3, 3] - rest[y][0, :3, 3]) for x, y in ((upper, lower), (lower, f"DEF-hand.{side}")))
    line = wrist - shoulder
    far = np.linalg.norm(line, axis=1, keepdims=True).clip(abs(a - b) + 1e-3, a + b - 1e-3)
    along = (a * a - b * b + far * far) / (2 * far)
    guess = bones[lower][:, :3, 3] - shoulder
    out = unit(guess - unit(line) * np.einsum("ni,ni->n", guess, unit(line))[:, None])
    elbow = wrist + unit(shoulder + unit(line) * along + out * np.sqrt((a * a - along * along).clip(0)) - wrist) * b
    for bone, start, end in ((upper, shoulder, elbow), (lower, elbow, wrist)):
        for name in (bone, bone + ".001"):
            m = bones[name]
            r = swing(unit(m[:, :3, 1]), unit(end - start)) @ m[:, :3, :3]
            tip = np.linalg.norm(rest[name][0, :3, 3] - rest[lower if bone == upper else f"DEF-hand.{side}"][0, :3, 3])
            bones[name] = pose(r, end - unit(end - start) * tip)


def join(surfaces):
    """Aynı malzemeli ağları birleştirir."""
    out = {}
    for material, m in surfaces:
        out.setdefault(material, []).append(m)
    result = []
    for material, group in out.items():
        start = np.cumsum([0] + [len(m.points) for m in group[:-1]])
        joined = Mesh(np.concatenate([m.points for m in group]), np.concatenate([m.normals for m in group]),
                      np.concatenate([m.uv for m in group]), np.concatenate([m.faces + k for m, k in zip(group, start)]),
                      None if group[0].joints is None else np.concatenate([m.joints for m in group]),
                      None if group[0].joints is None else np.concatenate([m.weights for m in group]))
        result.append((material, joined))
    return result
