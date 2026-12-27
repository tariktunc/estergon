"""Silahları hazırlar: ham modeli okur, parçalara ayırır, temizler, hafifletir, dokularını tek yaprağa pişirir ve el kayıtlarını ona uydurur.

    python -I Kaynak/silah/uret.py <godot> <ham klasörü> <geçici klasör> [--eller] [--uzak] [--yazi] [ad ...]

Her silah GUNS tablosunda bir satırdır; betik Varliklar/silah içine <ad>.glb (kollar ve hareketlerle), <ad>_renk, _normal, _arm dokularını ve
başkalarının elindeki, yerdeki hafif kopyayı (<ad>_uzak.glb ve küçük dokuları) yazar. Yeni silah eklemek için satır eklenir, betik o adla çalıştırılır.
--eller: yalnız eller ve hareketler yenilenir (kol ya da el kaydı değişince); silahın kendisi geçici klasördeki son üretimden gelir.
--uzak: aynı üretimden yalnız uzak model yenilenir. --yazi: yalnız wipe kutuları hazır dokulara uygulanır. Üçü birlikte de verilebilir.
Satırlar guns_*.py dosyalarında da durabilir: `from uret import Gun, RIFLE` ile başlayıp kendi GUNS sözlüğünü verir.
Tablodaki yerler ham modelin birimiyledir (sağ +X, yukarı +Y, ileri -Z; turned döndürüldükten sonra); scale bir birimin kaç metre olduğudur.
"""
import glob
import importlib
import os
import pickle
import re
import sys
from dataclasses import dataclass, field, replace

import cv2
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import doku
import el
import ham
import isik
import uzak
from glb import Mesh, Writer, join, pose, shift, swing, turn, unit

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")).replace("\\", "/") + "/"
OUT = "Varliklar/silah/"
NEAR, FAR, SHEET = 25000, 4000, 2048  # Üçgen sınırları (elde, uzakta) ve eldeki silahın doku boyu

# Yüzey boyaları: renk (sRGB), pürüz, metal, kaynak dokunun açık-koyu farkından kalan pay.
PAINTS = {
    "siyah": ((38, 39, 41), 0.62, 0.0, 0.35), "kaucuk": ((27, 27, 29), 0.85, 0.0, 0.35), "koyu": ((47, 50, 55), 0.50, 0.25, 0.35),
    "kum": ((124, 110, 91), 0.72, 0.0, 0.35), "toprak": ((92, 81, 67), 0.75, 0.0, 0.35), "zeytin": ((74, 77, 60), 0.72, 0.0, 0.35),
    "gri": ((80, 84, 90), 0.45, 0.45, 0.35), "celik": ((112, 117, 124), 0.38, 0.8, 0.35), "bosluk": ((8, 8, 9), 0.9, 0.0, 0.0),
}
FACING = {"sag": (1, 0, 0), "sol": (-1, 0, 0), "ust": (0, 1, 0), "alt": (0, -1, 0), "arka": (0, 0, 1)}


@dataclass
class Gun:
    """source: ham klasörün numarası. record: uyarlanan el kaydı (el.RECORDS). points: tutuş ve ölçü noktaları. axis: tam ileri bakması istenen parça (namlu)."""
    source: str
    record: str
    scale: float
    points: dict
    turned: float = 0
    mirrored: bool = False  # Kurma kolu yanlış yanda olan model aynalanır
    axis: str = ""
    roll: float = 0  # Ham modeli yana yatıksa namlunun çevresinde düzeltme (derece)
    parts: dict = field(default_factory=dict)  # {parça: düğüm adı kalıbı}; gerisi gövdedir
    cuts: list = field(default_factory=list)  # [(parça, alt köşe, üst köşe, boya)]: kutunun içinde kalan bağlantılı parçalar; parça None ise atılır, boya yazılmayabilir
    drop: str = ""  # Atılan düğümler
    borrow: list = field(default_factory=list)  # [(Gun, yeri)]: başka modelden alınan dürbün ya da nişangâh; yeri metredir
    slide: list = field(default_factory=list)  # [(düğüm kalıbı, kaydırma)]: yeri değiştirilen parçalar (metre)
    boxes: list = field(default_factory=list)  # [(parça, alt köşe, üst köşe, yön, boya)] eklenen kutular; yön -1 ise içinden bakılır
    rings: list = field(default_factory=list)  # [(parça, arka ağzın ortası, iç yarıçap, dış yarıçap, boy, boya)]: köşeli nişangâh borusunun üstüne geçen düzgün halka
    lens: list = field(default_factory=list)  # [(orta, yarıçap)]: arkasından bakılan kırmızı noktalı cam
    tube: bool = False  # Cam bir dürbün borusunun arka ağzındadır: içinden bakınca karşısı görünür (GunModel.Tube)
    paint: list = field(default_factory=list)  # [(düğüm ve malzeme adı kalıbı, boya)]; uymayan kendi renginde kalır
    zones: list = field(default_factory=list)  # [(alt köşe, üst köşe, boya)]
    wipe: list = field(default_factory=list)  # [(yön, (alt, üst), (ön, arka), isterse (sol, sağ))]: bitmiş dokuda silinen kabartma yazılar (gövde uzayında, cm)
    calm: tuple = (0.12, 0.5)  # Kendi renginde, çevresinden açık ve koyu yerlerin farkından kalan pay
    tint: tuple = (1, 1, 1)  # Kendi rengiyle çarpılır
    erase: list = field(default_factory=list)  # [(yön, (alt, üst), (ön, arka))]: silinen yazılar
    moves: dict = field(default_factory=dict)  # Oynayan parçaların tam gidişi
    hold: dict = field(default_factory=lambda: {"kundak": "pompali"})  # Elin duruşu başka kayıttan alınan yerler
    grip: tuple = (0, 0, 0)  # Sağ elin kabzadaki düzeltmesi: yukarı, geri (cm) ve parmakların yukarı eğimi (derece)
    fire: str = ""  # Ateşi başka kayıttan alınır
    distance: float = 0.10  # Nişanda gözün geze uzaklığı

    @property
    def turning(self):
        return pose(turn([0, 1, 0], np.radians(self.turned)) * self.scale, np.zeros(3))

    def box(self, low, high):
        return np.array(low) * self.scale, np.array(high) * self.scale


# Bir modelden alınıp başka silaha takılan parçalar: dürbün, pencereli nişangâh, yuvarlak camlı nişangâh, av fişeği. Camları atılır, yerine lens konur.
MARKS = [(way, (0.183, 0.222), (0.074, 0.145)) for way in ("sag", "sol")] + [("ust", (-0.062, 0.002), (0.074, 0.145)), ("ust", (-0.062, 0.002), (-0.075, -0.028)), ("sol", (0.165, 0.265), (-0.075, 0.06)), ("sag", (0.165, 0.265), (-0.075, -0.028))]  # Dürbünün yazıları
SCOPE = Gun("09", "keskin", 0.92, {}, turned=-90, drop=r"^(?!.*aim_0(0[2-9]|1\d))", erase=MARKS)
WINDOW = Gun("04", "karabina", 1, {}, drop="Object_(?!2 )", erase=[("sol", (0.099, 0.119), (0.095, 0.150))],
             cuts=[(None, (0.36, 0.115, 0.103), (0.39, 0.143, 0.127)), ("", (0.34, 0.085, 0.0), (0.40, 0.15, 0.145)), (None, (0, -1, -1), (1, 1, 1))])
