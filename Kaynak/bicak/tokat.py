"""Tokadın modeli: oyundaki bıçağın kollarından sağ kolu alır, elindeki bıçağı bırakır, parmaklarını açıp bitiştirir. Doku gerekmez;
kol ile eldiven takımın renklerini oyunda alır. Eldiven ya da kol değişince yeniden çalıştırılır.

    python Kaynak/bicak/tokat.py

Varliklar/silah/tokat.glb yazılır. "Fire" kaydı vuran dümdüz eldir, ötekilerde el gevşektir; kolun gidişini oyun hesaplar (Kod/Slap.cs).
"""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.dirname(HERE)]
from glb import Reader, Writer, pose, turn, unit

ROOT = os.path.abspath(os.path.join(HERE, "..", "..")) + "/"
SOURCE, PATH = "Varliklar/silah/bicak.glb", "Varliklar/silah/tokat.glb"
FINGERS = ("f_index", "f_middle", "f_ring", "f_pinky")
# Bilekten parmaklara ve avucun baktığı yön, gövdenin uzayında: el öne ve biraz yukarı uzanır, avuç soldadır (Kod/Slap.cs aynısını yazar).
WAY, PALM = unit(np.array([0.0, 0.40, -0.92])), np.array([-1.0, 0.0, 0.0])
# Boğumların duruşu: her birinde (avuca doğru bükülüş, başparmak yanına açı), derece; ölçü bilekten parmak köklerine giden yöndür.
LOOSE = {"f_index": ((8, -7), (14, -9), (16, -9)), "f_middle": ((10, -6), (18, -7), (22, -7)), "f_ring": ((12, -2), (22, -3), (26, -3)),
         "f_pinky": ((15, 9), (24, 6), (28, 5)), "thumb": ((24, 22), (20, 10), (22, -4))}
FLAT = {"f_index": ((3, -7), (6, -9), (8, -9)), "f_middle": ((2, -6), (6, -7), (9, -7)), "f_ring": ((3, -2), (8, -3), (11, -3)),
        "f_pinky": ((5, 9), (10, 6), (14, 5)), "thumb": ((18, 12), (12, 0), (10, -6))}
# Silah listesindeki siluet (golge.py): küçük resimde el olduğu anlaşılsın diye parmaklar ayrıktır.
SPREAD = {"f_index": ((0, 7), (0, 6), (0, 6)), "f_middle": ((0, -1), (0, -1), (0, -1)), "f_ring": ((0, -9), (0, -9), (0, -9)),
          "f_pinky": ((0, -19), (0, -18), (0, -17)), "thumb": ((10, 40), (6, 36), (4, 32))}


def frame(way, side):
    """Kod/Rig.cs içindeki Frame: ilk eksen way, ikincisi side'a yakın."""
    way = unit(way)
    normal = unit(np.cross(way, side))
    return np.stack([way, np.cross(normal, way), normal], -1)


def hand(bind, fingers):
    """Sağ kolun kemikleri dinlenme duruşunda, parmakları istenen açılarda: {kemik: duruş} ve elin eksenleri."""
    at = lambda name: bind[f"DEF-{name}_R"][:3, 3]
    way = unit(np.mean([at(f"{f}_01") for f in FINGERS], 0) - at("hand"))
    palm = unit(np.cross(at("f_index_01") - at("f_pinky_01"), way))
    hinge = unit(np.cross(way, palm))

    def bent(curl, aside):
        """way yönünü bu açılara çeviren dönüş."""
        return turn(hinge, curl) @ turn(palm, -aside)

    out = {b: m.copy() for b, m in bind.items() if b.endswith("_R") or "_R_" in b}
    for finger, wanted in fingers.items():
        names = [f"DEF-{finger}_0{k}_R" for k in (1, 2, 3)]
        root = bind[names[0]][:3, 3]
        for k, (curl, aside) in enumerate(wanted):
            old = bind[names[k]]
            v = unit(old[:3, 1])  # Kemiğin ikinci ekseni boyuncadır.
            move = bent(np.radians(curl), np.radians(aside)) @ bent(np.arctan2(v @ palm, v @ way), np.arcsin(v @ hinge)).T
            out[names[k]] = pose(move @ old[:3, :3], root)
            if k < 2:
                root = root + move @ (bind[names[k + 1]][:3, 3] - old[:3, 3])
    return out, way, palm


