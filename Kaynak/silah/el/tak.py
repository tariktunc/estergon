"""Bulunan tutuşu (sağ el tutus/<silah>.npz, varsa sol el tutus/<silah>_sol.npz) silahın bütün hareketlerine yazar ve el kaydını çıkarır.

    python Kaynak/silah/el/tak.py [--kayit] <silah> ...

Varliklar/silah/<silah>.glb yenilenir; --kayit verilirse el/<silah>.npz de yazılır. Yeni silahların üretimi (../el.py) o kayıtları uydurur.
Elin silaha göre hareketi aynı kalır, yalnız tutuşu değişir. El tuttuğu yerden uzaklaşınca (şarjör, sürgü kolu, kapak) eski duruşa geçer.
Ateş hareketinin başında parmak tetiktedir, PRESS payından sonra ya da el sürgü koluna giderken bırakır.
Aynı dosyaya ikinci kez yazmak bir şey bozmaz. Kaydın ölçüsü: hareket başına kare sayısı ve kemik, parça başına (kare, yer + dörtlü).
"""
import json
import os
import struct
import sys

import numpy as np

from sahne import HERE, OUT, Gun, worn
from glb import between, ease, quaternion

PRESS = 0.55, 0.40  # Tetiğin bırakılmaya başladığı an ve bırakma süresi, ateş hareketinin payı olarak


def bake(gun, grip, side="R"):
    """Tutuşun bütün hareketlerdeki izleri: {hareket: {kemik: (kare, 4, 4)}}."""
    inverse, own = np.linalg.inv, [b for b in gun.bones if "_" + side in b]
    root, idle, new, out = "DEF-hand_" + side, gun.posed(), worn(gun, grip, side), {}
    press = dict(zip(map(str, grip["names"]), grip["press"])) if "press" in grip else {}
    old_hand, new_hand = idle[gun.at[root]], new[gun.at[root]]
    for clip in gun.clips:
        times = gun.times(clip)
        old = {b: np.stack([gun.track(b, clip, t) for t in times]) for b in own}
        hand = old[root]
        away = ease((np.linalg.norm(hand[:, :3, 3] - old_hand[:3, 3], axis=1) - 0.005) / 0.05)
        mixed = (lambda a, b: between(a, b, away)) if away.max() > 0 else (lambda a, b: a)
        moved, tracks = mixed(hand @ inverse(old_hand) @ new_hand, hand), out.setdefault(clip, {})
        for bone in own:
            before, after = inverse(old_hand) @ idle[gun.at[bone]], inverse(new_hand) @ new[gun.at[bone]]
            bent = inverse(hand) @ old[bone]
            if "arm" in bone:
                tracks[bone] = moved @ after
            elif clip == "Fire" and bone in press and "f_index" in bone:
                tracks[bone] = moved @ mixed(between(after, inverse(new_hand) @ press[bone], 1 - ease((times / times[-1] - PRESS[0]) / PRESS[1])), bent)
            else:
                tracks[bone] = moved @ mixed(after @ inverse(before) @ bent, bent)
    return out


def rewrite(gun, tracks, path):
    """Verilen izleri değiştirip dosyayı yazar; izler hareketin bütün karelerindedir."""
    extra = Extra(gun)
    for clip in gun.info["animations"]:
        fresh, times = tracks.get(clip["name"], {}), gun.times(clip["name"]).astype(np.float32)
        still, moving = extra.add(times[:1], "SCALAR", True), extra.add(times, "SCALAR", True)
        channels, samplers = [], []
        for channel in clip["channels"]:
            if gun.names[channel["target"]["node"]] not in fresh:
                samplers.append(clip["samplers"][channel["sampler"]])
                channels.append({"target": channel["target"]})
        for bone, track in fresh.items():
            for name, values, shape in (("translation", track[:, :3, 3], "VEC3"), ("rotation", quaternion(track[:, :3, :3]), "VEC4")):
                constant = np.ptp(values, axis=0).max() < 2e-5
                samplers.append({"input": still if constant else moving, "output": extra.add(values[:1] if constant else values, shape)})
                channels.append({"target": {"node": gun.names.index(bone), "path": name}})
        clip["samplers"], clip["channels"] = samplers, [c | {"sampler": k} for k, c in enumerate(channels)]
    extra.save(path)