ROUND = Gun("04", "karabina", 1, {}, drop="Object_(?!6 )",
            cuts=[(None, (0.737, 0.112, 0.106), (0.763, 0.139, 0.134)), ("", (0.73, 0.085, 0.045), (0.772, 0.15, 0.145)), (None, (0, -1, -1), (1, 1, 1))])
PANES = [(None, (-0.031, 0.092, 0.177), (0.008, 0.125, 0.182)), (None, (-0.031, 0.092, 0.208), (0.008, 0.125, 0.212))]  # 12'deki nişangâhın camları ve yazıları
LABELS = [("sag", (0.105, 0.120), (0.178, 0.205)), ("sol", (0.105, 0.120), (0.178, 0.205)), ("sol", (0.080, 0.098), (0.198, 0.224)), ("sag", (0.066, 0.106), (0.158, 0.222)), ("arka", (0.0805, 0.0935), (-0.022, -0.007))]
SQUARE = Gun("12", "pompali", 1, {}, drop="^(?!.*_S_3$)|Silencel", cuts=PANES, erase=LABELS)
SHELL = Gun("12", "pompali", 1, {}, drop="^(?!.*Shell_Low)", parts={"sarjor": "Shell_Low"})

RIFLE = dict(moves={"sarjor": 0, "yedek": 0, "surgu": (0, 0, 0.045), "tetik": 0.30})
BOLT = dict(moves={"sarjor": 0, "surgu": (0.72, 0.8), "tetik": 0.25}, hold={"kundak": "pompali", "kabza": "karabina"}, distance=0.075)
GUNS = {
    "kaplan": Gun(
        "01", "karabina", 1.084, grip=(-1, 0, 8), wipe=[("sag", (2.3, 3.0), (-9.3, -8.1)), ("sag", (-1.2, -0.6), (-9.6, -8.05)), ("sol", (2.36, 2.98), (-18.3, -14.1)), ("ust", (3, 9), (-20.95, -18.85), (0.2, 0.66)), ("ust", (3, 9), (-20.95, -18.75), (-0.66, -0.16))], turned=90, parts={"sarjor": "Magazine", "surgu": "Gate", "tetik": "Trigger"},
        points=dict(tetik=(0, 0.150, 0.124), kabza=(0, 0.158, 0.196), kundak=(0, 0.174, -0.10), sarjor=(0, 0.168, 0.052), birak=(-0.017, 0.182, 0.095),
                    namlu=(0, 0.199, -0.438), kovan=(0.016, 0.215, 0.05), dipcik=(0, 0.15, 0.432), gez=(0, 0.2742, 0.120), arpacik=(0, 0.2742, -0.3)),
        cuts=[("", (-0.017, 0.1, 0.21), (0.016, 0.21, 0.436), "siyah"), ("", (-0.015, 0.06, 0.14), (0.014, 0.17, 0.215), "siyah"), ("", (-0.02, 0.16, -0.183), (0.02, 0.214, -0.03), "siyah"), ("", (-0.015, 0.213, -0.182), (0.016, 0.241, -0.08), "siyah")],
        boxes=[("", (-0.0105, 0.228, 0.045), (0.0105, 0.239, 0.15), 1, "koyu")], borrow=[(replace(SQUARE, scale=0.85), (0.0098, 0.2037, -0.0443))], lens=[((0, 0.2742, 0.120), 0.0106)], distance=0.14,
        paint=[("12 ", "siyah"), ("Magazine", "siyah"), ("Gate", "gri"), (".", "koyu")], **RIFLE),
    "sahin": Gun(
        "02", "karabina", 0.1239, wipe=[("sol", (-3.9, -2.0), (-14.6, -11.2)), ("sol", (0.75, 1.35), (1.1, 2.3)), ("sol", (-0.65, -0.05), (-0.6, 0.66))], drop="belt|gps|bullets", parts={"sarjor": "magazine", "surgu": "bolt carrier", "tetik": "trigger"},
        points=dict(tetik=(0, -0.63, 0.02), kabza=(0, -0.53, 0.62), kundak=(0, -0.27, -1.95), sarjor=(0, -0.80, -0.66), birak=(-0.145, -0.35, -0.22),
                    namlu=(0, -0.02, -3.81), kovan=(0.2, 0.04, -0.7), dipcik=(0, -0.3, 2.97), gez=(-0.014, 0.611, 0.648), arpacik=(-0.014, 0.611, -0.76)),
        cuts=[(None, (-0.13, 0.50, 0.62), (0.10, 0.73, 0.67)), (None, (-0.17, 0.43, -0.78), (0.15, 0.75, -0.74)), (None, (-0.09, 0.66, -0.52), (0.12, 0.85, 0.02)),
              (None, (-0.11, 0.76, 0.06), (-0.03, 0.83, 0.22)), (None, (0.08, 0.51, 0.09), (0.15, 0.74, 0.42)), (None, (0.10, 0.52, 0.09), (0.18, 0.66, 0.24)), (None, (-0.11, 0.74, 0.06), (0.07, 0.80, 0.41)),
              (None, (-0.08, 0.54, 0.09), (0.06, 0.68, 0.10)), ("", (-0.05, 0.66, -0.62), (0.12, 0.86, 0.13), "koyu"), ("", (0.09, 0.16, -0.60), (0.20, 0.36, 0.10), "koyu"),
              (None, (-0.10, -0.18, -3.25), (0.08, 0.57, -2.90)), ("", (-0.03, 0.10, -2.93), (0.01, 0.14, -2.77), "gri")],  # Dürbünün önündeki sabit arpacık kalkar, yerine alçak gaz bloğu gelir.
        boxes=[("", (-0.088, -0.115, -3.23), (0.074, 0.13, -2.93), 1, "koyu"), ("", (-0.055, 0.13, -3.19), (0.041, 0.175, -2.93), 1, "koyu")],
        lens=[((-0.014, 0.611, 0.60), 0.0905)], tube=True, paint=[("bolt carrier", "gri"), ("dust cover", "koyu"), ("magazine", "siyah")], zones=[((-1, -0.3, -4), (1, 0.3, -3.38), "koyu")],
        erase=[("sol", (-0.30, -0.19), (-0.12, 0.22)), ("sol", (-0.52, -0.32), (-0.95, -0.58)), ("sol", (0.48, 0.70), (-0.16, 0.03)), ("sag", (0.48, 0.72), (0.05, 0.27)), ("sag", (0.53, 0.69), (-0.26, 0.04)), ("ust", (-0.16, 0.10), (-0.16, 0.27))], **RIFLE),
    "baykus": Gun(
        "03", "karabina", 0.0438, wipe=[("sol", (-1.45, 0.3), (-13.2, -10.4)), *((way, *box) for way in ("sag", "sol") for box in (((0.32, 0.95), (0.2, 1.7)), ((-1.55, -0.77), (-1.5, 0.27)))), ("sag", (-13, -11.7), (4.7, 6.8))], parts={"sarjor": "mag_low", "surgu": "bolt_low", "tetik": "trigger"},
        points=dict(tetik=(0, -0.68, 0.33), kabza=(0, -0.45, 2.06), kundak=(0, 0.09, -5.2), sarjor=(0, -1.1, -1.55), birak=(-0.34, 0.3, -0.4),
                    namlu=(0, 0.77, -12.29), kovan=(0.35, 0.9, -1.2), dipcik=(0, -0.3, 8.27), gez=(0, 2.473, 0.66), arpacik=(0, 2.473, -4)),
        borrow=[(WINDOW, (-0.375, -0.0202, -0.110))], lens=[((0, 2.473, 0.11), 0.29)], erase=[("sol", (0.45, 1.0), (-3.4, -2.75))], **RIFLE),
    "yildirim": Gun(
        "09", "keskin", 0.92, wipe=[("sol", (6.72, 7.55), (-27.2, -18.7))], turned=-90, parts={"sarjor": "body_002", "surgu": "barrel_0(02|03|04|06|07|08|12)", "tetik": "body_005"},
        points=dict(tetik=(-0.03, 0.058, 0.096), kabza=(-0.03, 0.069, 0.178), kundak=(-0.03, 0.078, -0.19), sarjor=(-0.03, 0.017, -0.01), surgu=(0.007, 0.1115, 0.0925), mil=(-0.03, 0.135, 0),
                    namlu=(-0.03, 0.135, -1.075), kovan=(-0.005, 0.135, -0.04), dipcik=(-0.03, 0.05, 0.505), gez=(-0.03, 0.197, 0.122), arpacik=(-0.03, 0.197, -0.34)), slide=[("aim_", (0, 0, -0.04))],
        erase=MARKS, **BOLT),
    "cakal": Gun(
        "04", "karabina", 1, wipe=[("sol", (6.85, 7.5), (-7.72, -7.15)), ("arka", (2.7, 3.08), (3, 10), (-0.8, 0.6))], drop="Object_(?!(6|11|13|15) )", parts={"sarjor": "Object_11"},
        points=dict(tetik=(0.75, -0.002, 0.122), kabza=(0.75, 0.005, 0.197), kundak=(0.75, 0.013, -0.13), sarjor=(0.75, 0.028, 0.03), birak=(0.732, 0.033, 0.092),
                    namlu=(0.75, 0.052, -0.517), kovan=(0.772, 0.055, 0.06), dipcik=(0.75, 0, 0.473), gez=(0.75, 0.1255, 0.12), arpacik=(0.75, 0.1255, -0.3)),
        cuts=[(None, (-1, -1, -1), (0.70, 1, 1)), (None, (0.737, 0.112, 0.106), (0.763, 0.139, 0.134)), ("surgu", (0.764, 0.030, 0.055), (0.777, 0.068, 0.165)), (None, (0.715, 0.09, -0.195), (0.785, 0.125, -0.115)), (None, (0.74, 0.099, -0.297), (0.76, 0.12, -0.27)), ("tetik", (0.745, -0.011, 0.113), (0.755, 0.021, 0.142))],
        rings=[("", (0.75, 0.1255, 0.1465), 0.0114, 0.0180, 0.034, "siyah")], lens=[((0.75, 0.1255, 0.120), 0.0118)], tube=True, distance=0.12, paint=[("Object_13", "siyah"), ("Object_11", "siyah")],
        erase=[("sol", (0.012, 0.058), (-0.098, -0.045)), ("sol", (0.034, 0.072), (-0.05, -0.028)), ("sol", (0.03, 0.058), (0.062, 0.1)), ("sag", (0.052, 0.074), (-0.03, -0.006)), ("sol", (0.005, 0.034), (0.145, 0.19)), ("sol", (0.022, 0.060), (0.176, 0.210)),
               ("sag", (0.090, 0.114), (-0.142, -0.112)), ("sag", (0.036, 0.068), (-0.512, -0.44)), ("sol", (0.036, 0.068), (-0.512, -0.44))], **RIFLE),
    "turna": Gun(
        "05", "karabina", 0.0921, wipe=[("sol", (-1.25, -0.45), (-5.25, -4.55)), ("sol", (12.65, 13.4), (-3.85, -3.3))], turned=-90,
        points=dict(tetik=(0, -0.17, -0.19), kabza=(0, -0.05, 0.60), kundak=(0, -0.15, -2.04), sarjor=(0, -0.20, 1.94), birak=(-0.2, 0.62, -0.62),
                    namlu=(0, 0.47, -4.163), kovan=(0.12, 0.54, 2.05), dipcik=(0, 0.1, 4.06), gez=(0, 1.851, 0.21), arpacik=(0, 1.851, -2.5)),
        cuts=[("sarjor", (-0.11, -1.53, 1.57), (0.11, -0.02, 2.31), "siyah"), ("surgu", (-0.08, 0.63, -0.96), (0.08, 1.14, -0.35)), ("tetik", (-0.045, -0.29, -0.23), (0.045, 0.07, -0.09)),
              (None, (0.15, 0.33, -2.5), (0.55, 0.84, 0.75)), (None, (-0.55, 0.33, -2.5), (-0.15, 0.84, 0.75)),
              ("", (-0.12, -0.38, 1.54), (0.12, 0.06, 2.42), "koyu"), ("", (-0.13, 1.25, -2.4), (0.13, 1.53, 0.85), "koyu"), ("", (-0.25, 0.03, 3.7), (0.25, 0.5, 3.95), "koyu"), ("", (-0.13, -0.39, -0.82), (0.13, 0.07, 0.2), "koyu")],
        borrow=[(ROUND, (-0.75, 0.045, -0.1007))], rings=[("", (0, 1.851, 0.4973), 0.1238, 0.1954, 0.37, "siyah")], lens=[((0, 1.851, 0.21), 0.128)], tube=True, distance=0.12,
        erase=[("sol", (0.07, 0.27), (-1.32, -0.86))] + [(way, *box) for way in ("sag", "sol") for box in (((-0.17, 0.04), (1.48, 2.22)), ((0.07, 0.20), (-0.36, 0.17)), ((0.34, 0.46), (0.8, 1.12)), ((-0.36, -0.12), (2.8, 3.25)))]
        + [("sol", (-1.45, -0.48), (1.6, 2.28)), ("sag", (-1.45, -0.48), (1.6, 2.28))], moves={"sarjor": 0, "yedek": 0, "surgu": (0, 0, 0.03), "tetik": 0.30}, hold={"kundak": "agir"}),
    "vasak": Gun(
        "06", "karabina", 0.107, turned=90, drop=r"Object_(26|27|28|30|32) ", parts={"sarjor": "Object_24", "surgu": "Object_2[12]$", "tetik": "Object_13"},
        points=dict(tetik=(0, -0.37, 0.72), kabza=(0, -0.28, 1.42), kundak=(0, -0.145, -1.45), sarjor=(0, -0.26, 0), birak=(-0.17, -0.02, 0.44),
                    namlu=(0, 0.1, -2.916), kovan=(0.1, 0.34, -0.2), dipcik=(0, -0.3, 3.9), gez=(0, 0.838, 0.62), arpacik=(0, 0.838, -2)),
        borrow=[(WINDOW, (-0.375, -0.0388, -0.0484))], lens=[((0, 0.838, 0.62), 0.118)],
        paint=[("04 ", "siyah"), ("dark_brown", "siyah"), ("Object_21", "gri"), ("anodised", "koyu"), ("polyamide", "siyah"), ("resin", "kaucuk"), (".", "koyu")], **RIFLE),
    "lacin": Gun(
        "07", "karabina", 0.01008, turned=90,
        points=dict(tetik=(0, 3.1, -4.9), kabza=(0, 4.0, 2.7), kundak=(0, 2.4, -23.9), sarjor=(0, 1.2, 15.9), birak=(-3.4, 9.8, -15.6),
                    namlu=(0, 8.7, -39.9), kovan=(1.9, 9.6, 16.5), dipcik=(0, 2, 38.5), gez=(0, 16.5, 0.02), arpacik=(0, 16.5, -20)),
        cuts=[(None, (-1, 6.5, 12.3), (1, 9.1, 19.3)), ("sarjor", (-1.7, -11.7, 9.4), (1.7, 8.7, 19.85), "siyah"), ("tetik", (-0.9, 2.0, -5.35), (0.9, 5.05, -2.5)), ("surgu", (-5.3, 8.1, -18.1), (-1.7, 11.85, -14.6)),
              ("", (-2.1, 16.6, -15.1), (2.1, 17.5, -12.8), "koyu"), ("", (0.9, 5.8, -25.3), (2.7, 8.5, -18.6), "koyu"), ("", (-0.5, 5.8, -23.7), (0.5, 6.9, -20.8), "koyu"), ("", (0.7, 12.0, -15.4), (2.5, 13.7, -12.5), "koyu"), ("", (-0.8, 5.5, -26.8), (0.8, 7.5, -23.6), "koyu")],
        paint=[("02_-_Default", "bosluk")], erase=[("sag", (8.2, 10.3), (-21.6, -15.4)), ("sag", (3.4, 5.9), (27.4, 34.7))], moves={"sarjor": 0, "yedek": 0, "surgu": (0, 0, 0.03), "tetik": 0.30}, hold={"kundak": "agir"}),
    "simsek": Gun(
        "08", "keskin", 0.023, wipe=[("sag", (9.7, 13.9), (-39.3, -34.2)), ("sag", (0.62, 1.58), (22.3, 24.95)), ("sol", (6.95, 7.95), (-18.4, -14.75))], turned=180,
        points=dict(tetik=(-0.07, 1.45, 2.75), kabza=(-0.08, 1.85, 6.05), kundak=(-0.08, 2.65, -9.5), sarjor=(-0.08, 0.6, -3.95), surgu=(1.63, 3.37, 0.11), mil=(-0.08, 4.55, 0),
                    namlu=(-0.08, 4.5, -30.1), kovan=(0.6, 4.7, -1.2), dipcik=(-0.08, 1.5, 18.9), gez=(-0.08, 6.594, 2.95), arpacik=(-0.08, 6.594, -10.5)),
        cuts=[("surgu", (-0.72, 4.0, -0.26), (0.62, 5.1, 2.47)), ("surgu", (-0.06, 2.95, -0.72), (2.05, 4.82, 0.53)), ("tetik", (-0.18, 0.8, 2.15), (0.05, 2.4, 3.27)),
              ("", (-1.1, 5.5, -10.62), (0.95, 7.62, -10.28), "bosluk"), ("", (-0.9, 5.75, 2.6), (0.75, 7.45, 2.92), "bosluk"), ("", (-1.75, 5.9, -4.55), (1.6, 8.3, -3.2), "koyu"), ("", (-1.3, 4.7, -7.9), (1.1, 7.45, -0.78), "gri"),
              ("", (-1.4, 1.3, -26), (1.3, 3.8, -18.1), "koyu"), ("", (-0.62, -0.27, 9), (0.1, 1.36, 13.9), "koyu"), ("", (-0.9, -2, 14.4), (0.5, -1.2, 15.7), "koyu"), ("", (0.3, 1.55, 15.9), (1, 2.3, 17.9), "koyu"),
              ("", (-0.7, 3.8, -30.2), (0.6, 5.1, 1), "gri"), ("", (-1.2, 5.5, -10.8), (1, 7.7, 3.1), "siyah"), ("", (-0.9, 0.5, -8), (0.9, 4.4, 7.8), "koyu"), ("", (-1.2, 0.4, 6.8), (0.9, 4.2, 13.9), "koyu"),
              ("", (-0.95, 2.5, -18.1), (0.9, 3.5, -8.2), "koyu"), ("", (-1.5, 3.5, -16.7), (1.3, 4.25, -9.7), "koyu")],
        boxes=[("sarjor", (-0.58, 0.33, -5.5), (0.42, 2.0, -2.4), 1, "koyu"), ("", (-0.56, 0.529, -5.45), (0.40, 0.534, -2.45), 1, "bosluk")],
        erase=[("sag", (0.62, 3.1), (-7.7, -2.0)), ("sol", (0.62, 3.35), (-7.4, -1.6))], **BOLT),
    "akinci": Gun(
        "10", "karabina", 1, parts={"sarjor": "mag_10", "surgu": "bolt_carrier|charging_handle", "tetik": "trigger_9"},
        points=dict(tetik=(0, -0.068, 0.146), kabza=(0, -0.055, 0.215), kundak=(0, -0.025, -0.115), sarjor=(0, -0.078, 0.067), birak=(-0.02, -0.033, 0.108),
                    namlu=(0, 0, -0.566), kovan=(0.02, 0.02, 0.10), dipcik=(0, -0.04, 0.494), gez=(0, 0.0857, 0.159), arpacik=(0, 0.0857, -0.15)),
        borrow=[(SCOPE, (0.0276, -0.0955, 0.010))],
        paint=[("09 ", None), ("tan_|mag_fde|white", "kum"), ("Object_11 ", "kum"), ("Object_10 ", "toprak"), ("mag_base", "toprak"), ("plastic|polymer", "siyah"), ("bright", "gri"), (".", "koyu")], **RIFLE),
    "sipahi": Gun(
        "11", "karabina", 0.00845, grip=(-0.7, 0, 0), wipe=[("sol", (2.95, 3.95), (0.8, 1.85)), ("sol", (0.7, 2.1), (1.6, 2.5)), ("sol", (-0.95, 0.6), (1.06, 2.1)), ("sol", (3.3, 4.05), (8.12, 9.08)), ("sol", (3.3, 4.0), (4.8, 5.5))], drop="Silencer001|Grip002|MainBody003|Plane006",
        points=dict(tetik=(-2.79, -4.0, 13.3), kabza=(-2.79, -1, 22.2), kundak=(-2.79, 3.3, -15), sarjor=(-2.79, -2.4, 1.1), birak=(-5.3, 12.4, -10.9),
                    namlu=(-2.79, 7.35, -59.3), kovan=(-1.1, 9.6, 2), dipcik=(-2.79, -1, 61.6), gez=(-2.88, 16.98, 29.2), arpacik=(-2.88, 16.98, 6)),
        cuts=[(None, (1, -90, -200), (90, 90, 90)), ("sarjor", (-4.1, -15.25, -3.95), (-1.5, 2.9, 5.4), "siyah"), ("surgu", (-4.6, 8.3, -2.35), (-1.1, 11, 7.7), "gri"), ("tetik", (-3.2, -6.2, 12.5), (-2.4, -1.2, 14.8), "koyu"),
              ("", (-4.7, 15.2, 5.7), (-1.05, 18.7, 6.0), "bosluk"), ("", (-4.7, 15.2, 28.58), (-1.05, 18.7, 28.85), "bosluk")],
        paint=[("MainBody001", "koyu"), ("Grip001", "zeytin"), ("Scope001", "siyah")],
        erase=[("sag", (-1.8, 4.2), (13.0, 18.4)), ("sag", (0.6, 5.2), (-1.4, 4.8)), ("sol", (0.2, 5.6), (-3.0, 6.8))], **RIFLE),
    "kocbasi": Gun(
        "12", "pompali", 1, wipe=[("sag", (2.2, 3.5), (-32.7, -25.0)), ("sol", (2.45, 3.35), (-32.6, -25.5)), ("sag", (1.1, 1.8), (-15.1, -14.05)), ("arka", (-6.05, -2.85), (20, 35)), ("ust", (3, 9), (-11.1, -10.62), (-0.4, 0.35))], drop="Silencel|Shell_Low", parts={"pompa": "forend_Low|Switch_Low|Hinge_Low", "tetik": "trigger_Low"},
        points=dict(tetik=(-0.012, -0.006, 0.296), kabza=(-0.012, 0.002, 0.378), kundak=(-0.012, -0.012, -0.04), sarjor=(-0.012, 0, 0.205),
                    namlu=(-0.012, 0.045, -0.328), kovan=(0.012, 0.045, 0.19), dipcik=(-0.012, -0.03, 0.662), gez=(-0.0115, 0.110, 0.205), arpacik=(-0.0115, 0.110, -0.3)),
        cuts=PANES, erase=LABELS, borrow=[(SHELL, (-0.0325, 0.087, 0.0235))],
        lens=[((-0.0115, 0.110, 0.205), 0.0135)], paint=[("_S_3$", "kaucuk"), ("forend", "siyah"), ("_S_2$", "koyu")], tint=(2.0, 2.0, 2.1), distance=0.18,
        moves={"sarjor": 0, "pompa": (0, 0, 0.066), "tetik": 0.25}, hold={"kabza": "karabina"}),
    "gurz": Gun(
        "13", "pompali", 0.567, grip=(-1.2, 0.8, 20), wipe=[("sag", (3.2, 3.95), (-32.4, -24.9)), ("sag", (1.62, 2.15), (-22.45, -19.9)), ("sag", (3.1, 3.75), (-21.4, -16.6)), ("sag", (1.45, 2.14), (-15.75, -14.5)), ("sag", (-0.66, -0.15), (-14.7, -10.8)), ("sag", (4.4, 4.8), (-9.2, -8.0))], turned=90, axis="Barrel_Tube", roll=-15.7, parts={"surgu": "Mechanism_(Block|Charge|CylinderBolt)", "tetik": "Mechanism_Trigger"},
        points=dict(tetik=(-0.1325, -0.036, 0.205), kabza=(-0.134, -0.045, 0.325), kundak=(-0.113, 0.015, -0.20), sarjor=(-0.122, 0, 0.03),
                    namlu=(-0.081, 0.156, -0.786), kovan=(-0.108, 0.07, -0.0), dipcik=(-0.13, -0.16, 0.771), gez=(-0.1635, 0.089, 0.2145), arpacik=(-0.094, 0.184, -0.7195)),
        borrow=[(SHELL, (-0.024 - 0.122 * 0.567, 0.068 + 0.019, -0.1715 + 0.03 * 0.567 - 0.01))], paint=[("HandGuard|Stock_|Cap_|12 ", "siyah"), ("Barrel_Tube|Choke|AmmoTube", "gri"), (".", "koyu")],
        moves={"sarjor": 0, "surgu": (0, 0, 0.05), "tetik": 0.25}, hold={"kabza": "karabina"}, fire="karabina"),
    "topuz": Gun(
        "15", "pompali", 1, grip=(1.8, 0.3, -20), wipe=[("sag", (2.8, 3.8), (-9.2, -8.2)), ("sag", (3.1, 3.7), (-7.4, -6.1)), ("sol", (2.8, 3.8), (-9.2, -8.35)), ("sol", (3.05, 3.75), (-7.6, -5.8)), ("alt", (-12, -5), (8.15, 11.6), (-1.3, 1.3)), ("sol", (1.3, 2.1), (-3.05, -2.2)), ("sol", (8.5, 9.15), (-19.05, -18.45))], turned=90,
        points=dict(tetik=(0, 0.195, 0.252), kabza=(0, 0.222, 0.335), kundak=(0, 0.228, 0.05), sarjor=(0, 0.2465, 0.197), mentese=(0, 0.232, 0.170), yatak1=(-0.0168, 0.2645, 0.187), yatak2=(0.0168, 0.2645, 0.187),
                    namlu=(0, 0.265, -0.114), kovan=(0.02, 0.265, 0.2), dipcik=(0, 0.15, 0.45), gez=(0, 0.324, 0.180), arpacik=(0, 0.324, -0.3)),
        cuts=[(None, (-0.04, 0.224, 0.226), (0.04, 0.29, 0.275)), (None, (-0.0245, 0.22, 0.185), (-0.0225, 0.25, 0.29)), (None, (0.0225, 0.22, 0.185), (0.0245, 0.25, 0.29)), (None, (-0.004, 0.16, 0.275), (0.009, 0.214, 0.311)),
              ("tetik", (-0.006, 0.18, 0.237), (0.006, 0.23, 0.28)), ("", (-0.04, 0.2, 0.18), (0.04, 0.29, 0.2235)), ("namlu", (-0.04, 0.215, -0.12), (0.04, 0.29, 0.2265))],
        boxes=[("namlu", (-0.0095, 0.277, 0.06), (0.0095, 0.285, 0.205), 1, "koyu")], borrow=[(replace(ROUND, cuts=[("namlu", *c[1:]) if c[0] == "" else c for c in ROUND.cuts]), (-0.75, 0.1985, 0.06)), (SHELL, (-0.0205 - 0.0168, 0.068 + 0.2645, 0.187 - 0.1715))],
        rings=[("namlu", (0, 0.324, 0.2065), 0.0114, 0.0180, 0.034, "siyah")], lens=[((0, 0.324, 0.180), 0.0118)], paint=[("04 ", "siyah"), ("mat_01", "siyah/koyu"), ("mat_02", "siyah/gri")],
        moves={"sarjor": 0, "yedek": 0, "namlu": 38, "tetik": 0.25}, hold={"kabza": "karabina"}, fire="karabina", distance=0.12),
    "balyemez": Gun(
        "16", "agir", 0.85, turned=180, mirrored=True,
        points=dict(tetik=(0, 0.012, 0.148), kabza=(0, 0.03, 0.243), kundak=(0, 0.055, -0.135), sarjor=(0, 0.06, 0.042), kol=(0.075, 0.135, 0.125), kapak=(0, 0.165, -0.022), serit=(0, 0.155, 0.04),
                    namlu=(0, 0.145, -0.607), kovan=(0.035, 0.12, 0.05), dipcik=(0, 0.07, 0.61), gez=(0, 0.2695, 0.3205), arpacik=(0, 0.2695, 0.1)),
        cuts=[("sarjor", (-0.07, -0.045, -0.003), (0.07, 0.08, 0.087), "zeytin"), ("surgu", (0.012, 0.118, 0.105), (0.082, 0.158, 0.25)), ("tetik", (-0.0065, -0.004, 0.13), (0.0065, 0.043, 0.178)), ("kapak", (-0.055, 0.15, -0.03), (0.055, 0.31, 0.37)),
              (None, (-0.3, -0.31, -0.43), (0.3, 0.04, -0.36)), (None, (0.03, 0.17, -0.21), (0.09, 0.30, -0.04))],
        lens=[((0, 0.2695, 0.3205), 0.0186)], tube=True, paint=[(".", "koyu")], zones=[((-0.05, -0.12, 0.18), (0.05, 0.045, 0.33), "siyah"), ((-0.06, -0.04, 0.42), (0.06, 0.2, 0.63), "siyah")], moves={"sarjor": 0, "surgu": (0, 0, 0.075), "kapak": 1.0, "tetik": 0.25}),
}


