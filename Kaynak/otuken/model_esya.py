"""Elektrik direği ve klimayı tek ağa, tek dokuya indirir: ham/direk_0.glb, ham/direk_1.glb, ham/klima.glb ve <ad>_{renk,normal,orm}.jpg
    python -X utf8 -I model_esya.py <direk.gltf> <exterior_aircon_unit.gltf> <ham klasörü> <doku klasörü>
Kaynak: Poly Haven (CC0) modular_electricity_poles ve exterior_aircon_unit."""
import json, pathlib, struct, sys
import numpy as np
from PIL import Image

pole_file, air_file, ham, doku = map(pathlib.Path, sys.argv[1:5])
TYPES = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
KINDS = {5126: "<f4", 5125: "<u4", 5123: "<u2", 5121: "u1"}


class Source:
    def __init__(self, path):
        self.dir = path.parent
        self.doc = json.loads(path.read_text(encoding="utf8"))
        self.data = [(self.dir / b["uri"]).read_bytes() for b in self.doc["buffers"]]
        self.nodes = {n["name"]: n for n in self.doc["nodes"]}

    def read(self, i):
        a = self.doc["accessors"][i]
        v = self.doc["bufferViews"][a["bufferView"]]
        n = TYPES[a["type"]]
        got = np.frombuffer(self.data[v["buffer"]], KINDS[a["componentType"]], a["count"] * n, v.get("byteOffset", 0) + a.get("byteOffset", 0))
        return got.reshape(-1, n) if n > 1 else got

    def parts(self, name):
        node = self.nodes[name]
        x, y, z, w = node.get("rotation", [0, 0, 0, 1])
        turn = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
        for p in self.doc["meshes"][node["mesh"]]["primitives"]:
            at = p["attributes"]
            yield p["material"], self.read(at["POSITION"]) @ turn.T, self.read(at["NORMAL"]) @ turn.T, self.read(at["TEXCOORD_0"]).astype(float), self.read(p["indices"]).astype(int), np.array(node.get("translation", [0, 0, 0]))


def join(parts):
    v, n, t, i, first = [], [], [], [], 0
    for pos, nor, uv, index in parts:
        v.append(pos); n.append(nor); t.append(uv); i.append(index + first); first += len(pos)
    return [np.concatenate(k) for k in (v, n, t, i)]


