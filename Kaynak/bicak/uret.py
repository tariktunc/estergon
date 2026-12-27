"""İndirilen bıçak ve bomba modellerini oyuna hazırlar: ham modeli okur, yönünü ve ölçüsünü düzeltir, yazıları ve çizikleri siler, mat renklere
boyar, dokuları tek yaprağa pişirir, hafifletir. Bıçakta oyundaki bıçağın kollarını ve hareketlerini kullanır, parmakları yeni kabzaya oturtur.

    python -I Kaynak/bicak/uret.py <godot> <ham klasörü> <geçici klasör> [ad ...]

Her model MODELS tablosunda bir satırdır; Varliklar/silah içine <ad>.glb, <ad>_renk, _normal, _arm dokuları ve başkalarının elindeki, yerdeki
hafif kopya (<ad>_uzak.glb ile küçük dokuları) yazılır. Yeni model eklemek için satır eklenir, betik o adla çalıştırılır.
"""
import glob
import os
import sys
from dataclasses import dataclass, field
from typing import Callable

import cv2
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import doku
import ham
import isik
from el import Hands
from glb import Mesh, Writer, join, pose, shift, turn, unit

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")).replace("\\", "/") + "/"
OUT = "Varliklar/silah/"
NEAR, FAR = 8000, 1000  # Üçgen sınırları: elde, uzakta
TILT, HEART = 26, np.array([0.0, -0.072, 0.028])  # Eldeki bıçağın dikten öne yatışı (derece) ve kabzanın avuçtaki ortası (yakin.py)


@dataclass
class Look:
    """Bir malzemenin yeni boyası."""
    renk: list  # (eski renk, eski metal, yeni renk, pürüz, metal); renkler sRGB
    yatis: int = 7  # Bundan ince çizik, leke ve yazı komşusunun rengini alır (piksel, tek sayı)
    leke: dict = field(default_factory=dict)  # Yeni rengin küçük lekeleri silinir: {satır: en az piksel alanı}
    sil: list = field(default_factory=list)  # Silinecek işaretlerin doku kutusu ve yerine gelecek satır: (x0, y0, x1, y1, satır)
    yalniz: dict = field(default_factory=dict)  # Adında anahtar geçen ham parça (ağ adı#sırası) yalnız bu satırların rengini alır: {ad: (satır, ...)}
    duz: tuple = ()  # Adında bunlar geçen ham ağın kabartması (kazınmış yazı) silinir


@dataclass
class Model:
    ham: str  # Ham klasörü
    ileri: tuple  # Modelin kendi uzayında ucun baktığı yön (bombada maşanın durduğu yan)
    ust: tuple  # Bıçağın sırtı, bombanın tepesi
    boy: float  # Uçtan uca boy (metre)
    renk: dict  # Malzeme: Look
    kabza: float = 0.25  # Avucun ortası, boyun yüzde kaçında (0: kabzanın dibi)
    yan: float = 0.0  # Kabzanın avuca doğru kayışı (metre)
    bomba: bool = False
    parca: Callable = lambda name, low, high: "govde"  # Kopuk parçanın adından ve kutusundan oyundaki parçası; None: atılır
    mil: tuple = ()  # Kelebek gibi açılan bıçakta elde kalan ve savrulan sapın mili: ((yukarı, geri), (yukarı, geri)), ham ölçüyle
    yuvarlak: tuple = ()  # Adında bunlar geçen köşeli ağlar inceltilip yuvarlatılır
    bant: tuple = ()  # Boyanan kuşak: (alt, üst, en az ve en çok yarıçap, renk, pürüz)
    doku: int = 2048