# ------------------------------------------------------------------ Model

def opened(gun, tools):
    """Ham modelin işe yarayan parçaları, metre ve doğru yönle: [(ad, malzeme, parça, Mesh)] ve temizlenmiş dokuları."""
    godot, source, work = tools
    folder = f"{work}/{gun.source}"
    if not os.path.exists(folder + "/veri.bin"):
        os.makedirs(folder, exist_ok=True)
        home = glob.glob(f"{source}/{gun.source}-*")[0].replace("\\", "/")
        ham.tool(godot, "ac.gd", (glob.glob(home + "/*.glb") + glob.glob(home + "/*.fbx"))[0].replace("\\", "/"), folder)
        ham.attach(home, folder)
    raw, notes = ham.read(folder)
    out, skins = [], {}
    for name, material, mesh in raw:
        if gun.drop and re.search(gun.drop, name + " " + material):
            continue
        mesh = mesh.moved(gun.turning)
        if gun.mirrored:
            flat, mesh = mesh.flat, Mesh(mesh.points * [-1, 1, 1], mesh.normals * [-1, 1, 1], mesh.uv, mesh.faces[:, ::-1])
            mesh.flat = flat
        if material not in skins:
            skins[material] = doku.Skin(notes[material], folder)
        part = next((p for p, k in gun.parts.items() if re.search(k, name)), "")
        owner = np.zeros(len(mesh.faces), int)  # 0: adına göre, k: k. kutuya göre
        if gun.cuts:
            label, corners = ham.joined(mesh.points, mesh.faces), mesh.points[mesh.faces]
            low, high = np.full((label.max() + 1, 3), np.inf), np.full((label.max() + 1, 3), -np.inf)
            np.minimum.at(low, label, corners.min(1))
            np.maximum.at(high, label, corners.max(1))
            for k, (_, a, b, *_) in reversed(list(enumerate(gun.cuts, 1))):
                a, b = gun.box(a, b)
                owner[((low > a) & (high < b)).all(1)[label]] = k
        for k in np.unique(owner):
            part_, _, _, *paint = gun.cuts[k - 1] if k else (part, 0, 0)
            if part_ is not None:
                out.append((name + "".join(f"*{p}*" for p in paint), material, part_, mesh.part(owner == k)))
    for material, skin in skins.items():
        mine = [m for _, b, _, m in out if b == material]
        skin.chart(mine)
        for way, across, along in gun.erase:
            wide = (-9, 9)
            box = {"ust": (across, wide, along), "arka": (along, across, wide)}.get(way, (wide, across, along))
            for m in mine:
                skin.erase(m, 0.0003, np.array(FACING[way]), *gun.box(*zip(*box)))
        skin.calm(*gun.calm)
        skin.layers[0] = skin.layers[0] * np.array(gun.tint, np.float32)
        skin.small.clear()
    return out, skins


