"""Fab parçalarının (glb) dokularını oyunun boyuna indirir: <ad>_renk.jpg, <ad>_normal.jpg, <ad>_orm.jpg.

    python -X utf8 -I Kaynak/otuken/doku.py <glb klasörü> <çıktı klasörü>
"""
import concurrent.futures, io, json, pathlib, struct, sys

LARGE = ("wall_", "window_brick", "window_bay", "arch_", "doorway", "facade")  # Duvar parçaları 2048, kapı ve pencereler 1024.


def convert(job):
    from PIL import Image
    path, out = job
    raw = path.read_bytes()
    n = struct.unpack("<I", raw[12:16])[0]
    doc, start = json.loads(raw[20:20 + n]), 28 + n
    material = doc["materials"][0]
    def image(slot):
        view = doc["bufferViews"][doc["images"][doc["textures"][slot["index"]]["source"]]["bufferView"]]
        at = start + view.get("byteOffset", 0)
        return Image.open(io.BytesIO(raw[at:at + view["byteLength"]])).convert("RGB")
    size = 2048 if path.stem.startswith(LARGE) else 1024
    pbr = material["pbrMetallicRoughness"]
    for kind, slot, limit, quality in (("renk", pbr["baseColorTexture"], size, 90), ("normal", material["normalTexture"], size, 92),
                                       ("orm", pbr["metallicRoughnessTexture"], size // 2, 85)):
        picture = image(slot)
        if picture.width > limit: picture = picture.resize((limit, limit), Image.LANCZOS)
        picture.save(out / f"{path.stem}_{kind}.jpg", quality=quality, subsampling=0 if kind == "normal" else 2)
    return path.stem


if __name__ == "__main__":
    source, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
    out.mkdir(parents=True, exist_ok=True)
    with concurrent.futures.ProcessPoolExecutor(6) as pool: names = list(pool.map(convert, [(p, out) for p in sorted(source.glob("*.glb"))]))
    print(len(names), "parça")
