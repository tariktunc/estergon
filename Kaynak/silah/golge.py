"""Silahların yandan siluetlerini modellerden çıkarır ve Kod/ArmoryShapes.cs dosyasını yazar (kısa silahlarınki SmallShapes.cs).

    python -I Kaynak/silah/golge.py [ArmoryShapes | SmallShapes] ad [ad ...]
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
    """Dış çizgi, genişliği 100. Büyük boşluklar (kabza ardı, dipçik içi) ince bir yarıkla dışarı bağlanır."""
    t = triangles(f"{ROOT}Varliklar/silah/{name}.glb")
    low, high = t.min((0, 1)), t.max((0, 1))
    scale = 100 * FINE / (high[0] - low[0])
    mask = np.zeros((int((high[1] - low[1]) * scale) + 5, 100 * FINE + 5), np.uint8)
    for f in ((t - low) * scale + 2).round().astype(np.int32):
        cv2.fillConvexPoly(mask, f, 255)
    small = int(0.003 * scale) | 1  # 3 mm'den dar aralıklar kapanır.
    mask = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((small, small), np.uint8))
    lines, tree = cv2.findContours(mask, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
    for line, (_, _, _, parent) in zip(lines, tree[0]):
        if parent >= 0 and cv2.contourArea(line) > 2.5 * FINE ** 2:
            x, y = line[line[:, 0, 1].argmax(), 0]
            under = np.append(mask[y + 1:, x], 0).argmin()  # Yarık yalnız altındaki dolu yeri keser; daha aşağıdaki parçalara dokunmaz.
            mask[y:y + 2 + under, x - 3:x + 4] = 0
    lines, _ = cv2.findContours(mask, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    line = max(lines, key=cv2.contourArea)
    for fine in np.arange(0.2, 1.5, 0.03):
        corners = cv2.approxPolyDP(line, fine * FINE, True)[:, 0]
        corners = ((corners - corners.min(0)) * 100 / np.ptp(corners[:, 0])).round(1)
        if len(corners) <= 90 and not crossed(corners):
            return corners
    raise SystemExit(f"{name}: çizgi kendini kesiyor")


def crossed(p):
    """Kapalı çizgi kendine değiyor mu? Oyun böyle bir çizgiyi dolduramaz."""
    a, b = p[:, None], np.roll(p, -1, 0)[:, None]
    side = lambda o, e, q: np.sign(np.round((e[..., 0] - o[..., 0]) * (q[..., 1] - o[..., 1]) - (e[..., 1] - o[..., 1]) * (q[..., 0] - o[..., 0]), 6))
    c, d = a.swapaxes(0, 1), b.swapaxes(0, 1)
    touch = (side(a, b, c) * side(a, b, d) <= 0) & (side(c, d, a) * side(c, d, b) <= 0)
    near = ((np.minimum(a, b) <= np.maximum(c, d)) & (np.minimum(c, d) <= np.maximum(a, b))).all(-1)  # Aynı doğrudaki uzak kenarlar değmez.
    n = len(p)
    gap = np.abs(np.arange(n)[:, None] - np.arange(n))
    return bool((touch & near & (gap > 1) & (gap < n - 1)).any())


def main():
    names = sys.argv[1:]
    group = names.pop(0) if names[0].endswith("Shapes") else "ArmoryShapes"
    out = ["using Godot;", "", "namespace Estergon;", "", "/// <summary>Sonradan gelen silahların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır. Kaynak/silah/golge.py yazar.</summary>", f"public static class {group}", "{"]
    for name in names:
        points = [f"new({x:.1f}f, {y:.1f}f)".replace(".0f", "f") for x, y in outline(name)]
        out += [f"    public static readonly Vector2[] {name.capitalize()} =", "    ["]
        out += ["        " + ", ".join(points[k:k + 8]) + "," for k in range(0, len(points), 8)] + ["    ];", ""]
        print(name, len(points), "nokta")
    open(f"{ROOT}Kod/{group}.cs", "w", encoding="utf-8", newline="\n").write("\n".join(out[:-1]) + "\n}\n")


if __name__ == "__main__":
    main()