def load(gun, tools):
    """Parçalar gövde uzayında: {parça: [(yüzey, Mesh)]}, yüzeylerin dokuları ve boyaları. Yüzey: malzeme + boya."""
    pieces, skins = opened(gun, tools)
    level = np.eye(4)
    if gun.axis:
        p = np.concatenate([ham.spots(m, *ham.sprinkle(m, 0.002)) for a, _, _, m in pieces if re.search(gun.axis, a)])
        along = np.linalg.eigh(np.cov((p - p.mean(0)).T))[1][:, -1]
        level = pose(turn([0, 0, 1], np.radians(gun.roll)) @ swing(along * -np.sign(along[2]), np.array([0.0, 0, -1])), np.zeros(3))
    for other, place in gun.borrow:  # Ham modeli eğik duran silahta alınan parça, silah doğrulunca düz kalsın diye tersine eğilir.
        more, looks = opened(other, tools)
        corners = np.concatenate([m.points for *_, m in more])
        middle = (corners.min(0) + corners.max(0)) / 2
        put = shift(middle + place) @ pose(level[:3, :3].T, np.zeros(3)) @ shift(-middle)
        pieces += [(name, f"{other.source} {material}", part, mesh.moved(put)) for name, material, part, mesh in more]
        skins |= {f"{other.source} {material}": skin for material, skin in looks.items()}
    at = {k: level[:3, :3] @ (np.array(v, float) * gun.scale) for k, v in gun.points.items()}
    place = shift(np.array(el.RECORDS[gun.record]["yer"]["tetik"], float) - at["tetik"]) @ level
    gun.points, gun.place = {k: v + place[:3, 3] for k, v in at.items()}, place
    parts, looks, paints = {}, {}, {}

    def add(part, skin, material, paint, mesh):
        surface = f"{material}|{paint}"
        looks[surface], paints[surface] = skin, paint
        parts.setdefault(part, []).append((surface, isik.unwrap(mesh) if skin.flat else mesh))

    pieces = [(name, material, part, mesh.moved(shift(sum((np.array(v, float) for k, v in gun.slide if re.search(k, name)), np.zeros(3))))) for name, material, part, mesh in pieces]
    for name, material, part, mesh in pieces:
        paint = next((p for k, p in [*((r"\*%s\*" % p, p) for p in PAINTS), *gun.paint] if re.search(k, f"{name} {material}")), None)
        left, middle = np.ones(len(mesh.faces), bool), mesh.points[mesh.faces].mean(1)
        for low, high, other in [*gun.zones, (None, None, paint)]:
            mine = left
            if low is not None:
                low, high = gun.box(low, high)
                mine = left & ((middle > low) & (middle < high)).all(1)
            if mine.any():
                add(part, skins[material], material, other, mesh.part(mine).moved(place))
            left = left & ~mine
    plain = doku.Skin({"olcek": (1, 1), "kayma": (0, 0), "puruz": 0.6, "metal": 0, "renk": (1, 1, 1)}, "")
    for part, low, high, way, paint in gun.boxes:
        add(part, plain, "kutu", paint, block(*gun.box(low, high), way).moved(place))
    for part, middle, inner, outer, long, paint in gun.rings:
        add(part, plain, "halka", paint, ring(np.array(middle) * gun.scale, inner * gun.scale, outer * gun.scale, long * gun.scale).moved(place))
    gun.glass = [disc(np.array(middle) * gun.scale, radius * gun.scale).moved(place) for middle, radius in gun.lens]
    return parts, looks, paints


