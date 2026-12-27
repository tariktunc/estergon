"""Silahın sağ el tutuşunu arar: el kabzayı ya da dipçik boynunu arkadan ve alttan sarar, işaret parmağı ateşe kadar gövdenin yanında düzdür.

    python Kaynak/silah/el/coz.py <silah> <tohum> [resim.jpg]      tutus/<silah>.npz; resim: el dört yandan

Bir iki dakika sürer; aynı silah birkaç tohumla denenir, resmine bakılıp en iyisi tak.py ile silaha yazılır. TARGETS yerleri gövdenin uzayındadır (metre).
Tutuş dosyası: names, bones (elin kemikleri), press (parmak tetikteyken aynı kemikler).
"""
import os
import sys

import cv2
import numpy as np

from otur import BENDS, LONG, MM, THUMB, Field, Hand, metal, search
from sahne import HERE, OUT, Gun, around, pose, turn, unit, worn

FORE = unit(np.array([-0.28, 0.30, -0.91]))  # Ön kol içeriden 17, aşağıdan 18 derece gelir.
# straight, press: işaret parmağı ucunun gövdenin yanındaki ve tetikteki yeri. web: başparmakla işaretin arası. wrist: aramanın başladığı bilek.
# fingers, across: elin parmak ve serçeden işarete yönü. thumb: başparmak ucunun yönü. back: elin sırtı. past: başparmak ucu bu x'i geçip sola aşar.
# roof: (z, y); elin z'den gerideki yanı y'yi geçmez, dipçiğin üstüne taşmaz.
NECK = dict(fingers=(-0.26, 0.16, -0.95), thumb=(-0.85, -0.42, -0.32), back=(0.96, 0.05, 0.25))
GRIP = dict(fingers=(-0.10, 0.10, -0.99), across=(-0.05, 0.98, 0.10), thumb=(-0.45, -0.45, -0.77), back=(0.95, 0, 0.30), past=-0.012)
TARGETS = {
    "pompali": NECK | dict(straight=(0.017, 0.005, -0.082), press=(0.003, -0.017, -0.083), web=(0, 0.025, 0.012), wrist=(0.036, -0.030, 0.085), across=(-0.10, 0.96, 0.10), past=-0.012, roof=(0.025, 0.010)),
    "tufek": NECK | dict(straight=(0.022, 0.012, -0.078), press=(0.004, -0.008, -0.092), web=(0, 0.027, 0.015), wrist=(0.040, -0.026, 0.095), across=(-0.10, 0.96, 0.05), past=-0.014, roof=(0.050, 0.030)),
    "keskin": NECK | dict(straight=(0.027, 0.024, -0.070), press=(0.001, 0, -0.073), web=(0, 0.024, 0.028), wrist=(0.040, -0.029, 0.108), across=(-0.10, 0.96, 0.05), past=-0.014, roof=(0.075, 0.030)),
    "karabina": GRIP | dict(straight=(0.013, -0.024, -0.050), press=(-0.002, -0.036, -0.032), web=(0, -0.024, 0.042), wrist=(0.014, -0.062, 0.115)),
    "makineli": dict(straight=(0.020, -0.016, -0.052)),  # Yalnız straight yazılıysa bugünkü el iyidir: kayıttaki işaret parmağı zaten tetiktedir.
    "tabanca": dict(straight=(0.018, -0.016, -0.050)),
    "agir": GRIP | dict(straight=(0.020, 0.044, -0.068), press=(-0.002, 0.022, -0.054), web=(0, 0.036, 0.010), wrist=(0.014, -0.002, 0.083)),
}
OPEN = np.r_[np.zeros(6), 5, 10, 0, 35, 45, 0, 38, 45, 0, 40, 45, 0, 0, 0, 0, 15, 15]  # Aramanın başı: bilek kayması (cm), dönmesi (0,1 radyan), parmak açıları
LOOSE = np.r_[np.full(3, 1.2), np.full(3, 2.0), np.tile([12, 14, 2], 4), 10, 10, 6, 12, 12]


def spun(v):
    a = np.linalg.norm(v)
    return np.eye(3) if a < 1e-9 else turn(v / a, a)


