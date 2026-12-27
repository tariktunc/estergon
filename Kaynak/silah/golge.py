"""Silahların yandan siluetlerini modellerden çıkarır ve Kod/ArmoryShapes.cs dosyasını yazar.

    python -I Kaynak/silah/golge.py ad [ad ...]
"""
import json
import os
import struct
import sys

import cv2
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")).replace("\\", "/") + "/"
FINE = 20  # Siluetin bir birimi kaç piksel çizilir


def triangles(path):
    """Silahın üçgenleri (sayı, 3, 2): ileri ve aşağı. Kollar ve yedek şarjör dışarıda kalır."""
    data = open(path, "rb").read()
    size = struct.unpack("<I", data[12:16])[0]
    info, blob = json.loads(data[20:20 + size]), data[28 + size:]

    def read(k, type_, wide):
        entry = info["accessors"][k]
        view = info["bufferViews"][entry["bufferView"]]
        return np.frombuffer(blob, type_, entry["count"] * wide, view.get("byteOffset", 0) + entry.get("byteOffset", 0)).reshape(-1, wide)

    out = []
    for node in info["nodes"]:
        if "mesh" not in node or "skin" in node or node["name"] == "yedek":
            continue
        for piece in info["meshes"][node["mesh"]]["primitives"]:
            p = read(piece["attributes"]["POSITION"], np.float32, 3)
            kind = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32}[info["accessors"][piece["indices"]]["componentType"]]
            out.append(np.stack([-p[:, 2], -p[:, 1]], -1)[read(piece["indices"], kind, 1).reshape(-1, 3)])
    return np.concatenate(out)


def outline(name):
    """Dış çizgi, genişliği 100. Büyük boşluklar (kabza ardı, dipçik içi) en kısa yerden, ince bir yarıkla dışarı bağlanır."""
    t = triangles(f"{ROOT}Varliklar/silah/{name}.glb")
    low, high = t.min((0, 1)), t.max((0, 1))
    scale = 100 * FINE / (high[0] - low[0])
    mask = np.zeros((int((high[1] - low[1]) * scale) + 13, 100 * FINE + 13), np.uint8)
    for f in ((t - low) * scale + 6).round().astype(np.int32):
        cv2.fillConvexPoly(mask, f, 255)
    mask = cv2.dilate(cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8)), np.ones((5, 5), np.uint8))  # Tek piksellik yerin iki kenarı üst üste binmesin.
    lines, tree = cv2.findContours(mask, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
    holes = [line[:, 0] for line, (_, _, _, parent) in zip(lines, tree[0]) if parent >= 0 and cv2.contourArea(line) > 2.5 * FINE ** 2]
    for hole in holes:
        rim = border(mask)
        gap = np.linalg.norm(hole[::3, None] - rim[None, ::3], axis=2)
        a, b = np.unravel_index(gap.argmin(), gap.shape)
        inside, outside = hole[::3][a], rim[::3][b]
        reach = (outside - inside) * 4 / max(gap.min(), 1)
        cv2.line(mask, *[tuple(int(v) for v in p) for p in (inside - reach, outside + reach)], 0, 9)
    return thinned((border(mask) * (1 / FINE)).round(1))


def border(mask):
    lines, _ = cv2.findContours(mask, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    return max(lines, key=cv2.contourArea)[:, 0]


def thinned(p, most=90, small=0.12):
    """Çizgiyi en az değiştiren köşeler tek tek atılır; kalan çizgi kendine hiç değmez (oyun değen çokgeni çizemez)."""
    side = lambda a, b, c: ((b[..., 0] - a[..., 0]) * (c[..., 1] - a[..., 1]) - (b[..., 1] - a[..., 1]) * (c[..., 0] - a[..., 0])).round(4)
    p = p[(p != np.roll(p, 1, 0)).any(1)]
    p = p[side(np.roll(p, 1, 0), p, np.roll(p, -1, 0)) != 0]
    while True:
        before, after = np.roll(p, 1, 0), np.roll(p, -1, 0)
        loss = np.abs(side(before, p, after)) / 2
        for k in np.argsort(loss):
            if len(p) <= most and loss[k] > small:
                p = p - p.min(0)
                return p * 100 / p[:, 0].max()
            a, b, c, d = before[k], after[k], p, after
            touch = (np.sign(side(a, b, c)) * np.sign(side(a, b, d)) <= 0) & (np.sign(side(c, d, a)) * np.sign(side(c, d, b)) <= 0)
            touch &= ((np.minimum(c, d) <= np.maximum(a, b)) & (np.maximum(c, d) >= np.minimum(a, b))).all(1)
            touch[[k - 2, k - 1, k, (k + 1) % len(p)]] = False
            if not touch.any():
                p = np.delete(p, k, 0)
                break
        else:
            raise SystemExit("siluet sadeleşmiyor")


def main():
    out = ["using Godot;", "", "namespace Estergon;", "", "/// <summary>Sonradan gelen silahların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır. Kaynak/silah/golge.py yazar.</summary>", "public static class ArmoryShapes", "{"]
    for name in sys.argv[1:]:
        points = [f"new({x:.1f}f, {y:.1f}f)".replace(".0f", "f") for x, y in outline(name)]
        out += [f"    public static readonly Vector2[] {name.capitalize()} =", "    ["]
        out += ["        " + ", ".join(points[k:k + 8]) + "," for k in range(0, len(points), 8)] + ["    ];", ""]
        print(name, len(points), "nokta")
    kinds = [name.capitalize() for name in sys.argv[1:]]
    out += ["    /// <summary>Burada olmayan silahta boş.</summary>", "    public static Vector2[]? Of(WeaponKind kind) => kind switch", "    {"]
    out += ["        " + " ".join(f"WeaponKind.{k} => {k}," for k in kinds[i:i + 5]) for i in range(0, len(kinds), 5)] + ["        _ => null,", "    };"]
    open(ROOT + "Kod/ArmoryShapes.cs", "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n}\n")


if __name__ == "__main__":
    main()