def block(low, high, way):
    """Eksenlere paralel kutu. way -1: yüzleri içeri bakar, üstü açıktır."""
    points, normals, faces = [], [], []
    for axis in range(3):
        for side in (0, 1):
            if way < 0 and axis == side == 1:
                continue
            u, v = (axis + 1) % 3, (axis + 2) % 3
            corner = np.array([[low, high][side]] * 4, float)
            corner[:, u], corner[:, v] = np.array([low[u], high[u], high[u], low[u]]), np.array([low[v], low[v], high[v], high[v]])
            normal = np.eye(3)[axis] * (2 * side - 1) * way
            order = [[0, 1, 2], [0, 2, 3]] if (side == 1) == (way > 0) else [[0, 2, 1], [0, 3, 2]]
            faces += [[len(points) + k for k in f] for f in order]
            points += list(corner)
            normals += [normal] * 4
    return Mesh(np.array(points), np.array(normals), np.full((len(points), 2), 0.5), np.array(faces))


def ring(middle, inner, outer, long, sides=48):
    """Arka ağzı middle'da duran, kenarları kırık, içi boş halka."""
    cut = (outer - inner) * 0.18
    line = np.array([(outer, -long), (outer, -cut), (outer - cut, 0), (inner + cut, 0), (inner, -cut), (inner, -long)])  # Kesiti: (yarıçap, ileri)
    a = np.arange(sides + 1) * 2 * np.pi / sides
    points, normals, faces = [], [], []
    for (r0, z0), (r1, z1) in zip(line, line[1:]):
        away = unit(np.array([z0 - z1, r1 - r0]) * -1)
        k = len(points) * (sides + 1) + np.arange(sides)
        for r, z in ((r0, z0), (r1, z1)):
            points.append(np.stack([r * np.cos(a), r * np.sin(a), 0 * a + z], -1) + middle)
            normals.append(np.stack([away[0] * np.cos(a), away[0] * np.sin(a), 0 * a + away[1]], -1))
        faces += [np.stack([k, k + 1, k + sides + 2], -1), np.stack([k, k + sides + 2, k + sides + 1], -1)]
    points, normals, faces = np.concatenate(points), np.concatenate(normals), np.concatenate(faces)
    f = points[faces]
    out = np.einsum("ni,ni->n", np.cross(f[:, 1] - f[:, 0], f[:, 2] - f[:, 0]), normals[faces].mean(1)) > 0
    faces[~out] = faces[~out][:, ::-1]
    return Mesh(points, normals, np.full((len(points), 2), 0.5), faces)


