"""Sonradan eklenen üç ana silahı hazırlar: ağır tüfek, pompalı ve makineli tüfek.

Çalıştırma: python -X utf8 -I Kaynak/agir.py <silahlar.py'nin klasörü> <Kaynak/indirilen> <yeni modellerin klasörü> <Varliklar> [ad ...]
Kollar, ödünç duruş ve yürüyüş hareketleri silahlar.py'deki makineliden gelir; yöntem ve dosya düzeni onunkiyle aynıdır.
Yazdığı kaplamalar Kaynak/indirilen/silah_ham klasörüne konur; ahşabı ve haki boyayı oradan silah/polimer.py temizler.
"""
import os
import re
import sys

import cv2
import numpy as np

sys.path.insert(0, sys.argv[1])
import silahlar
from silahlar import FLIP, FPS, Arms, Gun, Model, Surface, Writer, borrow, join, pieces, pose, retarget, rigid, settle, turn, widen

SLOTS = ("baseColorTexture", "metallicRoughnessTexture", "normalTexture")
ALL = "allanims"
BELT = {f"bullet{i}": f"mermiler_{i}" if i else "mermiler" for i in range(9)}

RIFLE = ("allanimationsloop", (0.33, 3.27), (0, 2.6))  # Şarjör çıkar, yenisi takılır, kol çekilir.
SHELL = 0.5  # Bir fişeğin takılma süresi; doldurma = giriş + 6 fişek + çıkış (Weapon.cs'teki sayılarla aynı).
TUBE = (ALL, (0.87, 1.13, *(t for _ in range(6) for t in (1.13, 2.00)), 2.21, 2.40),
        (0, 0.25, *(0.25 + SHELL * i + d for i in range(6) for d in (0.001, SHELL)), 0.25 + SHELL * 6 + 0.001, 0.25 + SHELL * 6 + 0.30))
BOX = (ALL, (0.33, 1.35, 2.40, 3.30, 4.80, 6.05), (0, 0.65, 1.35, 2.10, 3.30, 4.2))  # Kol çekilir, kapak açılır, kutu ve şerit değişir, kapak kapanır.

GUNS = {
    "tufek": Gun("tufek_a/tufek_a.glb", ((0.070, 0.175, -0.300), 2.84), "base", {"clip": "sarjor", "shell": "mermiler", "bullet": "mermiler_1"},
                 {"Reload": RIFLE, "ReloadEmpty": RIFLE, "Fire": ("allanimationsloop", (0, 0.30), (0, 0.30)), "Draw": ("allanimationsloop", (3.72, 3.50, 3.40, 3.34), (0, 0.3, 0.5, 0.7))},
                 {part: ("tufek", "rifle") for part in ("base", "bolt", "trigger", "clip", "shell", "bullet")}, rig="isim", run=0.7, lift=0.03, sight=((0, 0.0946, 0.045), (0, 0.0942, -0.525))),
    "pompali": Gun("pompali_a/pompali_a.glb", ((0.075, 0.175, -0.300), 124), "base", {"slug": "mermiler"},
                   {"Reload": TUBE, "ReloadEmpty": TUBE, "Fire": (ALL, (0, 0.87), (0, 0.87)), "Draw": (ALL, (2.73, 2.60, 2.50, 2.41), (0, 0.3, 0.5, 0.7))},
                   {part: ("pompali", "shotgun") for part in ("base", "lid", "trigger", "slug", "pump")}, rig="maya", run=0.7, lift=0.03, sight=((0, 0.0660, 0.290), (0, 0.0715, -0.670))),
    "agir": Gun("lmg_b/lmg_b.glb", ((0.075, 0.235, -0.300), 114), "base", {"mag": "sarjor", **BELT},
                {"Reload": BOX, "ReloadEmpty": BOX, "Fire": (ALL, (0, 0.30), (0, 0.30)), "Draw": (ALL, (6.62, 7.02), (0, 0.7))},
                {part: ("agir", "material") for part in ("base", "bolt", "lid", "trigger", "mag", *BELT)}, rig="maya", run=0.6, lift=0.05, sight=((0, 0.1637, 0.185), (0, 0.1633, -0.505))),
}
# Gez delikleri oyunda uzaktan seçilsin diye genişler: ortası, yarıçapları, büyütme.
PEEPS = {
    "tufek": ((0, 0.0945, -0.095), (0.0032, 0.0032, 0.03), (1.6, 1.6)),
    "pompali": ((0, 0.0680, -0.090), (0.0031, 0.0031, 0.03), (1.7, 1.7)),
    "agir": ((0, 0.1635, 0.035), (0.0044, 0.0044, 0.02), (1.6, 1.6)),
}


def joint(rig, side, bone, _old=silahlar.joint):
    """Ağır tüfeğin iskeletinde ilk boğumun numarası yoktur: L_point, L_point_2, L_point_3."""
    if rig != "isim":
        return _old(rig, side, bone)
    name, _, number = bone.partition("_0")
    return f"{side}_{silahlar.JOINTS.get(name, name)}" + (f"_{number}" if number > "1" else "")