MODELS = {
    "kelebek": Model("48-*", (0.5642, 0.3871, 0.7293), (-0.6584, -0.3221, 0.6803), 0.235, kabza=0.28, renk={
        "07___Default": Look([("66614d", 0, "8b8470", 0.62, 0), ("28262b", 0, "1d1e20", 0.55, 0), ("3c3730", 0, "1d1e20", 0.55, 0), ("5a5343", 0, "746e5d", 0.66, 0),
                              ("777776", 0.45, "3a3c3f", 0.45, 0.9), ("b9bbbb", 0.9, "85888c", 0.42, 1), ("464544", 0.9, "303235", 0.45, 0.9)], 11),
        "03___Default": Look([("272526", 0, "2b2d31", 0.50, 0), ("a9a9a9", 0.95, "9da0a4", 0.38, 1)], 15, leke={1: 4000}, yalniz={"2#0": (1,)}, sil=[(0.060, 0.120, 0.120, 0.145, 0), (0.072, 0.195, 0.102, 0.310, 0), (0.222, 0.105, 0.278, 0.142, 0), (0.238, 0.205, 0.258, 0.312, 0)])},
                     parca=lambda name, low, high: "agiz" if name.endswith("2") else "govde" if low[1] + high[1] > 0.14 else "sap", mil=((0.062, -0.058), (-0.056, -0.056))),
    "pala": Model("50-*", (-1, 0, 0), (0, 1, 0), 0.37, kabza=0.26, yan=-0.002, renk={
        "faca": Look([("333333", 0.86, "3a3d42", 0.46, 0.45), ("2f2a23", 0, "1e1f21", 0.72, 0), ("131312", 0, "141517", 0.60, 0)]),
        "cordao": Look([("382d1f", 0, "17181a", 0.85, 0)])}),
    "caki": Model("51-*", (0, 0, 1), (0, 1, 0), 0.215, kabza=0.265, renk={
        "Scene_-_Root": Look([("969696", 0.55, "6f7276", 0.50, 0.9), ("dadada", 0.76, "a4a7ab", 0.36, 1), ("f5f9fe", 1, "c3c6ca", 0.32, 1), ("000000", 0, "6f7276", 0.50, 0.9)])}),
    "elbombasi": Model("52-*", (0, 0, -1), (0, 1, 0), 0.098, bomba=True, doku=1024, bant=(0.0165, 0.0200, 0.015, 0.0228, "a98f34", 0.6), yuvarlak=("Body",), renk={
        "Scene_-_Root": Look([("646b55", 1, "414831", 0.62, 0.1), ("525245", 1, "353a2a", 0.60, 0.1), ("595956", 1, "4b4d4f", 0.48, 0.85), ("9fa1a2", 1, "85888c", 0.42, 0.95)],
                             sil=[(0.755, 0.48, 0.830, 0.605, 0)], duz=("Body",), yalniz={"Body": (1,), "SafetyLever": (0,), "Fuze": (2,), "Striker_": (2,), "Ring": (3,), "StrikerAxis": (3,)})},
                       parca=lambda name, low, high: None if "_001" in name else "pim" if "SafetyRing" in name else "govde"),
    "yanici": Model("55-*", (-1, 0, 0), (0, 1, 0), 0.130, bomba=True, doku=1024, yuvarlak=("",), renk={
        "aiStandardSurface1": Look([("292423", 1, "202123", 0.52, 0.2), ("cccbcb", 1, "202123", 0.52, 0.2), ("8a8888", 1, "202123", 0.52, 0.2), ("b01c20", 0.6, "820d12", 0.55, 0), ("fc1010", 0, "820d12", 0.55, 0), ("cccbcb", 1, "7c7f83", 0.42, 0.95)],
                                   sil=[(0.430, 0.025, 0.590, 0.175, 0), (0.142, 0.111, 0.154, 0.124, 3)], yalniz={"ring": (5,), "body": (0, 1, 2, 3, 4), "sefety": (0, 1, 2, 3, 4), "button": (0,), "lever": (0,)})},
                    parca=lambda name, low, high: "pim" if "ring" in name else "govde"),
}