def disc(middle, radius, sides=24):
    """Arkaya bakan yuvarlak cam."""
    a = np.arange(sides) * 2 * np.pi / sides
    points = np.concatenate([[middle], middle + radius * np.stack([np.cos(a), np.sin(a), 0 * a], -1)])
    k = np.arange(sides)
    return Mesh(points, np.tile([0.0, 0, 1], (sides + 1, 1)), np.stack([points[:, 0], points[:, 1]], -1) * 10, np.stack([0 * k, k + 1, (k + 1) % sides + 1], -1))


def painted(paints, skins):
    """Pişerken boyalı yüzeyi ortak boyasına çeken işlev: lekeler silikleşir, renk tonu boyadan gelir."""
    def paint(surface, color, rough, metal, normal):
        if paints[surface] is None:
            return color, rough, metal, normal
        if "/" in paints[surface]:  # "ahşabın boyası/metalin boyası": ahşap, doygun renginden tanınır; damarı ne renkte ne kabartmada kalır
            wood, steel = paints[surface].split("/")
            share = np.clip(((color.max(-1) - color.min(-1)) / (color.max(-1) + 0.003) - 0.70) / 0.15, 0, 1).astype(np.float32)
            share = cv2.GaussianBlur(cv2.morphologyEx(share, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8)), (0, 0), 1.5)
            tint, target, metallic, _ = PAINTS[wood]
            wood = (np.array(tint, np.float32) / 255) ** 2.2, target, metallic, np.array([0, 0, 1], np.float32)
            return tuple(s + (w - s) * (share[..., None] if s.ndim > share.ndim else share) for w, s in zip(wood, (*cover(steel, surface, color, rough, metal), normal)))
        return *cover(paints[surface], surface, color, rough, metal), normal

    def cover(name, surface, color, rough, metal):
        tint, target, steel, keep = PAINTS[name]
        tone, usual = skins[surface].tone
        light = np.clip((color.mean(-1, keepdims=True) + 0.01) / (tone + 0.01), 0.4, 1.8) ** keep
        return (np.array(tint, np.float32) / 255) ** 2.2 * light, np.clip(target + (rough - usual) * keep, 0.22, 0.95), np.full_like(metal, steel)
    return paint


