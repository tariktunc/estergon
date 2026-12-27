"""Hazır CC0 parçaları aracın okuyacağı biçime çevirir: python -X utf8 -I hazir.py PARCA_KLASORU
Çıktı: hazir/(ad).bin (malzeme malzeme köşe ve üçgen), doku/hz_*.jpg|png, ham/hz_*.raw"""
import json, struct, sys, io, pathlib, numpy as np
from PIL import Image
KOK = pathlib.Path(__file__).parent; S = pathlib.Path(sys.argv[1]) / "hazir"
AL = {"durak": 0, "guvenlik_kulubesi": 0, "elektrik_dolabi": 0, "sade_bank": 0, "servi": 0}
for ad, lod in AL.items():
    b = (S / f"{ad}.glb").read_bytes(); l = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + l]); g = b[28 + l:]
    def oku(i):
        a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]; t = {5126: "f4", 5125: "u4", 5123: "u2"}[a["componentType"]]; n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        return np.frombuffer(g, "<" + t, a["count"] * n, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, n)
    def resim(t): x = j["textures"][t]; i = j["images"][x["source"] if "source" in x else x["extensions"]["EXT_texture_webp"]["source"]]; v = j["bufferViews"][i["bufferView"]]; return Image.open(io.BytesIO(g[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]))
    dug = next(n for n in j["nodes"] if n.get("name") == f"{ad}_LOD{lod}"); print(ad, {k: v for k, v in dug.items() if k not in ("name", "mesh")})
    with open(KOK / f"hazir/{ad}.bin", "wb") as f:
        pr = j["meshes"][dug["mesh"]]["primitives"]; f.write(struct.pack("<i", len(pr)))
        for p in pr:
            m = j["materials"][p["material"]]; mad = f"hz_{ad}_{m['name'].lower()}"; q = m["pbrMetallicRoughness"]; P, N, U, I = (oku(p["attributes"][k]) for k in ("POSITION", "NORMAL", "TEXCOORD_0")) if 0 else (oku(p["attributes"]["POSITION"]), oku(p["attributes"]["NORMAL"]), oku(p["attributes"]["TEXCOORD_0"]), oku(p["indices"]))
            tur = {"BLEND": "cam", "MASK": "yaprak"}.get(m.get("alphaMode"), "duz"); s = mad.encode().ljust(48, b"\0") + tur.encode().ljust(8, b"\0"); f.write(s + struct.pack("<4f2i", *q.get("baseColorFactor", [1, 1, 1, 1])[:3], q.get("roughnessFactor", 1), len(P), I.size)); [f.write(np.ascontiguousarray(x).astype(t).tobytes()) for x, t in ((P, "<f4"), (N, "<f4"), (U, "<f4"), (I, "<u4"))]
            print("  ", mad, tur, I.size // 3, "üçgen, uv", U.min(0).round(2), U.max(0).round(2))
            if "baseColorTexture" not in q: continue
            r = resim(q["baseColorTexture"]["index"]); n = resim(m["normalTexture"]["index"]).convert("RGB") if "normalTexture" in m else Image.new("RGB", (64, 64), (128, 128, 255)); o = np.asarray(resim(q["metallicRoughnessTexture"]["index"]).convert("RGB").resize((1024, 1024))) if "metallicRoughnessTexture" in q else np.full((1024, 1024, 3), 255, np.uint8)
            if tur == "yaprak": r.convert("RGBA").save(KOK / f"doku/{mad}_renk.png")
            else: r.convert("RGB").save(KOK / f"doku/{mad}_renk.jpg", quality=90)
            n.save(KOK / f"doku/{mad}_normal.jpg", quality=90); np.asarray(r.convert("RGBA").resize((1024, 1024), Image.LANCZOS)).tofile(KOK / f"ham/{mad}_renk.raw"); np.dstack([np.asarray(n.resize((1024, 1024), Image.LANCZOS)), o[..., 1]]).tofile(KOK / f"ham/{mad}_normal.raw"); print("     ", r.size, "metal", o[..., 2].mean().round(), "pürüz", o[..., 1].mean().round())
