# Hazır CC0 parçaların GLB'sini kopyalar, dokularını aracın düzenine (AD_renk, AD_normal, AD_orm) çıkarır: parca_al.py HAZIR_KLASORU HAM
import sys, json, struct, io, shutil, pathlib
import numpy as np
from PIL import Image
src, ham, here = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]), pathlib.Path(__file__).parent
for ad in ["guvenlik_kulubesi", "elektrik_dolabi", "donanim_sandigi", "bilgi_ekrani", "sade_bank"]:
    shutil.copy(src / f"{ad}.glb", here / "parca" / f"{ad}.glb"); b = (src / f"{ad}.glb").read_bytes(); n = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20 + n]); o = 28 + n
    def im(t):
        v = g["bufferViews"][g["images"][g["textures"][t["index"]]["source"]]["bufferView"]]; return Image.open(io.BytesIO(b[o + v.get("byteOffset", 0):][:v["byteLength"]])).convert("RGB")
    for i, m in enumerate(g["materials"]):
        p = m["pbrMetallicRoughness"]
        if "baseColorTexture" not in p: continue
        ad2 = f"hz_{ad}{i}"; orm = np.array(im(p["metallicRoughnessTexture"])); ao = orm[..., 0].mean()
        if ao < 40: orm[..., 0] = 255
        for k, x in (("renk", im(p["baseColorTexture"])), ("normal", im(m["normalTexture"])), ("orm", Image.fromarray(orm))): x.save(here / "doku" / f"{ad2}_{k}.jpg", quality=90)
        buyuk = lambda x: np.array(x.resize((1024, 1024), Image.LANCZOS)); no, o3 = buyuk(im(m["normalTexture"])), buyuk(Image.fromarray(orm))
        buyuk(im(p["baseColorTexture"])).tofile(ham / f"{ad2}_renk.raw"); np.dstack([no[..., 0], no[..., 1], o3[..., 1], o3[..., 0]]).tofile(ham / f"{ad2}_nro.raw")
        print(ad2, m["name"], im(p["baseColorTexture"]).size, "renk", np.array(im(p["baseColorTexture"])).mean((0, 1)).round(), "ao", round(ao), "metal", round(orm[..., 2].mean() / 255, 2))
