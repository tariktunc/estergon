"""Ham ışığa oyunun renk düzenini (AgX, karşıtlık 1,18, doygunluk 1,08, ton eğrisi: Kod/TownLight.cs) uygular; oyundaki parlaklığı pencere açmadan yoklar ve kart resmini yazar.
python -X utf8 kart.py ad GENxYUK cikti.(jpg|webp) [kart]"""
import sys, pathlib, numpy as np, cv2
KOK = pathlib.Path(__file__).parent; ad, boy, cik = sys.argv[1:4]; w, h = map(int, boy.split("x"))
x = np.fromfile(KOK / f"cikti/{ad}.png.ham", np.float32).reshape(h, w, 3) * 1.25 * 1.02
# Godot'un AgX eğrisi (tonemap.glsl): Rec.2020 üzerinden iç renk uzayı, log2 ve altıncı derece eğri
R20 = np.array([[0.6274040, 0.3292820, 0.0433136], [0.0690970, 0.9195400, 0.0113612], [0.0163916, 0.0880132, 0.8955950]])
IC = np.array([[0.856627153315983, 0.137318972929847, 0.11189821299995], [0.0951212405381588, 0.761241990602591, 0.0767994186031903], [0.0482516061458583, 0.101439036467562, 0.811302368396859]]).T
IC = np.array([[0.856627153315983, 0.0951212405381588, 0.0482516061458583], [0.137318972929847, 0.761241990602591, 0.101439036467562], [0.11189821299995, 0.0767994186031903, 0.811302368396859]])
DIS = np.array([[1.1271005818144368, -0.11060664309660323, -0.016493938717834573], [-0.1413297634984383, 1.157823702216272, -0.016493938717834257], [-0.14132976349843826, -0.11060664309660294, 1.2519364065950405]])
c = np.maximum(np.maximum(x, 0) @ R20.T @ IC.T, 1e-10); c = np.clip((np.log2(c) + 12.47393) / (4.026069 + 12.47393), 0, 1); c2 = c * c; c4 = c2 * c2
c = 15.5 * c4 * c2 - 40.14 * c4 * c + 31.96 * c4 - 6.868 * c2 * c + 0.4298 * c2 + 0.1191 * c - 0.00232
c = np.maximum(c, 0) ** 2.4 @ DIS.T @ np.linalg.inv(R20).T; c = np.clip(c, 0, None); s = np.where(c <= .0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 1e-9), 1 / 2.4) - .055)
s = (s - .5) * 1.18 + .5; g = s.mean(-1, keepdims=True); s = np.clip(g + (s - g) * 1.08, 0, 1)
s = np.stack([np.interp(s[..., k], [0, .3, .7, 1], v) for k, v in enumerate(([0, .315, .712, 1], [0, .298, .7, 1], [0, .272, .682, 1]))], -1)
print("beyaza yapışan %", round(float((s.min(-1) > .985).mean() * 100), 1), "ortalama", round(float(s.mean()), 3))
im = (s[..., ::-1] * 255 + .5).astype(np.uint8)
if "kart" in sys.argv: k = min(w, h * 2); im = cv2.resize(im[(h - k // 2) // 2:(h + k // 2) // 2, (w - k) // 2:(w + k) // 2], (640, 320), interpolation=cv2.INTER_AREA)
cv2.imencode(pathlib.Path(cik).suffix, im, [cv2.IMWRITE_WEBP_QUALITY, 88] if cik.endswith("webp") else [1, 92])[1].tofile(cik)