# ------------------------------------------------------------------ Yazma

SCENE = """[remap]

importer="scene"
type="PackedScene"

[deps]

source_file="res://{path}"

[params]

meshes/ensure_tangents=true
meshes/generate_lods=false
meshes/create_shadow_meshes=false
meshes/light_baking=0
animation/import=true
animation/fps=60
animation/trimming=false
animation/remove_immutable_tracks=false
"""


def scene(model, path):
    model.save(ROOT + path)
    with open(ROOT + path + ".import", "w", encoding="utf-8", newline="\n") as f:
        f.write(SCENE.format(path=path))


def make(name, gun, tools):
    """Silahın dokuları, uzak modeli ve eldeki ağları (elsiz)."""
    parts, skins, paints = load(gun, tools)
    total = lambda p: sum(len(m.faces) for list_ in p.values() for _, m in list_)
    print(f"    ham {total(parts)} üçgen; parçalar:", {p or "govde": sum(len(m.faces) for _, m in l) for p, l in parts.items()})
    seen = ham.shell(parts)
    flat = [(p, s, m) for p, list_ in seen.items() for s, m in list_]
    ladders = ham.steps(tools[0], f"{tools[2]}/{gun.source}", [m for _, _, m in flat])
    near, worst = ham.lighten(ladders, NEAR)
    print(f"    görünen {total(seen)}, elde {sum(map(len, near))} (hata {worst:.4f})")

    # Doku yakın modele göre pişer; uzak model ondan azaltılır, aynı yaprağın küçüğünü kullanır.
    rear = gun.points["gez"][2]

    def share(middle, facing):
        """Silah sağda durur: solu, üstü ve arkası yakından görünür; sağına, altına ve namlu ucuna daha az doku düşer."""
        return np.clip(1.15 - abs(middle[2] - rear) * 1.1, 0.5, 1) * (0.6 if facing[0] > 0.6 or facing[1] < -0.6 or facing[2] < -0.6 else 1)

    meshes = [m for _, _, m in flat]
    uvs, color, orm, bump = doku.bake([(s, m) for _, s, m in flat], skins, SHEET, painted(paints, skins), share)
    isik.polish(meshes, uvs, color, orm, bump)
    shades = isik.shade(meshes)
    shades = [(f, s, v if not skins[surface].shaded else v ** 0.4) for (f, s, v), (_, surface, _) in zip(shades, flat)]
    sky = cv2.resize(isik.spread(meshes, uvs, shades, SHEET // 2), (SHEET, SHEET), interpolation=cv2.INTER_LINEAR)
    orm[..., 0] *= sky
    color *= (0.55 + 0.45 * sky)[..., None]
    orm[..., 1] = 0.25 + orm[..., 1] * 0.75  # Eldeki silah parlayıp göz almasın.
    color, orm, bump = doku.coded(color, orm, bump)

    solid = {}
    for (part, _, m), uv, faces in zip(flat, uvs, near):
        if len(faces):
            solid.setdefault(part, []).append(Mesh(m.points, m.normals, uv, faces).part(slice(None)))
    solid = {part: join(list_) for part, list_ in solid.items()}
    spare(name, gun, solid)
    sheets(name, gun, solid, color, orm, bump)
    describe(name, gun, solid)
    return solid


def sheets(name, gun, solid, color, orm, bump):
    """Yaprağın üç resmi (renk, pürüz-metal-gölge, kabartma): kalan yazılar silinir, yakın ve uzak boyları yazılır."""
    for way, (low, high), (front, back), (left, right) in ((*box, (-900, 900))[:4] for box in gun.wipe):
        for image in (color, orm, bump):
            doku.wipe(image, solid.values(), np.array(FACING[way]), np.array([left, low, front]) / 100, np.array([right, high, back]) / 100)

    def save(end, image, size, kind, quality, fine=False):
        write(f"{name}_{end}.jpg", cv2.resize(image, (size, size), interpolation=cv2.INTER_AREA)[..., ::-1], kind, quality, fine)

    save("renk", color, SHEET, "renk", 92, True)
    save("normal", bump, SHEET, "normal", 91)
    save("arm", orm, SHEET // 2, "veri", 90)
    save("uzak_renk", color, SHEET // 2, "renk", 90)
    save("uzak_normal", bump, SHEET // 4, "normal", 90)
    save("uzak_arm", orm, SHEET // 4, "veri", 88)


def spare(name, gun, solid):
    """Uzak model: eldekinin aynı yaprağı kullanan, azaltılmış kopyası."""
    distant = {part: m for part, m in zip(solid, uzak.thin(list(solid.values()), FAR, [k for k, p in enumerate(solid) if p == "sarjor"])) if m}

    small = Writer()
    body = small.node("govde", 0, mesh=small.mesh("govde", [(name + "_uzak", join([m for p, m in distant.items() if p != "sarjor"])), *(("mercek", g) for g in gun.glass)]))
    if "sarjor" in distant:
        small.node("sarjor", body, mesh=small.mesh("sarjor", [(name + "_uzak", distant["sarjor"])]))
    scene(small, f"{OUT}{name}_uzak.glb")


def dress(name, gun, solid, arms, records):
    """Eldeki model: silahın ağları, eller ve hareketler."""
    record = records(gun.record)
    if gun.fire:
        record = record.firing(records(gun.fire))
    if "yedek" in gun.moves:
        solid["yedek"] = solid["sarjor"]
    holds = {place: (records(other), "Idle", gun.points[place]) for place, other in gun.hold.items()}
    motions = el.adapt(gun, record, arms, solid, holds)
    el.aim(motions, gun.points["gez"], gun.points["arpacik"], gun.distance)

    model = Writer()
    glass = [("cam_boru" if gun.tube else "cam", g) for g in gun.glass]
    lid = next((p for p in ("kapak", "namlu") if p in solid), "")  # Dürbün kapağın ya da kırılan namlunun üstündeyse camı da onunla gider.
    body = model.node("govde", 0, mesh=model.mesh("govde", [(name, solid.pop("")), *([] if lid else glass)]))
    nodes = {"": body} | {p: model.node(p, body, mesh=model.mesh(p, [(name, m), *(glass if p == lid else [])])) for p, m in solid.items()}
    nodes |= arms.write(model, body, record.size)
    for clip, tracks in motions.items():
        count = len(tracks[""])
        rest = {p: np.broadcast_to(np.eye(4), (count, 4, 4)) for p in solid if p not in tracks}
        model.clip(clip, {nodes[k]: m for k, m in (tracks | rest).items() if k in nodes})
    scene(model, f"{OUT}{name}.glb")


def write(name, image, kind, quality, fine):
    sys.path.insert(0, ROOT + "Kaynak")
    os.chdir(ROOT)
    from hazirla import save
    save("silah/" + name, image, kind, quality, fine)


def describe(name, gun, solid):
    """ArmoryModels.cs satırının ölçüleri (gövde uzayında)."""
    at = gun.points
    magazine = at["sarjor"]
    if "sarjor" in solid:
        p = solid["sarjor"].points
        low = p[p[:, 1] < at["sarjor"][1], 2]
        magazine = np.array([p[:, 0].min() + 0.004, (p[:, 1].min() + at["sarjor"][1]) / 2, low.mean()]) if len(low) else p.mean(0)
    print("    kod:", ", ".join(f"{k}: new({', '.join(f'{v:.3f}f' for v in p)})" for k, p in {
        **({"tube": [*gun.glass[0].points[0], np.ptp(gun.glass[0].points[:, 0]) / 2]} if gun.tube else {}), "muzzle": at["namlu"], "port": at["kovan"], "butt": at["dipcik"], "sight": at["gez"], "grip": at["kabza"], "fore": at["kundak"], "magazine": magazine}.items()))


def main():
    godot, source, work, *names = [a for a in sys.argv[1:] if not a.startswith("--")]
    hands, thin, words = "--eller" in sys.argv, "--uzak" in sys.argv, "--yazi" in sys.argv
    arms, cache = el.Arms(), {}

    def records(name):
        if name not in cache:
            cache[name] = el.Record(name, arms)
        return cache[name]

    rows = dict(GUNS)
    for path in sorted(glob.glob(os.path.dirname(os.path.abspath(__file__)) + "/guns_*.py")):
        rows |= importlib.import_module(os.path.basename(path)[:-3]).GUNS
    for name in names or rows:
        print(name, flush=True)
        gun, kept, anchor = rows[name], f"{work}/{name}.pkl", el.RECORDS[rows[name].record]["yer"]["tetik"]
        if (hands or thin or words) and os.path.exists(kept):
            solid, points, gun.glass, old, *place = pickle.load(open(kept, "rb"))
            # Tutuş noktaları tablodan yeniden okunur: kabzayı kaydırmak için silahı baştan üretmek gerekmez.
            gun.points = {k: (place[0] @ [*np.array(v, float) * gun.scale, 1])[:3] for k, v in gun.points.items()} if place else points
            if thin:
                spare(name, gun, solid)
            if words:
                sheets(name, gun, solid, *(cv2.imread(f"{OUT}{name}_{end}.jpg")[..., ::-1].copy() for end in ("renk", "arm", "normal")))
            if not hands:
                continue
        else:
            solid, old = make(name, gun, (godot, source, work)), anchor
            pickle.dump((solid, gun.points, gun.glass, old, gun.place), open(kept, "wb"))
        if tuple(old) != tuple(anchor):
            raise SystemExit(f"{name}: kaydın tetik yeri değişmiş, --eller yetmez")
        dress(name, gun, solid, arms, records)


if __name__ == "__main__":
    main()
