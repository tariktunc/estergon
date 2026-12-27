"""BOZKIR'ın oyundaki dokularını aracın okuduğu ham dosyalara çevirir: /usr/bin/python3 ham.py Varliklar/bozkir/doku HAM_KLASORU"""
import cv2, numpy as np, glob, os, sys
src, out = sys.argv[1:3]
for f in sorted(glob.glob(src + "/*_renk.jpg")):
    n = os.path.basename(f)[:-9]; c = cv2.imread(f)[..., ::-1]
    if c.shape[0] != 1024: c = cv2.resize(c, (1024, 1024), interpolation=cv2.INTER_CUBIC)
    c.astype(np.uint8).tofile(f"{out}/{n}_renk.raw")
    a = cv2.imread(f"{src}/{n}_normal.jpg")[..., ::-1]; o = cv2.imread(f"{src}/{n}_orm.jpg")[..., ::-1]
    a, o = [cv2.resize(v, (1024, 1024), interpolation=cv2.INTER_CUBIC) if v.shape[0] != 1024 else v for v in (a, o)]
    np.dstack([a[..., 0], a[..., 1], o[..., 1], o[..., 0]]).astype(np.uint8).tofile(f"{out}/{n}_nro.raw")
l = cv2.imread(src + "/leke.jpg", 0); np.repeat(l[..., None], 3, 2).tofile(out + "/leke_renk.raw")
y = cv2.imread(src + "/yazi_renk.png", -1)[..., [2, 1, 0, 3]]; y.astype(np.uint8).tofile(out + "/yazi_renk.raw")
