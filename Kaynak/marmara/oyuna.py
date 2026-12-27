"""Aracın dokularını ve çıktısını oyunun kopyasına koyar. python -X utf8 oyuna.py OYUN_KOKU   (sonra --import, sonra yaz.gd)"""
import pathlib, shutil, sys, numpy as np, cv2
KOK = pathlib.Path(__file__).parent; OYUN = pathlib.Path(sys.argv[1]); D = OYUN / "Varliklar/marmara/doku"; D.mkdir(parents=True, exist_ok=True)
DUZ = {"isaret", "tabela", "yon", "hz_servi_bitki", "yaprak_cinar", "yaprak_zeytin", "hz_durak_levha", "hz_sade_bank_yuzey"}  # Kabartması olmayanlar
YARIM = {"hz_durak_govde", "hz_guvenlik_kulubesi_govde", "hz_durak_levha", "hz_servi_bitki", "su"}  # Küçük eşyaya 512 yeter
AYAR = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode={mode}
compress/high_quality=false
compress/lossy_quality=0.9
compress/normal_map=0
mipmaps/generate={mip}
mipmaps/preserve_alpha_test_coverage={kapsa}
mipmaps/alpha_test_threshold=0.45
roughness/mode=0
process/fix_alpha_border=true
detect_3d/compress_to=0
"""
def tanit(p, mode=2, mip="true", kapsa="false"): p.with_name(p.name + ".import").write_text(AYAR.format(mode=mode, mip=mip, kapsa=kapsa), encoding="utf-8", newline="\n") if not p.with_name(p.name + ".import").exists() else None
adlar = sorted({s.split(";")[3] for s in (KOK / "cikti/kent.txt").read_text(encoding="utf-8").splitlines() if s.startswith("malzeme;")} - {""})
for ad in adlar:
    for tur in ("renk", "normal"):
        if tur == "normal" and ad in DUZ: continue
        k = next((KOK / "doku").glob(f"{ad}_{tur}.*")); h = D / k.name; a = cv2.imdecode(np.fromfile(k, np.uint8), -1)
        if ad in YARIM and a.shape[0] > 512: a = cv2.resize(a, (512, 512), interpolation=cv2.INTER_AREA)
        cv2.imencode(k.suffix, a, [1, 92] if k.suffix == ".jpg" else [])[1].tofile(h); tanit(h, kapsa="true" if "yaprak" in ad or "servi" in ad else "false")
g = np.fromfile(KOK / "cikti/gok_2048x1024.rgb", np.uint8).reshape(1024, 2048, 3)[..., ::-1]; cv2.imencode(".webp", g, [cv2.IMWRITE_WEBP_QUALITY, 95])[1].tofile(D / "gok.webp"); tanit(D / "gok.webp", mode=1, mip="false")
print(len(adlar), "doku", round(sum(f.stat().st_size for f in D.iterdir()) / 1e6, 1), "MB")