class Extra:
    """Dosyaya eklenen sayılar; save kullanılmayan eskileri atar."""

    def __init__(self, gun):
        self.gun, self.accessors, self.data = gun, [dict(a) for a in gun.info["accessors"]], {}

    def add(self, values, shape, bounds=False, kind=np.float32):
        values = np.ascontiguousarray(values, kind)
        a = {"componentType": 5126 if kind is np.float32 else 5125, "count": len(values), "type": shape}
        if bounds:
            a |= {"min": np.atleast_1d(values.min(0)).tolist(), "max": np.atleast_1d(values.max(0)).tolist()}
        self.accessors.append(a)
        self.data[len(self.accessors) - 1] = values.tobytes()
        return len(self.accessors) - 1

    def save(self, path):
        info, blob, places, kept, views = self.gun.info, bytearray(), {}, [], []

        def use(k):
            if k not in places:
                raw = self.data[k] if k in self.data else np.ascontiguousarray(self.gun.read(k)).tobytes()
                kept.append({n: v for n, v in self.accessors[k].items() if n != "byteOffset"} | {"bufferView": len(views)})
                views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(raw)})
                blob.extend(raw + bytes(-len(raw) % 4))
                places[k] = len(kept) - 1
            return places[k]

        for mesh in info["meshes"]:
            for p in mesh["primitives"]:
                p["attributes"], p["indices"] = {n: use(k) for n, k in p["attributes"].items()}, use(p["indices"])
        for skin in info["skins"]:
            skin["inverseBindMatrices"] = use(skin["inverseBindMatrices"])
        for clip in info["animations"]:
            clip["samplers"] = [s | {"input": use(s["input"]), "output": use(s["output"])} for s in clip["samplers"]]
        info |= {"accessors": kept, "bufferViews": views, "buffers": [{"byteLength": len(blob)}]}
        text = json.dumps(info, separators=(",", ":"), ensure_ascii=False).encode()
        text += b" " * (-len(text) % 4)
        with open(path, "wb") as f:
            f.write(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + len(blob)) + struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(blob), b"BIN\0") + blob)


def record(gun):
    """El kaydı: {"kemik": adlar, "bag": bağlama duruşu, "<hareket>/kare": sayı, "<hareket>/<düğüm>": (kare, yer + dörtlü)}."""
    out = {"kemik": np.array(gun.bones), "bag": np.linalg.inv(gun.inverse).astype(np.float32)}
    for clip, tracks in gun.clips.items():
        out[f"{clip}/kare"] = np.array(max(len(v) for t in tracks.values() for _, v in t.values()))
        for node, t in tracks.items():
            both = [t["translation"][1], t["rotation"][1]]
            count = max(map(len, both))
            out[f"{clip}/{node}"] = np.concatenate([np.broadcast_to(v, (count, v.shape[1])) for v in both], 1).astype(np.float32)
    return out


def main():
    for name in [a for a in sys.argv[1:] if a != "--kayit"]:
        for side, end in (("R", ""), ("L", "_sol")):
            if os.path.exists(f"{HERE}tutus/{name}{end}.npz"):
                gun = Gun(OUT + name + ".glb")
                rewrite(gun, bake(gun, np.load(f"{HERE}tutus/{name}{end}.npz"), side), OUT + name + ".glb")
        if "--kayit" in sys.argv:
            np.savez_compressed(f"{HERE}{name}.npz", **record(Gun(OUT + name + ".glb")))
        print(name)


if __name__ == "__main__":
    main()