def shadow():
    """Ayrık parmaklı elin üçgenleri, elin sırtından bakınca: parmaklar sağda, başparmak yukarıda (y aşağı artar)."""
    file = Reader(ROOT + SOURCE)
    skin = file.info["skins"][0]
    bones = [file.names[k] for k in skin["joints"]]
    inverse = file.data(skin["inverseBindMatrices"]).reshape(-1, 4, 4).swapaxes(1, 2).astype(float)
    arm, way, palm = hand(dict(zip(bones, np.linalg.inv(inverse))), SPREAD)
    move = np.stack([arm.get(b, np.eye(4)) @ i for b, i in zip(bones, inverse)])
    glove = next(m for name, m in file.mesh("kollar") if name == "kol_eldiven")
    mine = (glove.weights * np.array([b in arm for b in bones])[glove.joints.astype(int)]).sum(1) > 0.5
    points = np.einsum("nk,nkij,nj->ni", glove.weights, move[glove.joints.astype(int)], np.c_[glove.points, np.ones(len(glove.points))])[:, :3]
    return np.stack([points @ way, -points @ unit(np.cross(way, palm))], -1)[glove.faces[mine[glove.faces].all(1)]]


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    from hazirla import SCENE
    file = Reader(ROOT + SOURCE)
    skin = file.info["skins"][0]
    bones = [file.names[k] for k in skin["joints"]]
    inverse = file.data(skin["inverseBindMatrices"]).reshape(-1, 4, 4).swapaxes(1, 2).astype(float)
    bind = dict(zip(bones, np.linalg.inv(inverse)))
    clips = {a["name"]: file.clip(a) for a in file.info["animations"]}
    wrist = clips["Idle"]["DEF-hand_R"][0][:3, 3]  # Bilek bıçağınkiyle aynı yerdedir: kolun boyu değişmez.

    arms = {}
    for flat in (False, True):
        arm, way, palm = hand(bind, FLAT if flat else LOOSE)
        r = frame(WAY, PALM) @ frame(way, palm).T
        move = pose(r, wrist - r @ bind["DEF-hand_R"][:3, 3])
        arms[flat] = {b: move @ m for b, m in arm.items()}

    # Sol kol hiç görünmez, üçgenleri yazılmaz.
    right = np.array([b in arms[False] for b in bones])
    surfaces = []
    for name, m in file.mesh("kollar"):
        mine = (m.weights * right[m.joints.astype(int)]).sum(1) > 0.5
        surfaces.append((name, m.part(np.where(mine[m.faces].all(1))[0])))

    out = Writer()
    body = out.node("govde")
    root = out.node("kol", body)
    joints = {b: out.node(b, root) for b in bones}
    out.info["skins"] = [{"joints": list(joints.values()), "inverseBindMatrices": out.data(inverse.swapaxes(1, 2).reshape(-1, 16), np.float32, "MAT4")}]
    out.node("kollar", body, skin=0, mesh=out.mesh("kollar", surfaces))
    for name in ("Idle", "Walk", "Run", "Aim", "Draw", "Fire"):
        clip = clips["Idle" if name == "Fire" else name]
        count = 2 if name == "Fire" else len(clip["govde"])
        still = lambda m: np.broadcast_to(m, (count, 4, 4))
        out.clip(name, {body: clip["govde"][:count]} | {node: still(arms[name == "Fire"].get(b, clip[b][0])) for b, node in joints.items()})
    out.save(ROOT + PATH)
    if not os.path.exists(ROOT + PATH + ".import"):
        with open(ROOT + PATH + ".import", "w", encoding="utf-8", newline="\n") as f:
            f.write(SCENE.format(path=PATH))

    glove = next(m for name, m in surfaces if name == "kol_eldiven")
    chain = np.stack([arms[True].get(b, np.eye(4)) @ i for b, i in zip(bones, inverse)])
    points = np.einsum("nk,nkij,nj->ni", glove.weights, chain[glove.joints.astype(int)], np.c_[glove.points, np.ones(len(glove.points))])[:, :3]
    tip = points[((points - wrist) @ WAY).argmax()]
    print("bilek", wrist.round(4), "uç", tip.round(4), "üçgen", sum(len(m.faces) for _, m in surfaces), "boyut", os.path.getsize(ROOT + PATH) // 1024, "KB")


if __name__ == "__main__":
    main()
