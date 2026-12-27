"""Oyundaki tabancanın hareketlerinden el kaydı çıkarır: el/tabanca.npz.

    python -I Kaynak/silah/kayit.py

Kayıt iskeletin kemiklerini ve oynayan parçaları taşır, kolun ağını taşımaz: kol.npz değişince yalnız uret.py yeniden çalıştırılır.
Eski kaydın iki kusuru burada düzelir: destek eli kabzanın önünde yumruk olmaz, sağ elin parmaklarını sarar ve başparmağı ileri yatar;
sürgü namlunun önünden değil arkasındaki tırtıklardan çekilir, dolu şarjörde el sürgüye hiç uğramaz.
"""
import json
import os
import struct
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from el import FINGERS, HERE
from glb import SIZES, TYPES, between, ease, pose, quaternion, rotation, shift, swing, turn, unit

# Destek elinin eski duruştan farkı: bileğin kayması (metre), yatışı, parmakların açılışı ve başparmağın üç boğumunun yönü.
MOVE, ROLL = (-0.011, 0.018, 0.026), 8
CURLS = {"f_index": -20, "f_middle": -34, "f_ring": -36, "f_pinky": -32}
THUMB = [(-0.28, 0.25, -0.93), (0.20, 0.02, -0.98), (0.42, -0.05, -0.91)]
RACK = (-0.002, 0.008, 0.118)  # Sürgüyü önden tutan elin arkadaki tırtıklara kayması
PULL = 0.004  # Kilitli sürgü bırakılmadan önce bu kadar daha çekilir


def record(path):
    """{"kemik": adlar, "bag": bağlama duruşu, "<hareket>/kare": sayı, "<hareket>/<düğüm>": (kare, yer + dörtlü)}"""
    data = open(path, "rb").read()
    size = struct.unpack("<I", data[12:16])[0]
    info, blob = json.loads(data[20:20 + size]), data[28 + size:]

    def read(k):
        a = info["accessors"][k]
        wide = SIZES[a["type"]]
        return np.frombuffer(blob, TYPES[a["componentType"]], a["count"] * wide, info["bufferViews"][a["bufferView"]]["byteOffset"]).reshape(-1, wide)

    names, skin = [n["name"] for n in info["nodes"]], info["skins"][0]
    out = {"kemik": np.array([names[j] for j in skin["joints"]]),
           "bag": np.linalg.inv(read(skin["inverseBindMatrices"]).reshape(-1, 4, 4).swapaxes(1, 2).astype(float)).astype(np.float32)}
    for clip in info["animations"]:
        tracks = {}
        for channel in clip["channels"]:
            tracks.setdefault(names[channel["target"]["node"]], {})[channel["target"]["path"]] = read(clip["samplers"][channel["sampler"]]["output"])
        for node, t in tracks.items():
            count = max(len(t["translation"]), len(t["rotation"]))
            out[f"{clip['name']}/{node}"] = np.concatenate([np.broadcast_to(t[k], (count, w)) for k, w in (("translation", 3), ("rotation", 4))], 1).astype(np.float32)
        out[f"{clip['name']}/kare"] = np.array(max(len(v) for t in tracks.values() for v in t.values()))
    return out


def matrices(v):
    return pose(rotation(v[:, 3:].astype(float)), v[:, :3].astype(float))


def tracks(m):
    return np.concatenate([m[:, :3, 3], quaternion(m[:, :3, :3])], 1).astype(np.float32)


def support(hand):
    """Sol elin (tek kare) kabzayı saran duruşu."""
    wrist = hand["DEF-hand_L"][0, :3, 3]
    out = {b: shift(wrist + MOVE) @ pose(turn([0, 0, 1], np.radians(ROLL)), np.zeros(3)) @ shift(-wrist) @ m for b, m in hand.items()}
    for finger in FINGERS:
        chain = [f"DEF-{finger}_0{k}_L" for k in (1, 2, 3)]
        old = [out[b][0] for b in chain]
        root, total = old[0][:3, 3], 0.0
        curl = np.cross(old[0][:3, 1], old[1][:3, 1])
        hinge = old[1][:3, 0] * np.sign(curl @ old[1][:3, 0])
        for k, b in enumerate(chain):
            if finger == "thumb":
                r = swing(old[k][:3, 1], unit(np.array(THUMB[k]))) @ old[k][:3, :3]
            else:
                total += np.radians(CURLS[finger]) * (0.6, 1, 0.8)[k]
                r = turn(hinge, total) @ old[k][:3, :3]
            out[b] = pose(r, root)[None]
            if k < 2:
                root = root + r @ old[k][:3, :3].T @ (old[k + 1][:3, 3] - old[k][:3, 3])
    return out


def passed(a, b, share):
    """El bir duruştan öbürüne geçer: bilek yol alır, parmaklar bileğe göre açılıp kapanır."""
    wa, wb = np.broadcast_arrays(a["DEF-hand_L"], b["DEF-hand_L"])
    wrist = between(wa, wb, share)
    return {k: wrist @ between(np.linalg.inv(wa) @ a[k], np.linalg.inv(wb) @ b[k], share) for k in a}


def mended(data):
    clips = [k[:-5] for k in data if k.endswith("/kare")]
    left = lambda clip: {k.split("/")[1]: matrices(v) for k, v in data.items() if k.startswith(clip + "/DEF") and "_L" in k}
    ready = support({b: m[:1] for b, m in left("Idle").items()})
    for clip in clips:
        hand, count = left(clip), int(data[clip + "/kare"])
        if clip.startswith("Reload"):
            t = np.arange(count)
            hand = {b: np.broadcast_to(m, (count, 4, 4)) for b, m in hand.items()}
            out = passed(ready, hand, ease((t - 1) / 13))
            if clip == "Reload":
                out = passed(out, ready, ease((t - 76) / 24))
            else:
                rack = {b: shift(np.array(RACK)) @ m[96:97] for b, m in hand.items()}
                open_ = data[clip + "/surgu"][0, 2]
                back = PULL * ease((t - 89) / 5)
                rack = {b: shift(np.outer(back, (0, 0, 1))) @ m for b, m in rack.items()}
                data[clip + "/surgu"][:, 2] = (open_ + back) * np.clip((97 - t) / 3, 0, 1)
                out = passed(passed(out, rack, ease((t - 74) / 14)), ready, ease((t - 97) / 19))
        else:
            out = ready
        data |= {f"{clip}/{b}": tracks(m) for b, m in out.items()}
    return data


if __name__ == "__main__":
    np.savez_compressed(HERE + "tabanca.npz", **mended(record(HERE + "../../../Varliklar/silah/tabanca.glb")))