def load(model, tools):
    """Ham modelin ağları oyunun yönünde ve ölçüsünde, parçalara ayrılmış: {parça: [(malzeme, Mesh)]}; malzemelerin yeni boyalı dokuları; miller."""
    godot, source, work = tools
    folder = f"{work}/{model.ham.rstrip('*-')}"
    if not os.path.exists(folder + "/parcalar.json"):
        ham.tool(godot, "ac.gd", glob.glob(f"{glob.glob(f'{source}/{model.ham}')[0]}/*.glb")[0], folder)
    raw, notes = ham.read(folder)
    ahead = unit(np.array(model.ileri, float))
    up = unit(np.array(model.ust, float) - ahead * (np.array(model.ust, float) @ ahead))
    # Bıçakta ileri -Z, bombada maşa +X yanındadır.
    r = np.stack([ahead, up, np.cross(ahead, up)] if model.bomba else [np.cross(ahead, up), up, -ahead])
    parts, pieces = {}, []
    for name, material, mesh in raw:
        mesh = mesh.moved(pose(r, np.zeros(3)))
        name = name.split("/")[-1]
        if any(key in name for key in model.yuvarlak):
            mesh = ham.rounded(mesh)
        label = ham.joined(mesh.points, mesh.faces)
        for k in range(label.max() + 1):
            piece = mesh.part(label == k)
            pieces.append((f"{name}#{k}", material, piece))
            part = model.parca(name, piece.points.min(0), piece.points.max(0))
            if part:
                parts.setdefault(part, []).append((material, piece))
    points = np.concatenate([m.points for list_ in parts.values() for _, m in list_])
    low, high = points.min(0), points.max(0)
    if model.bomba:
        scale = model.boy / (high[1] - low[1])
        body = max((m for _, m in parts["govde"]), key=lambda m: np.ptp(m.points, axis=0).prod()).points
        middle = (body.min(0) + body.max(0)) / 2
    else:
        scale = model.boy / (high[2] - low[2])
        middle = np.array([0, 0, high[2] - model.kabza * (high[2] - low[2])])
        grip = points[np.abs(points[:, 2] - middle[2]) * scale < 0.035]
        middle[:2] = (grip.min(0) + grip.max(0))[:2] / 2
        middle[0] -= model.yan / scale
    move = np.diag([scale] * 3 + [1.0]) @ shift(-middle)
    parts = {part: [(material, join([m.moved(move) for s, m in list_ if s == material])) for material in dict.fromkeys(s for s, _ in list_)] for part, list_ in parts.items()}
    skins = {}
    for material, look in model.renk.items():
        skins[material] = doku.Skin(notes[material], folder)
        skins[material].clean([(name, m) for name, s, m in pieces if s == material], look)
    return parts, skins, [(np.array([0, *m]) - middle) * scale for m in model.mil]


