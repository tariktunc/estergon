"""Silah dosyasını (glb) okur, kollarla birlikte çizer. Çizici hızlı denemeler içindir; son karar oyundaki resimle verilir.

Her şey silahın gövdesinin uzayındadır (metre, sağ +X, yukarı +Y, ileri -Z). Göz görüntüsü oyundaki HipPose ve GunRig.Reach kuralını kullanır.
"""
import json
import os
import struct
import sys

import cv2
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/") + "/"
sys.path.insert(0, os.path.dirname(HERE[:-1]))
from glb import SIZES, TYPES, pose, rotation, shift, swing, turn, unit

OUT = os.path.abspath(HERE + "../../../Varliklar/silah").replace("\\", "/") + "/"
ARM = ("DEF-upper_arm", "DEF-upper_arm_001", "DEF-forearm", "DEF-forearm_001")
TINTS = {"govde": (150, 150, 155), "parca": (120, 140, 170), "kol_kumas": (150, 90, 45), "kol_eldiven": (75, 80, 90)}  # Mavi, yeşil, kırmızı
DOTS = np.random.default_rng(1).random((1 << 21, 2))  # Üçgenlerin üstüne serpilen noktaların payları
DOTS[DOTS.sum(1) > 1] = 1 - DOTS[DOTS.sum(1) > 1]


def named(bone, side):
    """Kemiğin o yandaki adı: DEF-forearm_001 -> DEF-forearm_R_001."""
    return f"{bone[:-4]}_{side}_001" if bone.endswith("_001") else f"{bone}_{side}"


class Gun:
    """Bir silah dosyası: parçaların ağları, kolların ağı ve bütün hareketler."""

    def __init__(self, path):
        data = open(path, "rb").read()
        size = struct.unpack("<I", data[12:16])[0]
        self.info, self.blob = json.loads(data[20:20 + size]), data[28 + size:]
        self.names = [n.get("name") for n in self.info["nodes"]]
        self.clips = {}
        for clip in self.info["animations"]:
            tracks = self.clips[clip["name"]] = {}
            for channel in clip["channels"]:
                s = clip["samplers"][channel["sampler"]]
                tracks.setdefault(self.names[channel["target"]["node"]], {})[channel["target"]["path"]] = self.read(s["input"])[:, 0].astype(float), self.read(s["output"]).astype(float)
        skin = self.info["skins"][0]
        self.bones = [self.names[k] for k in skin["joints"]]
        self.at = {b: i for i, b in enumerate(self.bones)}
        self.inverse = self.read(skin["inverseBindMatrices"]).reshape(-1, 4, 4).swapaxes(1, 2).astype(float)
        self.parts, self.arms = [], {}
        for name, node in zip(self.names, self.info["nodes"]):
            for p in self.info["meshes"][node["mesh"]]["primitives"] if "mesh" in node else ():
                mesh = {k: self.read(i) for k, i in p["attributes"].items()} | {"faces": self.read(p["indices"]).reshape(-1, 3).astype(int)}
                if name == "kollar":
                    self.arms[self.info["materials"][p["material"]]["name"]] = mesh
                else:
                    self.parts.append((name, mesh["POSITION"].astype(float), mesh["NORMAL"].astype(float), mesh["faces"]))

    def read(self, k):
        a = self.info["accessors"][k]
        wide = SIZES[a["type"]]
        return np.frombuffer(self.blob, TYPES[a["componentType"]], a["count"] * wide, self.info["bufferViews"][a["bufferView"]].get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, wide)

    def times(self, clip):
        """Hareketin karelerinin anları."""
        return max((times for tracks in self.clips[clip].values() for times, _ in tracks.values()), key=len)

    def track(self, node, clip="Idle", t=0.0):
        """Düğümün o andaki yeri. Oyun da kareler arasını böyle doldurur."""
        rest = self.info["nodes"][self.names.index(node)]
        now = {"translation": np.array(rest.get("translation", (0, 0, 0)), float), "rotation": np.array(rest.get("rotation", (0, 0, 0, 1)), float)}
        for path, (times, values) in self.clips[clip].get(node, {}).items():
            now[path] = np.array([np.interp(t, times, v) for v in values.T])
        return pose(rotation(now["rotation"]), now["translation"])

    def posed(self, clip="Idle", t=0.0):
        return np.stack([self.track(b, clip, t) for b in self.bones])

    def scene(self, bones, view=np.eye(4), clip="Idle", t=0.0):
        """Çizilecek ağlar: (nokta, normal, üçgen, renk). bones, view ile aynı uzaydadır; kollar listenin sonundadır."""
        out = []
        for name, points, normals, faces in self.parts:
            m = view if name == "govde" else view @ self.track(name, clip, t)
            out.append((points @ m[:3, :3].T + m[:3, 3], normals @ m[:3, :3].T, faces, TINTS["govde" if name == "govde" else "parca"]))
        skin = bones @ self.inverse
        for name, mesh in self.arms.items():
            m = np.einsum("nk,nkij->nij", mesh["WEIGHTS_0"], skin[mesh["JOINTS_0"].astype(int)])
            out.append((np.einsum("nij,nj->ni", m[:, :3, :3], mesh["POSITION"]) + m[:, :3, 3], unit(np.einsum("nij,nj->ni", m[:, :3, :3], mesh["NORMAL"])), mesh["faces"], TINTS[name]))
        return out


