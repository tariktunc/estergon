"""Yerli uzun silahların satırları; alanların anlamı uret.py'deki Gun sınıfında yazılıdır."""
from dataclasses import replace

from uret import BOLT, Gun, LABELS, RIFLE, SHELL, SQUARE, WINDOW

GUNS = {
    # Atım yatağı kapalı modellenmiş: kapağı kalkar, yerine delik ve içinde oynayan sürgü gelir. Arka gezin iki yanındaki ayar topları görüşü kapattığı için yoktur.
    "mehmetcik": Gun(
        "23", "karabina", 1.077,
        points=dict(tetik=(0, -0.065, 0.013), kabza=(0, -0.0625, 0.080), kundak=(0, -0.032, -0.236), sarjor=(0, -0.076, -0.075), birak=(-0.0185, -0.014, -0.020),
                    namlu=(0, -0.0015, -0.5336), kovan=(0.022, 0.008, -0.065), dipcik=(0, -0.045, 0.318), gez=(0, 0.0634, 0.073), arpacik=(0, 0.0634, -0.352)),
        cuts=[("sarjor", (-0.009, -0.038, -0.102), (0.009, -0.004, -0.031), "celik"), ("sarjor", (-0.018, -0.17, -0.125), (0.018, -0.004, -0.026), "koyu"), ("tetik", (-0.004, -0.079, 0.008), (0.004, -0.045, 0.020), "gri"),
              (None, (0.008, -0.009, -0.115), (0.024, 0.019, -0.018)), (None, (-0.017, 0.030, 0.066), (-0.005, 0.047, 0.083)), (None, (0.005, 0.030, 0.066), (0.017, 0.047, 0.083)),
              ("", (-0.021, 0.017, 0.010), (0.023, 0.026, 0.097), "gri"), ("", (-0.012, -0.013, -0.534), (0.012, 0.010, -0.141), "koyu"),
              ("", (-0.014, 0.025, 0.057), (0.014, 0.069, 0.081), "siyah"), ("", (-0.012, -0.021, -0.370), (0.012, 0.073, -0.324), "siyah"),
              ("", (-0.022, -0.014, -0.342), (-0.015, 0.010, -0.145), "siyah"), ("", (0.015, -0.014, -0.342), (0.022, 0.010, -0.145), "siyah"), ("", (-0.012, -0.032, -0.334), (0.012, -0.025, -0.137), "siyah"),
              ("", (-0.012, 0.024, -0.345), (0.012, 0.031, 0.079), "koyu"), ("", (-0.017, -0.074, -0.226), (0.017, -0.015, -0.108), "kum"), ("", (-0.017, -0.027, -0.345), (0.017, 0.020, -0.142), "koyu"),
              ("", (-0.03, -0.07, 0.29), (0.03, 0.02, 0.33), "kaucuk"), ("", (0.015, -0.051, -0.115), (0.020, -0.026, -0.020), "koyu"), ("", (-0.014, -0.089, -0.026), (0.014, -0.075, 0.024), "koyu"),
              ("", (0.005, -0.003, -0.024), (0.026, 0.024, 0.064), "koyu"), ("", (-0.027, -0.055, -0.121), (0.027, 0.03, 0.070), "gri")],
        holes=[((0.013, 0.0005, -0.110), (0.02, 0.0175, -0.023))],
        boxes=[("", (0.002, 0.0002, -0.1103), (0.0166, 0.0178, -0.0227), "sag", "bosluk"), ("surgu", (0.004, 0.002, -0.109), (0.0152, 0.016, -0.0225), 1, "gri"), ("surgu", (0.015, 0.006, -0.092), (0.0156, 0.0125, -0.060), 1, "celik"),
               ("", (0.0168, -0.0235, -0.1105), (0.0182, -0.0065, -0.0225), 1, "koyu"), ("", (0.0166, -0.0072, -0.1135), (0.0200, -0.0032, -0.0195), 1, "gri"),
               ("", (0.006, 0.0177, -0.1118), (0.0168, 0.0192, -0.0212), 1, "koyu"), ("", (0.006, 0.0070, -0.1125), (0.0168, 0.0192, -0.1102), 1, "koyu")],
        paint=[(".", "koyu")], zones=[((-1, -0.0455, 0.012), (1, 0.03, 0.072), "koyu"), ((-1, -0.2, 0.1125), (1, 0.03, 0.33), "kum"), ((-1, -0.2, 0.021), (1, 0.03, 0.1125), "koyu+kum")], distance=0.13, **RIFLE),
    "tufan": Gun(
        "25", "keskin", 0.0373, turned=90, drop=r"bolt_002_[^/]*$|body_addon", bare="kabartma",  # Vidaların her biri binlerce üçgendir.
        parts={"sarjor": "Cube_007", "surgu": "bullet_reloader_002_barrel_0|barrel_002_barrel_0|barrel_back", "tetik": "trigger_002"},
        points=dict(tetik=(-0.085, 1.95, -2.05), kabza=(-0.085, 2.2, 0.02), kundak=(-0.085, 2.12, -9.6), sarjor=(-0.085, 0.45, -5.3), surgu=(1.0, 2.9, -2.25), mil=(-0.085, 4.093, 0),
                    namlu=(-0.085, 4.05, -29.34), kovan=(0.5, 4.2, -4.6), dipcik=(-0.085, 2.9, 8.7), gez=(-0.085, 6.16, -0.76), arpacik=(-0.085, 6.16, -9.9)),
        fold=[("Cylinder_00[35]", (0, 2.75, -16.63), 90)],
        paint=[("optic", "cam"), ("scope_|trigger|Cube_007", "siyah"), ("barrel_002_main", "koyu"), ("Cylinder_00|Cube_01|Cube_00[89]", "siyah"), (" main$", "kum"), ("black_plas", "siyah"), ("barrel_met", "koyu"), (" barrel$", "gri")], **BOLT),
    # Ham modelin yanında duran iki şarjörden kısası yerine takılır; uzunu ve havadaki fişek atılır.
    "tokmak": Gun(
        "20", "karabina", 0.002, turned=(90, -90),
        points=dict(tetik=(0, -5, 66), kabza=(0, 0, 100), kundak=(0, 19, -62), sarjor=(0, -12, 29), birak=(-12, 13, 54),
                    namlu=(0, 30.7, -244.8), kovan=(12, 30, 22), dipcik=(0, 5, 247), gez=(0, 62.7, 60), arpacik=(0, 62.7, -100)),
        cuts=[(None, (-7, 53, 13), (7, 67, 48)), (None, (-108, -125, -25), (-93, 21, 54)), ("sarjor", (92.5, -66, 0), (107.5, 21, 53), "siyah"),
              ("surgu", (-7, 20, 2), (7, 37.5, 46), "gri"), ("surgu", (2, 26, 12), (11, 30, 16), "gri"), ("surgu", (10, 24.5, 11), (18, 31, 17.5), "siyah"), ("surgu", (-2, 27, 44), (2, 32, 85), "gri"),
              ("tetik", (-2, -13, 62), (2, 3, 74), "gri"), ("", (-10, -54, 82), (10, 39, 248), "siyah"), ("", (-8, 23, -246), (8, 38.5, 52), "koyu"), ("", (-10, 8, -40), (10, 26, -2), "siyah"), ("", (-9, 9, 114), (12, 37, 117), "siyah"),
              ("", (-13, -4, -4), (-6.4, 20, 99), "gri"), ("", (6.6, 1, -4), (10, 17, 99), "gri")],
        slide=[(((92.5, -66, 0), (107.5, 21, 53)), (-0.2, 0, 0))],
        borrow=[(WINDOW, (-0.375, -0.0030, 0))], lens=[((0, 62.7, 57.4), 6.35)], distance=0.14,
        erase=[("sol", (25, 33.5), (85, 103)), ("sol", (9.5, 18), (74, 90)), ("sag", (25, 33.5), (82, 98)), ("sag", (10, 17), (75, 93)), ("sag", (19.5, 25), (14, 27)), ("sag", (26, 32), (21, 35))],
        paint=[("04 ", "siyah"), (".", "koyu")], **RIFLE),
    # Pompanın geri gideceği yer olsun diye el kundağı 5 cm öndedir; arkasında açılan boşluğu şarjör borusunun eşi doldurur.
    "balta": Gun(
        "21", "pompali", 0.5, turned=90, drop="FrontGrip|GripMount|StockSwivel|CockingHandle|Shell_[12]|Wrench", parts={"pompa": "ForeEnd|FrontPlate|LowerMount|SideMount", "surgu": "Bolt_Low|Extractor", "tetik": "Trigger_Low"},
        points=dict(tetik=(-0.0187, 0.012, 0.275), kabza=(-0.0187, 0.02, 0.435), kundak=(-0.0187, 0.037, -0.38), sarjor=(-0.0187, 0.04, 0.09),
                    namlu=(-0.0187, 0.1243, -1.0), kovan=(0.015, 0.125, 0.08), dipcik=(-0.0187, -0.03, 1.0), gez=(-0.0187, 0.1822, 0.312), arpacik=(-0.0187, 0.1805, -0.79)),
        slide=[("ForeEnd|FrontPlate|LowerMount|SideMount", (0, 0, -0.05))],
        borrow=[(Gun("21", "pompali", 0.5, {}, turned=90, drop="^(?!.*MagTube)"), (0, 0, 0.285)), (SHELL, (-0.0299, 0.107, -0.1365))],
        erase=[("sag", (0.070, 0.107), (0.232, 0.302)), ("sag", (0.068, 0.086), (0.172, 0.217)), ("sag", (0.074, 0.088), (0.008, 0.034)), ("sol", (0.070, 0.108), (0.232, 0.305)), ("alt", (-0.06, 0.02), (-0.012, 0.02)), ("alt", (-0.025, -0.005), (-0.43, -0.08))],
        paint=[("12 ", "siyah"), ("CrossHair", None), ("Bolt_Low|Extractor|Carrier|Trigger_Low|Screw|Swivel|CutOff|MagCut", "gri"), ("Reciver|Berrel|MagTube|Muzzele|Rib|Plate", "koyu"), (".", "siyah")],
        moves={"sarjor": 0, "surgu": (0, 0, 0.05), "pompa": (0, 0, 0.05), "tetik": 0.25}, hold={"kabza": "karabina"}, distance=0.13),
    # Gövdenin deseni ve yazıları kaynağın rengiyle birlikte gider; açılır nişangâhların yerine kırmızı noktalı nişangâh gelir.
    "sesper": Gun(
        "24", "pompali", 0.14, bare="renk", drop=r"Body(339|34[1-9]|350|357|36[0-4]|369|37[345]|39[45]|537|54[3689]|55[2-6])/", parts={"pompa": "Body258/", "tetik": "Body333/"},
        points=dict(tetik=(0, 0.2, 1.0), kabza=(0, 0.25, 1.50), kundak=(0, 0.2324, -0.9), sarjor=(-0.2, 0.93, 1.2),
                    namlu=(0, 0.737, -2.2587), kovan=(0.165, 0.72, 1.9), dipcik=(0, 0.6, 3.177), gez=(0, 1.455, 1.3), arpacik=(0, 1.455, -1.5)),
        borrow=[(replace(SQUARE, scale=0.85, erase=LABELS + [("arka", (0.0782, 0.0818), (-0.0177, -0.0061)), ("arka", (0.0722, 0.0781), (-0.0105, -0.001))]), (0.0098, 0.1102, 0.0076)), (SHELL, (-0.0485, 0.2172, -0.0135))], lens=[((0, 1.455, 1.3), 0.082)], distance=0.14,
        paint=[("12 ", "siyah"), ("Body(427|76)/", "kum"), ("Body225/", "kaucuk"), ("Body333/", "gri"), ("Body(266|298|30[2-5]|281|283|292|431|33[467]|276|527)/", "koyu"), (".", "siyah")],
        moves={"sarjor": 0, "pompa": (0, 0, 0.066), "tetik": 0.25}, hold={"kabza": "karabina"}),
}
