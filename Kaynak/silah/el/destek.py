"""Tabancada destek elini (sol) arar: parmaklar sağ elin parmaklarını önden sarar, başparmak gövdenin yanında ileri uzanır.

    python Kaynak/silah/el/destek.py <tohum> [resim.jpg]      tutus/tabanca_sol.npz; resim: iki el altı yandan

Önce sağ el bitmiş olmalıdır. Sonuç tak.py ile silaha yazılır.
"""
import sys

import cv2
import numpy as np

from coz import LOOSE, angles, spun
from otur import BENDS, FINGERS, LONG, MM, THUMB, Field, Hand, metal, search
from sahne import FORE, HERE, OUT, TINTS, Gun, draw, look, pose, reach, titled, unit, worn

WRIST, ALONG, BACK = (-0.050, -0.090, 0.075), (0.42, -0.22, -0.88), (-0.93, -0.05, 0.36)  # Bileğin başladığı yer, elin parmak yönü ve sırtı
TIP, AHEAD = (-0.021, -0.012, -0.036), unit(np.array([0.12, 0, -0.99]))  # Başparmağın ucu ve yönü
GUARD = (-0.012, -0.048, -0.056), (0.012, -0.016, -0.006)  # Tetik korkuluğu: içi dolu sayılır, destek eli oraya girmez
SLIDE, UNDER = -0.006, -0.0485  # El sürgünün, işaret parmağı korkuluğun altında kalır (y)
OPEN = np.r_[np.zeros(6), 35, 45, 0, 38, 45, 0, 40, 45, 0, 42, 45, 0, 0, 0, 0, 10, 10]


def block(low, high):
    """Dolu kutu: nokta, normal, üçgen."""
    points, normals, ends = [], [], np.array([low, high])
    for axis in range(3):
        u, v = [k for k in range(3) if k != axis]
        for side in (0, 1):
            face = np.zeros((4, 3))
            face[:, axis], face[:, u], face[:, v] = ends[side, axis], ends[[0, 1, 1, 0], u], ends[[0, 0, 1, 1], v]
            points.append(face)
            normals.append(np.tile(np.eye(3)[axis] * (2 * side - 1), (4, 1)))
    return np.concatenate(points), np.concatenate(normals), (np.arange(6)[:, None, None] * 4 + [(0, 1, 2), (0, 2, 3)]).reshape(-1, 3)


class Support:
    def __init__(self, gun):
        self.hand = h = Hand(gun, "L")
        glove = gun.arms["kol_eldiven"]
        points, normals, faces, _ = next(m for m in gun.scene(gun.posed()) if m[3] == TINTS["kol_eldiven"])
        right = (glove["WEIGHTS_0"] * np.array(["_R" in b for b in gun.bones])[glove["JOINTS_0"].astype(int)]).sum(1) > 0.5
        self.surface = Field([*metal(gun), (points, normals, faces[right[faces].all(1)]), block(*GUARD)], (-0.10, -0.16, -0.12), (0.07, 0.03, 0.12))
        y, z = unit(np.array(ALONG)), np.array(BACK)
        z = unit(z - y * (z @ y))
        self.start = pose(np.stack([np.cross(y, z), y, z], 1) @ np.stack([h.across, h.along, h.back]), WRIST)
        self.index = h.owned("f_index")

    def bones(self, x):
        return self.hand.pose(pose(spun(x[3:6] * 0.1) @ self.start[:3, :3], self.start[:3, 3] + x[:3] * 0.01), angles(x))

    def cost(self, x):
        h, a, bones = self.hand, angles(x), self.bones(x)
        skin, hand = h.skin(bones), bones[h.root][:3, :3]
        away = self.surface(skin)
        gap = lambda spots: np.clip(away[spots] - 0.5, 0, 25).mean()
        over = lambda v, low, high: max(0, low - v, v - high) ** 2
        tight = lambda p, q: max(0, 18 - np.linalg.norm(p - q) * MM) ** 2
        tip, knuckle = {f: skin[h.pad[f, 2]].mean(0) for f in FINGERS}, lambda f, k: bones[h.chain[f][k]][:3, 3]
        out = 6 * np.mean(np.maximum(-away - 0.8, 0) ** 2) + 0.25 * np.maximum(-away - 1, 0).max()  # Yüzeye girmez
        out += 1.2 * gap(h.palm) + sum(w * gap(h.pad[f, k]) for f in LONG for k, w in enumerate((0.15, 0.3, 0.4))) + sum(w * gap(h.pad["thumb", k]) for k, w in enumerate((0.1, 0.3, 0.5)))  # Boşta kalmaz
        out += 0.25 * np.linalg.norm(tip["thumb"] - TIP) * MM + 25 * max(0, 0.95 - unit(tip["thumb"] - skin[h.pad["thumb", 1]].mean(0)) @ AHEAD)
        out += 0.05 * (sum(over(a[f][k], *BENDS[k]) for f in LONG for k in (0, 1, 3)) + sum(over(v, *limit) for v, limit in zip(a["thumb"], THUMB)))
        folded = [np.array(a[f][:2]) for f in LONG]
        out += 0.0012 * sum((np.maximum(np.abs(p - q) - 6, 0) ** 2).sum() for p, q in zip(folded, folded[1:])) + 0.004 * sum((a[f][3] - fan) ** 2 for f, fan in zip(LONG, (2, 0, -2, -4)))
        out += 0.06 * sum(tight(p, q) for f, g in zip(LONG, LONG[1:]) for p, q in ((knuckle(f, 1), knuckle(g, 1)), (knuckle(f, 2), knuckle(g, 2)), (tip[f], tip[g])))
        out += 25 * max(0, 0.93 - hand @ h.back @ unit(np.array(BACK))) + 0.02 * max(0, np.degrees(np.arccos(np.clip(FORE["L"][0] @ hand @ h.along, -1, 1))) - 20) ** 2
        crossing = skin[self.index & (skin[:, 0] > -0.014), 1]
        return out + 2 * np.maximum((skin[:, 1] - SLIDE) * MM, 0).mean() + 0.8 * max(0, (crossing.max(initial=UNDER) - UNDER) * MM)


def main():
    gun = Gun(OUT + "tabanca.glb")
    s = Support(gun)
    price, x = search(s.cost, OPEN, LOOSE, 240, 24, int(sys.argv[1]))
    bones = s.bones(x)
    grip = {"names": np.array(s.hand.names), "bones": np.stack([bones[b] for b in s.hand.names])}
    print(f"ücret {price:.1f}, en derin {-s.surface(s.hand.skin(bones)).min():.1f} mm")
    np.savez(HERE + "tutus/tabanca_sol.npz", **grip)
    if len(sys.argv) > 2:
        scene, at = gun.scene(reach(gun, worn(gun, grip, "L"))), np.array((0, -0.05, 0))
        shots = [titled(draw(scene, look(at, at + np.array(way), up), 26, dense=4)[0][:, 130:830], name) for name, way, up in (
            ("sol", (-0.6, 0.1, 0), (0, 1, 0)), ("on", (-0.35, 0.15, -0.45), (0, 1, 0)), ("ust", (0, 0.6, 0), (0, 0, -1)),
            ("arka", (-0.05, 0.3, 0.5), (0, 1, 0)), ("alt", (-0.1, -0.6, -0.05), (0, 0, -1)), ("sag", (0.6, 0.05, -0.1), (0, 1, 0)))]
        cv2.imwrite(sys.argv[2], np.vstack([np.hstack(shots[:3]), np.hstack(shots[3:])]))


if __name__ == "__main__":
    main()