def make(name, model, tools, hands):
    print(name)
    parts, skins, axles = load(model, tools)
    seen = ham.shell(parts)
    flat = [(part, material, m) for part, list_ in seen.items() for material, m in list_]
    meshes = [m for *_, m in flat]
    ladders = ham.steps(tools[0], f"{tools[2]}/{name}-basamak", meshes)
    near, worst = ham.lighten(ladders, NEAR)
    far, rough = ham.lighten(ladders, FAR, 0.05)
    far = ham.sparse(meshes, far, FAR)
    count = lambda lists: sum(len(m.faces) for list_ in lists.values() for _, m in list_)
    print(f"    ham {count(parts)} üçgen, görünen {count(seen)}, elde {sum(map(len, near))} (hata {worst:.4f}), uzakta {sum(map(len, far))} (hata {rough:.4f})")

    # Doku yakın modele göre pişer; uzak model aynı köşeleri ve aynı yaprağın küçüğünü kullanır.
    size = model.doku
    uvs, color, orm, bump = doku.bake([(material, m) for _, material, m in flat], skins, size)
    if model.bant:
        low, high, least, most, paint, dull = model.bant
        place = doku.places(meshes, uvs, size)
        wide_ = np.hypot(place[..., 0], place[..., 2])
        mine = (place[..., 1] > low) & (place[..., 1] < high) & (wide_ > least) & (wide_ < most)
        color[mine], orm[mine, 1:] = doku.rgb(paint), (dull, 0)
    shades = [(f, s, v ** (0.5 if skins[material].shaded else 1)) for (f, s, v), (_, material, _) in zip(isik.shade(meshes, 0.0007), flat)]
    sky = cv2.resize(isik.spread(meshes, uvs, shades, size // 2), (size, size), interpolation=cv2.INTER_LINEAR)
    orm[..., 0] *= sky
    color *= (0.55 + 0.45 * sky)[..., None]
    color, orm, bump = doku.coded(color, orm, bump)

    def lean(chosen):
        """Seçilen üçgenlerle parçaların birleşik ağları."""
        out = {}
        for (part, _, m), uv, faces in zip(flat, uvs, chosen):
            if len(faces):
                out.setdefault(part, []).append(Mesh(m.points, m.normals, uv, faces).part(slice(None)))
        return {part: join(list_) for part, list_ in out.items()}

    solid, distant = lean(near), join(list(lean(far).values()))
    if not model.bomba:
        hold = pose(turn([1.0, 0, 0], np.radians(90 - TILT)), HEART)
        solid, distant = {part: m.moved(hold) for part, m in solid.items()}, distant.moved(hold)
    out = Writer()
    body = out.node("govde", 0, mesh=out.mesh("govde", [(name, solid["govde"])]))
    nodes = {part: out.node(part, body, mesh=out.mesh(part, [(name, m)])) for part, m in solid.items() if part != "govde"}
    if not model.bomba:
        animate(out, body, nodes, solid, hands, [hold @ shift(a) for a in axles])
        tip = join(list(solid.values())).points
        tip = tip[(tip @ hold[:3, :3] @ [0, 0, -1.0]).argmax()]
        print(f"    kod: Muzzle = new({tip[0]:.3f}f, {tip[1]:.3f}f, {tip[2]:.3f}f)")
    scene(out, name)
    small = Writer()
    small.node("govde", 0, mesh=small.mesh("govde", [(name + "_uzak", distant)]))
    scene(small, name + "_uzak")

    for end, image, kind in (("renk", color, "renk"), ("normal", bump, "normal"), ("arm", orm, "veri")):
        for prefix, wide, quality in (("", size // 2 if end == "arm" else size, 92), ("uzak_", 512, 90)):
            write(f"{name}_{prefix}{end}.jpg", cv2.resize(image, (wide, wide), interpolation=cv2.INTER_AREA)[..., ::-1], kind, quality, end == "renk" and not prefix)
    return solid


def animate(out, body, nodes, solid, hands, axles):
    """Kolları ve bütün hareketleri yazar; sağ elin parmakları kabzaya oturur. axles: açılan bıçağın iki mili."""
    joints = hands.write(out, body)
    fit = hands.settle(list(solid.values()))
    for clip, tracks in hands.clips.items():
        count = len(tracks["govde"])
        moves = {body: tracks["govde"]} | {node: np.broadcast_to(np.eye(4), (count, 4, 4)) for node in nodes.values()}
        open_ = np.zeros(count)  # Dört parmağın kabzadan ayrılışı (derece)
        if clip == "Draw" and axles:
            blade, handle, open_ = flick(np.linspace(0, 1, count), *axles)
            moves |= {nodes["agiz"]: blade, nodes["sap"]: handle}
        grip = [{b: m for finger, (first, rest) in fit.items() for b, m in hands.bent(finger, *((first, rest) if finger == "thumb" else (first - away, rest - away))).items()} for away in open_]
        out.clip(clip, moves | {joints[b]: np.stack([g[b] for g in grip]) if b in grip[0] else np.broadcast_to(tracks[b], (count, 4, 4)) for b in hands.bones})


def flick(t, held, thrown):
    """Kelebeğin açılışı (t: 0-1): ağız ile öbür sap birlikte önden yukarı savrulur, ağız yerine oturur, sap geri düşüp parmaklara gelir. El ekrana girene dek kapalıdır."""
    def turned(axle, angle):
        return axle @ pose(turn(np.array([[1.0, 0, 0]]), np.radians(angle)), np.zeros(3)) @ np.linalg.inv(axle)

    ease = lambda x: x.clip(0, 1) ** 2 * (3 - 2 * x.clip(0, 1))
    blade = turned(held, -180 * (1 - ease((t - 0.36) / 0.44)))
    swing = 150 * np.sin(np.pi * ease((t - 0.36) / 0.58)) ** 1.5
    joint = blade @ thrown  # Savrulan sapın mili ağza bağlıdır; dönüşü ağızdan bağımsızdır.
    joint[:, :3, :3] = held[:3, :3]
    handle = joint @ pose(turn(np.array([[1.0, 0, 0]]), np.radians(swing)), np.zeros(3)) @ np.linalg.inv(thrown)
    return blade, handle, 34 * (1 - ease((t - 0.78) / 0.20))


def scene(model, name):
    from hazirla import SCENE
    path = f"{OUT}{name}.glb"
    model.save(path)
    with open(path + ".import", "w", encoding="utf-8", newline="\n") as f:
        f.write(SCENE.format(path=path))


def write(name, image, kind, quality, fine):
    from hazirla import save
    save("silah/" + name, image, kind, quality, fine)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    godot, source, work, *names = sys.argv[1:]
    tools = godot, os.path.abspath(source), os.path.abspath(work)
    sys.path.insert(0, ROOT + "Kaynak")
    os.chdir(ROOT)
    hands = Hands(f"{OUT}bicak.glb")
    for name in names or MODELS:
        make(name, MODELS[name], tools, hands)


if __name__ == "__main__":
    main()