def worn(gun, grip, side="R"):
    """Duruş karesi, bir eli verilen tutuşla değişmiş; kol elin arkasına dizilir. grip: {"names", "bones"}."""
    bones, bind = gun.posed(), np.linalg.inv(gun.inverse)
    for name, m in zip(grip["names"], grip["bones"]):
        bones[gun.at[str(name)]] = m
    hand = bones[gun.at["DEF-hand_" + side]]
    moved = hand @ np.linalg.inv(bind[gun.at["DEF-hand_" + side]])
    arm = [gun.at[named(b, side)] for b in ARM]
    wrist, elbow = hand[:3, 3], (moved @ bind[arm[2]])[:3, 3]
    lean = shift(wrist) @ pose(swing(unit(wrist - elbow), FORE[side][0]), np.zeros(3)) @ shift(-wrist)
    bones[arm] = lean @ moved @ bind[arm]
    return bones


# ------------------------------------------------------------------ Oyuncunun gözü

FORE = {"R": (unit(np.array([-0.28, 0.30, -0.91])), 0.26), "L": (unit(np.array([0.38, 0.45, -0.81])), 0.87)}  # GunRig.Reach: ön kolun yönü ve bileğin en çok bükülmesi
UPPER = np.array([-0.20, 0.35, 0.90])


def axes(forward, side):
    f = unit(np.asarray(forward, float))
    up = unit(np.cross(f, side))
    return np.stack([f, np.cross(up, f), up], 1)


def hip(muzzle, hold, goal, fov=54):
    """HipPose: namlu ucunu ekranda (x, y) yüzdesine, hold noktasını gözden right, down, ahead santimetreye getiren duruş (gövdeden göze)."""
    x, y, right, down, ahead, roll = goal
    tall = np.tan(np.radians(fov / 2))
    ray, place, way = unit(np.array([(x / 50 - 1) * tall * 16 / 9, (1 - y / 50) * tall, -1])), np.array([right, -down, -ahead]) / 100, np.asarray(muzzle, float) - hold
    near = ray @ place
    aimed = unit(ray * (near + np.sqrt(max(0, near * near - place @ place + way @ way))) - place)
    return pose(turn(aimed, np.radians(-roll)) @ axes(aimed, (1, 0, 0)) @ axes(way, (1, 0, 0)).T, place) @ shift(-np.asarray(hold, float))


def reach(gun, bones):
    """Kolları oyundaki gibi büker: el yerinde kalır, ön kol ve üst kol yönünü alır. bones gözün uzayındadır."""
    bones = bones.copy()
    for side, (way, most) in FORE.items():
        pairs = [[gun.at[named(b, side)] for b in ARM[k:k + 2]] for k in (0, 2)]
        shoulder, elbow, wrist = bones[pairs[0][0], :3, 3].copy(), bones[pairs[1][0], :3, 3].copy(), bones[gun.at[f"DEF-hand_{side}"], :3, 3].copy()
        palm = unit(bones[gun.at[f"DEF-f_middle_01_{side}"], :3, 3] - wrist)
        bend = np.arccos(np.clip(way @ palm, -1, 1))
        if bend > most:
            way = turn(np.cross(way, palm), bend - most) @ way
        bent = wrist - way * np.linalg.norm(elbow - wrist)
        root = bent + unit(UPPER * (1 if side == "R" else -1, 1, 1)) * np.linalg.norm(shoulder - elbow)
        for pair, a, b, c, d in ((pairs[0], shoulder, elbow, root, bent), (pairs[1], elbow, wrist, bent, wrist)):
            bones[pair] = shift(c) @ pose(swing(unit(b - a), unit(d - c)), np.zeros(3)) @ shift(-a) @ bones[pair]
    return bones