def angles(x):
    """Dizideki açılar; uç boğum orta boğumla birlikte bükülür."""
    return {f: (a, b, np.clip(b * 0.65, 0, 65), side) for f, (a, b, side) in zip(LONG, x[6:18].reshape(4, 3))} | {"thumb": tuple(x[18:23])}


class Search:
    def __init__(self, gun, target):
        self.gun, self.target, self.hand = gun, target, Hand(gun)
        wrist, y = np.array(target["wrist"]), unit(np.array(target["fingers"], float))
        self.surface = Field(metal(gun), wrist + (-0.10, -0.12, -0.24), wrist + (0.09, 0.10, 0.06))
        x = np.array(target["across"], float)
        x = unit(x - y * (x @ y))
        h = self.hand
        self.start = pose(np.stack([x, y, -np.cross(x, y)], 1) @ np.stack([h.across, h.along, h.back]), wrist)

    def bones(self, x):
        return self.hand.pose(pose(spun(x[3:6] * 0.1) @ self.start[:3, :3], self.start[:3, 3] + x[:3] * 0.01), angles(x))

    def cost(self, x, terms=False):
        t, h, a, bones = self.target, self.hand, angles(x), self.bones(x)
        skin, hand = h.skin(bones), bones["DEF-hand_R"]
        away = self.surface(skin)
        gap = lambda spots: np.clip(away[spots] - 0.5, 0, 25).mean()  # Yüzeyden boşluk
        tip = {f: skin[h.pad[f, 2]].mean(0) for f in h.chain}
        knuckle = lambda f, k: bones[h.chain[f][k]][:3, 3]
        over = lambda v, low, high: max(0, low - v, v - high) ** 2
        e = {"batma": 6 * np.mean(np.maximum(-away - 0.8, 0) ** 2) + 0.25 * np.maximum(-away - 1, 0).max(),
             "avuc": 1.4 * gap(h.palm),
             "parmak": sum(w * gap(h.pad[f, k]) for f in LONG[1:] for k, w in enumerate((0.12, 0.22, 0.45))),
             "bas": sum(w * gap(h.pad["thumb", k]) for k, w in enumerate((0.15, 0.4, 0.6))),
             "duz": 0.4 * np.linalg.norm(tip["f_index"] - t["straight"]) * MM + 0.01 * max(0, a["f_index"][1] - 15) ** 2}
        web = (knuckle("f_index", 0) + knuckle("thumb", 1)) / 2
        e["ag"] = 0.4 * max(0, np.linalg.norm(web - t["web"]) * MM - 16)
        bend = np.degrees(np.arccos(np.clip(FORE @ hand[:3, :3] @ h.along, -1, 1)))
        e["bilek"] = 0.03 * max(0, bend - 10) ** 2
        e["sinir"] = 0.05 * (sum(over(a[f][k], *BENDS[k]) for f in LONG for k in (0, 1, 3)) + sum(over(v, *limit) for v, limit in zip(a["thumb"], THUMB)))
        folded = [np.array(a[f][:2]) for f in LONG[1:]]  # Üç parmak birbirine yakın bükülür ve yelpaze gibi durur.
        e["sira"] = 0.0008 * sum((np.maximum(np.abs(p - q) - 6, 0) ** 2).sum() for p, q in zip(folded, folded[1:])) + 0.004 * sum((a[f][3] - fan) ** 2 for f, fan in zip(LONG, (2, 0, -2, -4)))
        e["bas_yon"] = 25 * max(0, 0.92 - unit(tip["thumb"] - skin[h.pad["thumb", 1]].mean(0)) @ unit(np.array(t["thumb"])))
        e["bas_asar"] = 0.8 * max(0, tip["thumb"][0] - t["past"]) * MM
        e["sirt"] = 25 * max(0, 0.93 - hand[:3, :3] @ h.back @ unit(np.array(t["back"])))
        if "roof" in t:
            e["tavan"] = 2 * np.maximum((skin[skin[:, 2] > t["roof"][0], 1] - t["roof"][1]) * MM, 0).mean()
        tight = lambda p, q, room: max(0, room - np.linalg.norm(p - q) * MM) ** 2  # Parmaklar birbirinin içine girmez.
        e["aralik"] = 0.06 * sum(tight(p, q, 18) for f, g in zip(LONG, LONG[1:]) for p, q in ((knuckle(f, 1), knuckle(g, 1)), (knuckle(f, 2), knuckle(g, 2)), (tip[f], tip[g])))
        e["aralik"] += 0.08 * sum(tight(p, q, 20) for p in (tip["thumb"], skin[h.pad["thumb", 1]].mean(0)) for f in LONG[:3] for q in (tip[f], skin[h.pad[f, 1]].mean(0)))
        if terms:
            print({k: round(float(v), 2) for k, v in e.items()}, f"bilek {bend:.0f}°, en derin {(-away).max():.1f} mm")
        return sum(e.values())

    def pressed(self, x, seed):
        """Yalnız işaret parmağı tetiğe iner."""
        return pointed(lambda turns: self.bones(np.r_[x[:6], turns, x[9:]]), self.hand, self.surface, self.target["press"], [(35, 40, 0), (15, 45, -9), (30, 20, 9), (0, 80, 0)], seed)


