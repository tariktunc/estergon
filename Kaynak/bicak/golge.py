"""Bıçakların ve bombaların yandan, tokadın elinin sırtından siluetini modellerden çıkarır, Kod/KnifeShapes.cs dosyasını yazar.

    python -I Kaynak/bicak/golge.py
"""
import os
import sys

import cv2
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tokat
from glb import Reader, pose, turn
from uret import HEART, MODELS, OUT, ROOT, TILT

FINE = 20  # Siluetin bir birimi kaç piksel çizilir
KINDS = {"kelebek": "Kelebek", "pala": "Pala", "caki": "Caki", "tokat": "Tokat", "elbombasi": "Frag", "yanici": "Fire"}


def triangles(name):
    """Modelin yandan görünen üçgenleri; y aşağı artar."""
    if name == "tokat":
        return tokat.shadow()
    file = Reader(f"{ROOT}{OUT}{name}.glb")
    back = np.eye(4) if MODELS[name].bomba else np.linalg.inv(pose(turn([1.0, 0, 0], np.radians(90 - TILT)), HEART))
    faces = []
    for info in file.info["meshes"]:
        if info["name"] == "pim":  # İnce halka küçük resimde seçilmez.
            continue
        for _, mesh in file.mesh(info["name"]):
            if mesh.joints is None:
                p = mesh.moved(back).points[mesh.faces]
                faces.append(np.stack([p[..., 0] if MODELS[name].bomba else -p[..., 2], -p[..., 1]], -1))
    return np.concatenate(faces)


def outline(name):
    """Dış çizgi, genişliği 100; bıçağın ucu sağda, bombanın tepesi yukarıdadır. Büyük boşluklar en ince yerinden dışarı bağlanır."""
    t = triangles(name)
    low, high = t.min((0, 1)), t.max((0, 1))
    scale = 100 * FINE / (high[0] - low[0])
    mask = np.zeros((int((high[1] - low[1]) * scale) + 5, 100 * FINE + 5), np.uint8)
    for f in ((t - low) * scale + 2).round().astype(np.int32):
        cv2.fillConvexPoly(mask, f, 255)
    mask = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8))
    while True:
        _, label, about, _ = cv2.connectedComponentsWithStats((mask == 0).astype(np.uint8), connectivity=4)
        holes = [k for k in range(1, len(about)) if k != label[0, 0] and about[k, cv2.CC_STAT_AREA] > 4 * FINE ** 2]
        if not holes:
            break
        # Dışarıya en yakın boşluk en kısa yoldan açılır.
        far, near = cv2.distanceTransformWithLabels((label != label[0, 0]).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
        y, x = np.unravel_index(np.where(np.isin(label, holes), far, np.inf).argmin(), far.shape)
        y1, x1 = np.argwhere((near == near[y, x]) & (label == label[0, 0]))[0]
        cv2.line(mask, (int(x), int(y)), (int(x1), int(y1)), 0, 4)
    lines, _ = cv2.findContours(mask, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    line = max(lines, key=cv2.contourArea)
    fine = 0.15
    while len(corners := cv2.approxPolyDP(line, fine * FINE, True)[:, 0]) > 110:
        fine += 0.03
    return (corners - corners.min(0)) * 100 / np.ptp(corners[:, 0])


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    out = ["using Godot;", "", "namespace Estergon;", "",
           "/// <summary>Bıçakların ve bombaların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır, bombanın tepesi yukarıdadır. Kaynak/bicak/golge.py yazar.</summary>",
           "public static class KnifeShapes", "{"]
    for name, kind in KINDS.items():
        points = [f"new({x:.1f}f, {y:.1f}f)".replace(".0f", "f") for x, y in outline(name)]
        out += [f"    private static readonly Vector2[] {kind} =", "    ["]
        out += ["        " + ", ".join(points[k:k + 8]) + "," for k in range(0, len(points), 8)] + ["    ];", ""]
        print(name, len(points), "nokta")
    out += ["    /// <summary>Biçimin silueti; modeli daha gelmemiş olan klasiğinkiyle görünür.</summary>",
            "    public static Vector2[] Of(KnifeLook look) => look switch { KnifeLook.Kelebek => Kelebek, KnifeLook.Pala => Pala, KnifeLook.Caki => Caki, KnifeLook.Tokat => Tokat, _ => WeaponShapes.Of(WeaponKind.Knife) };", "",
            "    /// <summary>Bombanın silueti; flaş ile sisin modeli gelene kadar yoktur.</summary>",
            "    public static Vector2[]? Of(GrenadeKind kind) => kind switch { GrenadeKind.Frag => Frag, GrenadeKind.Fire => Fire, _ => null };", "}", ""]
    open(ROOT + "Kod/KnifeShapes.cs", "w", encoding="utf-8", newline="\r\n").write("\n".join(out))


if __name__ == "__main__":
    main()