# ------------------------------------------------------------------ Çizim

def look(at, eye, up=(0, 1, 0)):
    """eye noktasından at noktasına bakan göz."""
    back = unit(np.asarray(eye, float) - at)
    side = unit(np.cross(up, back))
    r = np.stack([side, np.cross(back, side), back])
    return pose(r, -r @ eye)


def draw(scene, view=np.eye(4), fov=54, tall=540, near=0.05, dense=3.0):
    """Ağları nokta serperek çizer. Döner: resim ve her noktada görünen ağın sırası (boşta -1)."""
    wide, scale = tall * 16 // 9, np.tan(np.radians(fov / 2))
    flat = lambda p, z: np.stack([(p[:, 0] / z / scale * 9 / 16 + 1) * wide / 2, (1 - p[:, 1] / z / scale) * tall / 2], 1)
    spots, depths, kinds, colors = [], [], [], []
    for k, (points, normals, faces, tint) in enumerate(scene):
        points, normals = points @ view[:3, :3].T + view[:3, 3], normals @ view[:3, :3].T
        s = flat(points, np.maximum(-points[:, 2], near)).clip(-wide, 2 * wide)[faces]
        u, v = s[:, 1] - s[:, 0], s[:, 2] - s[:, 0]
        seen = ((-points[faces][:, :, 2]).max(1) > near) & (s.min(1) < (wide, tall)).all(1) & (s.max(1) > 0).all(1)
        count = np.where(seen, np.minimum(np.ceil(np.abs(u[:, 0] * v[:, 1] - u[:, 1] * v[:, 0]) / 2 * dense) + 2, 400000), 0).astype(int)
        face = faces[np.repeat(np.arange(len(faces)), count)]
        share = DOTS[np.arange(len(face)) % len(DOTS)]
        share = np.concatenate([1 - share.sum(1, keepdims=True), share], 1)[..., None]
        p, n = (points[face] * share).sum(1), unit((normals[face] * share).sum(1))
        front = -p[:, 2] > near
        p, n = p[front], n[front]
        xy = np.floor(flat(p, -p[:, 2])).astype(int)
        inside = ((xy >= 0) & (xy < (wide, tall))).all(1)
        light = 0.55 + 0.45 * n[inside] @ unit(np.array([-0.4, 0.8, 0.5])) + 0.25 * np.maximum(n[inside] @ unit(np.array([0.8, 0.1, 0.4])), 0)
        spots.append(xy[inside, 1] * wide + xy[inside, 0])
        depths.append(-p[inside, 2])
        kinds.append(np.full(inside.sum(), k))
        colors.append(np.clip(np.array(tint) * light[:, None], 0, 255))
    spots, depths, kinds, colors = map(np.concatenate, (spots, depths, kinds, colors))
    order = np.lexsort((depths, spots))
    first = order[np.unique(spots[order], return_index=True)[1]]
    image, kind = np.full((tall * wide, 3), 225, np.uint8), np.full(tall * wide, -1)
    image[spots[first]], kind[spots[first]] = colors[first], kinds[first]
    return cv2.medianBlur(image.reshape(tall, wide, 3), 3), kind.reshape(tall, wide)


def titled(image, text):
    return cv2.putText(image.copy(), text, (8, 24), 0, 0.7, (0, 0, 0), 2)


def around(gun, bones, text="", clip="Idle", t=0.0):
    """Sağ el dört yandan: sağ, sol, üst, arka."""
    bones = bones.copy()
    bones[[i for b, i in gun.at.items() if "_L" in b], 1, 3] -= 5  # Sol el görüşü kapatmasın.
    at = bones[gun.at["DEF-hand_R"], :3, 3] + (-0.02, -0.01, -0.07)
    scene = gun.scene(bones, clip=clip, t=t)
    return np.hstack([titled(draw(scene, look(at, at + np.array(way), up), 27, dense=4)[0][:, 130:830], f"{text} {name}")
                      for name, way, up in (("sag", (0.6, 0.1, 0), (0, 1, 0)), ("sol", (-0.6, 0.1, 0), (0, 1, 0)), ("ust", (0, 0.6, 0), (0, 0, -1)), ("arka", (0.05, 0.35, 0.5), (0, 1, 0)))])