def pointed(bones, hand, surface, spot, starts, seed, flat=False):
    """İşaret parmağının ucunu spot noktasına götürür. bones: üç açıdan (kök, orta, yana) kemikler. flat: parmak bükülmez. Döner: kemikler, kalan uzaklık."""
    skin = hand.owned("f_index")

    def miss(a):
        return np.linalg.norm(hand.skin(bones(a))[hand.pad["f_index", 2]].mean(0) - spot) * MM

    def cost(a):
        deep = np.maximum(-surface(hand.skin(bones(a))[skin]) - 1, 0)
        return miss(a) + 2 * np.mean(deep ** 2) + flat * 0.05 * max(0, a[1] - 8) ** 2 + 0.05 * sum(max(0, low - v, v - high) ** 2 for v, (low, high) in zip(a, (BENDS[0], BENDS[1], BENDS[3])))

    best = min((search(cost, a, (12, 12, 4), 60, 10, seed) for a in starts), key=lambda found: found[0])[1]
    return bones(best), miss(best)


def held(gun, target, seed):
    """El baştan aranır. Döner: duruş, tetikteki duruş."""
    s = Search(gun, target)
    price, x = search(s.cost, OPEN, LOOSE, 260, 24, seed)
    print(f"ücret {price:.1f}")
    s.cost(x, terms=True)
    press, miss = s.pressed(x, seed)
    print(f"parmak tetiğe {miss:.0f} mm")
    return s.hand, s.bones(x), press


def kept(gun, target, seed):
    """El bugünkü yerinde kalır, yalnız işaret parmağı tetikten kalkıp gövdenin yanına uzanır."""
    hand, idle = Hand(gun), gun.posed()
    now = {b: idle[gun.at[b]] for b in hand.names}
    wrist = now["DEF-hand_R"][:3, 3]
    lifted = lambda a: now | {b: m for b, m in hand.pose(now["DEF-hand_R"], dict.fromkeys(LONG, (a[0], a[1], np.clip(a[1] * 0.65, 0, 65), a[2])) | {"thumb": (0,) * 5}).items() if "f_index" in b}
    bones, miss = pointed(lifted, hand, Field(metal(gun), wrist + (-0.08, -0.06, -0.22), wrist + (0.05, 0.07, 0)), target["straight"], [(5, 10, 0), (20, 5, 5), (0, 20, -5)], seed, flat=True)
    print(f"parmak ucu istenen yere {miss:.0f} mm")
    return hand, bones, now


def main():
    name, seed = sys.argv[1], int(sys.argv[2])
    gun, target = Gun(OUT + name + ".glb"), TARGETS[name]
    hand, bones, press = (held if "wrist" in target else kept)(gun, target, seed)
    grip = {"names": np.array(hand.names), "bones": np.stack([bones[b] for b in hand.names]), "press": np.stack([press[b] for b in hand.names])}
    os.makedirs(HERE + "tutus", exist_ok=True)
    np.savez(f"{HERE}tutus/{name}.npz", **grip)
    if len(sys.argv) > 3:
        cv2.imwrite(sys.argv[3], around(gun, worn(gun, grip), name))


if __name__ == "__main__":
    main()
