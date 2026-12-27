"""Matris yardımcıları, üçgen ağı ve glb okuma, yazma. Matrislerde ilk eksen zamandır; birim metre, sağ +X, yukarı +Y, ileri -Z."""
import json
import struct

import numpy as np

FPS = 60
TYPES = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
SIZES = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def unit(v):
    return v / np.linalg.norm(v, axis=-1, keepdims=True).clip(1e-12)


def rotation(q):
    """Dörtlüden dönüş matrisi."""
    x, y, z, w = np.moveaxis(unit(np.asarray(q, float)), -1, 0)
    return np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 2 * (x * y + z * w), 1 - 2 * (x * x + z * z),
                     2 * (y * z - x * w), 2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1).reshape(np.shape(q)[:-1] + (3, 3))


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


def pose(r, t):
    r, t = np.asarray(r, float), np.asarray(t, float)
    m = np.zeros(np.broadcast_shapes(r.shape[:-2], t.shape[:-1]) + (4, 4))
    m[..., :3, :3], m[..., :3, 3], m[..., 3, 3] = r, t, 1
    return m


def shift(t):
    return pose(np.eye(3), t)


def turn(axis, angle):
    """Eksen çevresinde açı (radyan) kadar dönüş."""
    half = np.asarray(angle, float)[..., None] / 2
    return rotation(np.concatenate([unit(np.asarray(axis, float)) * np.sin(half), np.cos(half)], -1))


def swing(a, b):
    """a yönünü b yönüne götüren en kısa dönüş."""
    v, c = np.cross(a, b), np.einsum("...i,...i", a, b)[..., None, None]
    k = np.zeros(v.shape[:-1] + (3, 3))
    k[..., 0, 1], k[..., 0, 2], k[..., 1, 2] = -v[..., 2], v[..., 1], -v[..., 0]
    k -= np.swapaxes(k, -1, -2)
    return np.eye(3) + k + k @ k / (1 + c)


def between(a, b, share):
    """İki duruşun arası; share her kare için 0-1."""
    a, b = np.broadcast_arrays(a, b)
    qa, qb = (np.stack([quaternion(m[None, :3, :3])[0] for m in x.reshape(-1, 4, 4)]) for x in (a, b))
    qb = np.where((qa * qb).sum(-1, keepdims=True) < 0, -qb, qb)
    share = np.asarray(share, float).reshape(-1, 1)
    return pose(rotation(qa * (1 - share) + qb * share), a.reshape(-1, 4, 4)[:, :3, 3] * (1 - share) + b.reshape(-1, 4, 4)[:, :3, 3] * share)


def ease(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


class Mesh:
    exact = False  # Üçgeni azaltılmaz.
    flat = False  # Dokusuz: düzleme isik.unwrap ile açılmıştır.

    def __init__(self, points, normals, uv, faces, joints=None, weights=None):
        self.points, self.normals, self.uv, self.faces, self.joints, self.weights = points, normals, uv, faces, joints, weights

    def moved(self, m):
        r = np.linalg.inv(m[:3, :3]).T
        out = Mesh(self.points @ m[:3, :3].T + m[:3, 3], unit(self.normals @ r.T), self.uv, self.faces, self.joints, self.weights)
        out.exact, out.flat = self.exact, self.flat
        return out

    def part(self, faces):
        """Yalnızca verilen üçgenler ve onların köşeleri."""
        used, index = np.unique(self.faces[faces], return_inverse=True)
        pick = lambda v: None if v is None else v[used]
        out = Mesh(self.points[used], self.normals[used], self.uv[used], index.reshape(-1, 3), pick(self.joints), pick(self.weights))
        out.exact, out.flat = self.exact, self.flat
        return out


def join(meshes):
    start = np.cumsum([0] + [len(m.points) for m in meshes[:-1]])
    all_ = lambda key: np.concatenate([getattr(m, key) for m in meshes])
    skin = meshes[0].joints is not None
    return Mesh(all_("points"), all_("normals"), all_("uv"), np.concatenate([m.faces + k for m, k in zip(meshes, start)]), all_("joints") if skin else None, all_("weights") if skin else None)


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