silahlar.joint = joint


def build(old, new):
    """Her silah için adını, yazılmaya hazır modelini ve dokularını (renk, orm, normal) verir."""
    base = silahlar.GUNS["makineli"]
    uzi = Model(old + base.path, base.eye, base.bent)
    arms, own = Arms(uzi), {}
    for c in ("Idle", "Walk", "Run", "Fire"):
        grid = np.arange(round(uzi.length(c) * FPS) + 1) / FPS
        own[c] = rigid(uzi.world(base.body, c, grid)) @ FLIP
    for name, gun in GUNS.items():
        if sys.argv[5:] and name not in sys.argv[5:]:
            continue
        model, look = Model(new + gun.path, gun.eye), Model(new + gun.path, ((0, 0, 0), 1))
        textures = {material: [look.image(texture, slot) for slot in SLOTS] for material, texture in dict(gun.meshes.values()).items()}
        times = {}
        for c, (_, then, now) in gun.clips.items():
            times[c] = np.interp(np.arange(round(now[-1] * FPS) + 1) / FPS, now, then)
        gun.clips = {c: src for c, (src, _, _) in gun.clips.items()}
        at = model.world(gun.body, gun.clips["Reload"], times["Reload"][:1])[0, :3, 3]
        turned = np.linalg.multi_dot([turn(np.eye(3)[axis], np.radians(angle)) for axis, angle in zip((1, 0, 2), (*gun.stance, 0)[:3])])
        model.view = pose(turned, at - turned @ at) @ model.view
        moves = {c: {"": rigid(model.world(gun.body, src, times[c])) @ FLIP} for c, src in gun.clips.items()}
        surfaces = pieces(model, look, gun, times, moves)
        for _, m in surfaces[""]:
            widen(m.points, *(np.array(v) for v in PEEPS[name]))
        bones = {c: retarget(arms, model, gun.rig, src, times[c], gun.size, gun.droop) for c, src in gun.clips.items()}
        solid = {part: Surface([m for _, m in list_]) for part, list_ in surfaces.items() if sum(len(m.faces) for _, m in list_) > 200}
        for c in gun.clips:
            print(name, c)
            settle(arms, solid, moves[c], bones[c], gun.size)
        borrow(gun, surfaces, own, moves, bones)

        out = Writer()
        nodes = {"": out.node("govde", 0, mesh=out.mesh("govde", join(surfaces.pop(""))))}
        for part, list_ in surfaces.items():
            tidy = gun.parts.get(part, re.sub(r"\W+", "_", part))
            nodes[part] = out.node(tidy, nodes[""], mesh=out.mesh(tidy, join(list_)))
        joints = arms.write(out, nodes[""], gun.size)
        for c in moves:
            place = np.linalg.inv(moves[c][""])
            out.clip(c, {nodes[p]: m for p, m in moves[c].items()} | {joints[b]: place @ m for b, m in bones[c].items()})
        yield name, out, textures


SCENE = """[remap]

importer="scene"
type="PackedScene"

[deps]

source_file="res://Varliklar/silah/{name}"

[params]

meshes/ensure_tangents=true
animation/remove_immutable_tracks=false
gltf/embedded_image_handling=0
"""
TEXTURE = """[remap]

importer="texture"
type="CompressedTexture2D"

[deps]

source_file="res://Varliklar/silah/{name}"

[params]

compress/mode=2
compress/lossy_quality=0.88
compress/high_quality={fine}
compress/normal_map={normal}
mipmaps/generate=true
roughness/mode=0
detect_3d/compress_to=0
"""


def write(path, text):
    if not os.path.exists(path):  # Godot'un tamamladığı kayıt (uid) korunur.
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)


def main(old, new, out):
    out = os.path.join(out, "silah")
    for name, model, textures in build(old, new):
        model.save(f"{out}/{name}.glb")
        write(f"{out}/{name}.glb.import", SCENE.format(name=f"{name}.glb"))
        for texture, (color, orm, normal) in textures.items():
            orm = orm.copy()
            orm[..., 1] = 64 + orm[..., 1] * 0.75  # Öbür silahlardaki mat kaplama (hazirla.py, matte)
            for end, image, quality in (("renk", color, 93), ("arm", orm, 90), ("normal", normal, 93)):
                cv2.imencode(".jpg", image, [cv2.IMWRITE_JPEG_QUALITY, quality])[1].tofile(f"{out}/{texture}_{end}.jpg")
                write(f"{out}/{texture}_{end}.jpg.import", TEXTURE.format(name=f"{texture}_{end}.jpg", fine=str(end == "renk").lower(), normal=1 if end == "normal" else 2))


if __name__ == "__main__":
    main(*(folder.rstrip("/\\") + "/" for folder in sys.argv[2:5]))
