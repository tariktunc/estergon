"""Tabancalar ve hafif makineliler: uret.py bu tabloyu da okur."""
from uret import SQUARE, Gun

SMALL = dict(limit=(18000, 3000))
PISTOL = dict(hold={}, distance=0.30, **SMALL)
SLIDE = {"sarjor": 0, "surgu": (0, 0, 0.046), "tetik": 0.22}

HAMMER = SLIDE | {"horoz": 0.7}
SMG = {"sarjor": 0, "yedek": 0, "tetik": 0.25}

GUNS = {
    "sahbaz": Gun(
        "18", "tabanca", 0.1, turned=-90, drop="_glass_|low_001|mag_002", rake=16,
        parts={"sarjor": "/(BezierCircle_low|follower_low|mag_001|mag_exten_low)/", "surgu": "/(slide_low|slide2_low|rear_sight|indicator|opticcut|opticcutbolt)", "tetik": "/trigger[12]_low/"},
        points=dict(tetik=(0, 0.16, 0.01), kabza=(0, 0.015, 0.875), kundak=(0, -0.085, 0.695), sarjor=(0, -1.05, 0.80), cekme=(0, 0.55, 0.75),
                    namlu=(0, 0.55, -1.494), kovan=(0.13, 0.60, 0.0), dipcik=(0, 0, 1.0), gez=(0, 0.854, 0.20), arpacik=(0, 0.854, -1.4)),
        lens=[((0, 0.854, -0.13), (0.108, 0.069))], tint={"slide_low|frame_low": (0.27, 0.28, 0.295)}, darkest=62,
        erase=[("sol", (0.43, 0.63), (-0.18, 0.38)), ("sol", (0.47, 0.54), (-0.82, -0.70)), ("sol", (0.32, 0.40), (0.51, 0.80)), ("sag", (0.33, 0.41), (0.51, 0.80)), ("sag", (0.755, 0.79), (-0.16, 0.04)), ("sol", (0.79, 0.88), (-0.17, -0.09)),
               ("sol", (0.36, 0.44), (-1.1, -0.78)), ("sag", (0.36, 0.44), (-1.1, -0.78)), ("sol", (-0.36, -0.19), (0.63, 0.77), "desen"), ("sag", (-0.35, -0.21), (0.68, 0.83), "desen")],
        moves=SLIDE, **PISTOL),
    "balaban": Gun(
        "30", "tabanca", 0.01, turned=180, drop="BulletCase|/Bullet_low", rake=9,
        parts={"sarjor": "/(Magazine|MagazineBase|BaseInside)_low", "surgu": "Group001", "tetik": "/Trigger_low", "horoz": "/Hammer_low"},
        points=dict(tetik=(0, 19.2, 5.4), kabza=(0, 17.2, 12.9), kundak=(0, 16.2, 10.1), sarjor=(0, 10.6, 10.2), cekme=(0, 23.6, 11.2), horoz=(0, 21.6, 12.9),
                    namlu=(0, 23.7, -10.84), kovan=(1.3, 24.5, 4.5), dipcik=(0, 17, 14.5), gez=(0, 26.2, 11.1), arpacik=(0, 26.2, -9.7)),
        paint=[("/Grip_low", "kaucuk"), ("_Magazine_|Sight", "siyah"), ("Trigger|Hammer|Switch|Button|SlideHolder|Safety|GripBolt|BoltB", "koyu"), (".", "celik")],
        erase=[(way, (14.9, 16.7), (9.4, 11.2), "desen") for way in ("sag", "sol")] + [(way, (21.8, 22.9), (-10.2, -8.1)) for way in ("sag", "sol")]
        + [("sol", (21.8, 23.0), (-2.8, 2.9)), ("sag", (21.8, 23.0), (-2.2, 3.5)), ("sag", (20.5, 21.5), (6.5, 9.7))], moves=HAMMER, **PISTOL),
    "cavus": Gun(
        "33", "tabanca", 0.00048, turned=-90, rake=12,
        points=dict(tetik=(0, 24, -15), kabza=(0, -17, 167), kundak=(0, -38, 116), sarjor=(0, -140, 136), cekme=(0, 118, 114), horoz=(0, 82, 158),
                    namlu=(0, 117.5, -205), kovan=(17, 132, -25), dipcik=(0, 0, 200), gez=(0, 150.5, 139), arpacik=(0, 150.5, -180)),
        cuts=[("", (-22.5, 92, -56), (22.5, 142, 8), "gri"), ("", (-27, 60, -60), (27, 97.5, 6), "koyu"), ("surgu", (-26, 67, -201), (26, 153, 172), "gri"), ("horoz", (-9, 75, 150), (9, 124, 196), "koyu"), ("tetik", (-10, -2, -35), (10, 58, 25), "koyu"),
              ("sarjor", (-16, -138, 25), (16, 129, 192), "siyah"), ("sarjor", (-23, -142, 77), (23, -134, 194), "siyah"), ("", (-27, -137, 48), (-20, 96, 190), "kaucuk"), ("", (20, -137, 48), (28, 96, 190), "kaucuk"), ("", (-18, 100, -207), (18, 135, 11), "celik")],
        paint=[(".", "koyu")], moves=HAMMER, **PISTOL),
    "kuzgun": Gun(
        "34", "tabanca", 0.1, drop="/Bullet_low", rake=13, slide=[("/(Upper|Rear_sight|Front_sight|Pusher|Screws)_low", (0, 0, -0.047))],
        parts={"sarjor": "/(Mag|Mag_cap)_low", "surgu": "/(Upper|Rear_sight|Front_sight|Pusher|Screws)_low", "tetik": "/Trigger_low", "horoz": "/Hammer_low"},
        points=dict(tetik=(0, 0.09, -0.03), kabza=(0, -0.11, 0.835), kundak=(0, -0.21, 0.57), sarjor=(0, -0.70, 0.60), cekme=(0, 0.54, 0.60), horoz=(0, 0.36, 0.72),
                    namlu=(0, 0.548, -0.999), kovan=(0.13, 0.62, -0.05), dipcik=(0, 0, 0.95), gez=(0, 0.714, 0.70), arpacik=(0, 0.714, -0.85)),
        erase=[("alt", (-0.155, 0.16), (0.66, 0.79), "", "/Mag_cap"), ("alt", (0.02, 0.10), (-0.19, -0.11), "", "/Lower"), ("sag", (0.505, 0.585), (-0.25, -0.03), "", "/Barrel"), ("sag", (0.30, 0.385), (-0.03, 0.47)), ("sol", (0.535, 0.632), (-0.29, 0.17)), ("sag", (-0.235, -0.135), (0.41, 0.685), "desen"), ("sol", (-0.235, -0.135), (0.41, 0.685), "desen")],
        paint=[("/(Upper|Rear|Front|Pusher|Screws)", "siyah"), ("/Barrel", "gri"), ("/Lower|/Mag_cap", "kaucuk"), (".", "koyu")], moves=HAMMER, **PISTOL),
    "demir": Gun(
        "37", "tabanca", 1.1, turned=180, drop=r"^(?!.*low_001/)", rake=17, parts={"sarjor": "empty magazine", "surgu": "sighting_device", "tetik": "trigger", "horoz": "hammer"},
        points=dict(tetik=(-0.074, -0.049, 0.0036), kabza=(-0.074, -0.067, 0.0775), kundak=(-0.074, -0.076, 0.057), sarjor=(-0.074, -0.120, 0.067), cekme=(-0.074, -0.018, 0.046), horoz=(-0.074, -0.030, 0.069),
                    namlu=(-0.074, -0.0185, -0.090), kovan=(-0.062, -0.008, 0.0), dipcik=(-0.074, -0.06, 0.09), gez=(-0.074, -0.0015, 0.062), arpacik=(-0.074, -0.0015, -0.084)),
        cuts=[("", (-0.0885, -0.120, 0.035), (-0.078, -0.038, 0.089), "kaucuk"), ("", (-0.0695, -0.120, 0.035), (-0.058, -0.038, 0.089), "kaucuk")],
        paint=[("barrel", "celik"), ("magazine", "siyah"), ("hammer|trigger|slide_stop|safety|realiser", "gri"), (".", "koyu")], calm=(0.08, 0.6),
        erase=[("sag", (-0.0168, -0.0112), (-0.0155, 0.0068)), ("sag", (-0.0168, -0.0118), (-0.0535, -0.0338)), ("sag", (-0.0246, -0.0205), (-0.0534, -0.0338)), ("sol", (-0.0176, -0.0113), (-0.0327, 0.0096)),
               ("sol", (-0.0300, -0.0225), (-0.0278, 0.0034)), ("sol", (-0.1113, -0.0997), (0.0661, 0.0778), "duz")],
        moves=HAMMER, **PISTOL),
    "altipatlar": Gun(
        "38", "tabanca", 1, special="toplu", drop="/Bullet|/Case|Dot_0|Lense",
        parts={"top": "/Cylinder_Revolver", "cikarici": "/Ratchet", "kol": "/Crane_Revolver", "tetik": "/Trigger/", "horoz": "/Hammer/"},
        points=dict(tetik=(0, -0.050, 0.0100), kabza=(0, -0.066, 0.100), kundak=(0, -0.080, 0.080), sarjor=(0, -0.120, 0.090), cekme=(0, 0.016, 0.050), horoz=(0, -0.016, 0.047),
                    eksen=(0, 0, 0), mense=(-0.003, -0.029, 0), itme=(0, 0, -0.081), namlu=(0, 0.015, -0.147), kovan=(0.02, 0, 0.02), dipcik=(0, -0.05, 0.115), gez=(0, 0.0555, -0.045), arpacik=(0, 0.0555, -0.140)),
        lens=[((0, 0.0555, -0.0455), (0.0115, 0.0085))], cuts=[("", (-0.02, -0.125, 0.028), (0.02, 0, 0.118), "kaucuk")],
        paint=[("Flashlight|RedDotScope", "siyah"), ("Cylinder|Ratchet|/Trigger/|/Hammer/", "gri"), (".", "koyu")],
        erase=[("sag", (0.0425, 0.047), (-0.064, -0.038)), ("sag", (-0.0145, -0.006), (-0.134, -0.118)), ("sag", (-0.032, -0.021), (-0.035, 0.002)), ("sag", (0.0102, 0.0195), (-0.135, -0.122)), ("sag", (-0.0060, 0.0058), (-0.0795, -0.0506)), ("sag", (-0.0352, -0.0243), (0.0628, 0.0752)),
               ("sol", (0.0545, 0.061), (-0.061, -0.049)), ("sol", (0.0415, 0.048), (-0.038, -0.030)), ("sol", (-0.0145, -0.006), (-0.134, -0.113)), ("sol", (-0.0355, -0.0160), (0.0300, 0.0485)), ("sol", (-0.0050, 0.0060), (0.0365, 0.0425)), ("sol", (-0.0230, -0.0108), (-0.0425, -0.0262), "", "Revolver_body_Revolver_0"), ("sol", (0.0138, 0.0193), (-0.0828, -0.0503)), ("sol", (-0.0352, -0.0240), (0.0628, 0.0747))],
        moves={"tetik": 0.35}, calm=(0.08, 0.6), **PISTOL),
    "tazi": Gun(
        "22", "karabina", 0.01, turned=-9.95, tilt=(4.16, 15.2),
        points=dict(tetik=(0.25, 0.1, 6.05), kabza=(0.25, 1.0, 12.9), kundak=(0.25, 5.5, -14), sarjor=(0.25, -1.4, -1.0), birak=(-1.6, 3.4, 0.4),
                    namlu=(0.25, 7.6, -35.04), kovan=(2.3, 7.6, -1.0), dipcik=(0.25, 6.6, 34.9), gez=(0.19, 13.556, 7.42), arpacik=(0.21, 13.54, -18.8)),
        rings=[("", (0.19, 13.556, 7.42), 0.26, 0.38, 0.28, "siyah")], distance=0.08,  # Gez deliği iğne ucu kadardı: yerine halka
        cuts=[(None, (-0.16, 13.36, 7.15), (0.55, 13.95, 7.65)), ("sarjor", (-2.4, -16.3, -3.4), (2.6, 0.4, 1.4), "siyah"), ("tetik", (-0.7, -1.5, 5.0), (1.2, 2.5, 6.6), "koyu"), ("", (-2.6, -10.4, 8.3), (2.9, 2.3, 17.3), "kaucuk"), ("", (-2.3, 5.7, 16.4), (2.9, 9.6, 35.2), "siyah"), ("", (-2, 6, -35.3), (2.5, 9.2, -4), "gri")],
        paint=[(".", "koyu")], erase=[("sol", (1.8, 3.3), (2.9, 5.9)), ("sol", (4.7, 5.7), (3.0, 6.7)), ("sol", (2.9, 5.1), (7.1, 10.6)), ("sag", (2.9, 5.1), (7.1, 10.6)), ("sag", (-0.5, 3.95), (-3.15, 0.1)), ("sag", (9.2, 9.9), (6.6, 10.2)), ("sol", (6.65, 7.65), (-3.6, 7.0))], moves=SMG, **SMALL),
    "karakulak": Gun(
        "26", "karabina", 0.1, turned=90, drop="/919_0|case_1|rnd mag_3", parts={"sarjor": "empty mag_2", "surgu": "bolt_4", "tetik": "trigga_18"},
        points=dict(tetik=(0, -0.33, 1.17), kabza=(0, -0.23, 1.80), kundak=(0, 0.09, -0.62), sarjor=(0, -0.30, 0.17), birak=(-0.22, 0.06, 0.87),
                    namlu=(0, 0.257, -1.906), kovan=(0.24, 0.30, 0.32), dipcik=(0, -0.10, 4.507), gez=(0, 0.827, 1.70), arpacik=(0, 0.8144, -1.0)),
        paint=[("grip_9|stock butt", "kaucuk"), ("bolt_4|flash", "gri"), ("mag_2|handguard|iron", "siyah"), (".", "koyu")], moves=SMG | {"surgu": (0, 0, 0.040)}, **SMALL),
    "ari": Gun(
        "40", "karabina", 0.137, turned=-90,
        points=dict(tetik=(0, -0.06, -0.522), kabza=(0, 0.0, 0.03), kundak=(0, -0.02, -1.0), sarjor=(0, -0.45, -0.13), birak=(-0.15, 0.16, -0.13),
                    namlu=(0, 0.205, -1.487), kovan=(0.12, 0.27, -0.15), dipcik=(0, -0.2, 2.324), gez=(0, 0.482, 0.297), arpacik=(0, 0.482, -1.1)),
        cuts=[("sarjor", (-0.09, -1.27, -0.27), (0.09, 0.16, 0.01), "siyah"), ("tetik", (-0.02, -0.15, -0.56), (0.02, 0.06, -0.455), "koyu"), ("surgu", (-0.08, 0.10, -0.72), (0.125, 0.34, 0.0), "gri")],
        paint=[("mp_smg2", "siyah"), ("mp_smg3", "siyah"), (".", "koyu")], moves=SMG | {"surgu": (0, 0, 0.035)}, hold={"kundak": "agir", "kabza": "makineli"}, distance=0.16, **SMALL),
    "cevik": Gun(
        "42", "karabina", 0.286, turned=180, drop="/sight-(top|sides|screw|front)", parts={"sarjor": "/magazine_low", "tetik": "/trigger(-inner)?_low"},
        points=dict(tetik=(0.125, -0.31, -0.098), kabza=(0.125, -0.275, 0.235), kundak=(0.125, -0.27, -0.393), sarjor=(0.125, -0.50, 0.15), birak=(0.05, -0.25, 0.0),
                    namlu=(0.125, -0.208, -0.781), kovan=(0.2, -0.17, 0.05), dipcik=(0.125, -0.29, 1.451), gez=(0.125, 0.1203, 0.30), arpacik=(0.125, 0.1203, -0.6)),
        borrow=[(SQUARE, (0.0473, -0.0756, -0.119))], lens=[((0.125, 0.1203, 0.30), 0.0472)],
        erase=[(way, *box) for way in ("sag", "sol") for box in (((-0.315, -0.195), (0.17, 0.31)), ((-0.226, -0.189), (-0.076, 0.048), "desen"), ((-0.538, -0.502), (0.104, 0.230), "desen"), ((-0.862, -0.803), (0.05, 0.168)))],
        paint=[("12 ", "siyah"), ("_1001", "siyah"), ("flash|buttstock-rails|lever", "gri"), (".", "koyu")], moves=SMG, hold={"kundak": "agir", "kabza": "makineli"}, distance=0.20, **SMALL),
    "golge": Gun(
        "43", "karabina", 0.00167, turned=90,
        points=dict(tetik=(0, -33, 34.5), kabza=(0, -27, 74), kundak=(0, 2, -84), sarjor=(0, -24, -14), birak=(-10, 29, -88),
                    namlu=(0, 10, -225.2), kovan=(9.5, 25, 1), dipcik=(0, -7, 243.7), gez=(0, 45.8, 66), arpacik=(0, 45.5, -133)),
        cuts=[("sarjor", (-7, -110, -54), (7, 15, 0), "siyah"), ("tetik", (-3.5, -43, 28), (3.5, -21, 40), "koyu"), ("surgu", (0.1, 19, -9.6), (7, 31.8, 12), "gri"), ("", (-17, -7, -139), (17, 26, -26), "siyah"), ("", (-12, -3, -226), (12, 22, -138), "siyah"), ("", (-14, -51, 74), (14, 36, 244), "kaucuk")],
        paint=[(".", "koyu")], moves=SMG | {"surgu": (0, 0, 0.035)}, distance=0.06, **SMALL),
}