def write(path, mesh):
    v, n, t, i = mesh
    blobs = [v.astype("<f4").tobytes(), n.astype("<f4").tobytes(), t.astype("<f4").tobytes(), i.astype("<u4").tobytes()]
    views, at = [], 0
    for b in blobs: views.append({"buffer": 0, "byteOffset": at, "byteLength": len(b)}); at += len(b)
    acc = [{"bufferView": k, "componentType": 5126, "count": len(v), "type": ty} for k, ty in ((0, "VEC3"), (1, "VEC3"), (2, "VEC2"))]
    acc[0] |= {"min": v.min(0).tolist(), "max": v.max(0).tolist()}
    acc.append({"bufferView": 3, "componentType": 5125, "count": len(i), "type": "SCALAR"})
    doc = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"mesh": 0, "name": path.stem}],
           "meshes": [{"primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2}, "indices": 3}]}], "accessors": acc, "bufferViews": views, "buffers": [{"byteLength": at}]}
    text = json.dumps(doc).encode()
    text += b" " * (-len(text) % 4)
    path.write_bytes(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + at) + struct.pack("<II", len(text), 0x4E4F534A) + text + struct.pack("<II", at, 0x4E4942) + b"".join(blobs))
    print(path.name, len(i) // 3, "üçgen", v.min(0).round(2), v.max(0).round(2))


def pair(left, right, name, quality):
    sheet = Image.new("RGB", (2048, 1024))
    sheet.paste(left.convert("RGB").resize((1024, 1024), Image.LANCZOS), (0, 0))
    sheet.paste(right.convert("RGB").resize((1024, 1024), Image.LANCZOS), (1024, 0))
    sheet.save(doku / name, quality=quality, subsampling=0 if "normal" in name else 2)


ham.mkdir(parents=True, exist_ok=True); doku.mkdir(parents=True, exist_ok=True)

# ---- Direk: solda küçük parçalar, sağda ahşap. 6 m'lik direk 7,5 m'ye büyütülür.
src = Source(pole_file)
SCALE = 1.25
print("ahşap uv", [src.read(src.doc["meshes"][src.nodes["pole"]["mesh"]]["primitives"][0]["attributes"]["TEXCOORD_0"]).min(0), src.read(src.doc["meshes"][src.nodes["pole"]["mesh"]]["primitives"][0]["attributes"]["TEXCOORD_0"]).max(0)])
SETS = {  # Ön ektekiler o düzenin kendi yerinde durur; gergi teli ve küçük çiviler alınmaz
    "direk_0": ("preset_01_", ["pole", "cap", "connection_large_02", "connection_small_02", "ring_large", "ring_small_01", "ring_small_02", "ring_small_03", "connection_single_01"]),
    "direk_1": ("preset_01_", ["pole", "cap", "connection_large_02", "connection_small_02", "ring_large", "ring_small", "ring_small_02", "ring_small_03", "transformer_01", "fuse_01"]),
}
for name, (prefix, wanted) in SETS.items():
    parts = []
    for part in wanted:
        for material, v, n, t, i, at in src.parts(prefix + part):
            at = at - np.array([-2.5, 0, 0])
            t = t * [0.5, 1.0] + ([0.5, 0.0] if material == 1 else [0.0, 0.0])
            parts.append(((v + at) * SCALE - [0, 0.08, 0], n, t, i))
    write(ham / f"{name}.glb", join(parts))
images = pole_file.parent / "textures"
for kind, slot, q in (("renk", "diff", 88), ("normal", "nor_gl", 90), ("orm", "arm", 85)):
    pair(Image.open(images / f"modular_electricity_poles_pieces_{slot}_1k.jpg"), Image.open(images / f"modular_electricity_poles_{slot}_1k.jpg"), f"direk_{kind}.jpg", q)

# ---- Klima: paslı olan. Delikli ızgara saydam değil, koyu zemine çizilmiş çizgi olur.
air = Source(air_file)
parts = []
for material, v, n, t, i, at in air.parts("exterior_aircon_unit_rusted"):
    second = "02" in air.doc["materials"][material]["name"]
    parts.append((v, n, t * [0.5, 1.0] + ([0.5, 0.0] if second else [0.0, 0.0]), i))
    print("klima", air.doc["materials"][material]["name"], len(i) // 3, t.min(0), t.max(0))
write(ham / "klima.glb", join(parts))
images = air_file.parent / "textures"
load = lambda n: Image.open(images / f"exterior_aircon_unit_{n}_1k.jpg").convert("RGB")
grid = np.asarray(load("rusted_02_opacity"), float) / 255
arm = np.asarray(load("rusted_02_arm"), float) / 255
fin = (arm[:, :, 2:] > 0.25) * 1.0  # Metal kanatlar
plate = np.array([150, 149, 143]) * (0.75 + 0.35 * arm[:, :, 1:2]) * (1 - 0.62 * fin)
second = np.clip(plate * grid + np.array([14, 14, 14]) * (1 - grid), 0, 255).astype("uint8")
pair(load("rusted_01_diff"), Image.fromarray(second), "klima_renk.jpg", 88)
pair(load("rusted_01_nor_gl"), load("rusted_02_nor_gl"), "klima_normal.jpg", 90)
pair(load("rusted_01_arm"), Image.fromarray(np.dstack([np.full(arm.shape[:2], 255), arm[:, :, 1] * 255, fin[:, :, 0] * 120]).astype("uint8")), "klima_orm.jpg", 85)
