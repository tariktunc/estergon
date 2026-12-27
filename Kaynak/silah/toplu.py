"""Toplu tabanca: sekiz yuvalı topu altı yuvaya indirir, fişeklerini yapar; topun dönüşünü, yana açılışını, kovan atışını ve tek tek doldurmayı kurar.

uret.py, Gun.special = "toplu" olan satırda çağırır. Noktalar: eksen (topun ortası), mense (kolun menteşesi), itme (çıkarma çubuğunun ucu), horoz.
Doldurma kaydının anları (saniye) Kod/ShellReload.cs ile aynıdır: ENTRY açılış ve kovan atma, altı kez SHELL, EXIT kapanış.
"""
import numpy as np

from el import Hand
from glb import FPS, Mesh, between, ease, join, pose, shift, turn, unit

ENTRY, SHELL, EXIT, ROUNDS = 0.73, 0.50, 0.30, 6
NAMES = ["sarjor"] + [f"fisek{k}" for k in range(2, ROUNDS + 1)]  # Birincisi askerlerin elinde görünen fişektir.
TILT = 22  # Fişeği tutan elin fişeğe göre eğimi (derece)
POUCH = (-0.11, -0.19, 0.12)  # Yeni fişeğin alındığı yer, yuvaya göre
RADIUS = 0.0145  # Yuvaların topun ortasına uzaklığı
OPEN, PUSH = np.radians(84), 0.021  # Topun açılışı; çubuğun itilişi
CASE = [(0, 0.0222), (0.0053, 0.0222), (0.0056, 0.0218), (0.0056, 0.0209), (0.0047, 0.0207), (0.0047, -0.0085)]  # (yarıçap, geri)
BULLET = [(0.0046, -0.0085), (0.0043, -0.0125), (0.0028, -0.0165), (0, -0.0180)]
Z = np.array([[0.0, 0, 1]])


def spun(angle):
    return pose(turn(Z, np.atleast_1d(np.asarray(angle, float))), np.zeros(3))


def about(point, motion):
    return shift(point) @ motion @ shift(-np.asarray(point))


def six(mesh, axis):
    """Sekiz dilimin altısı kalır, 45 derecelik dilimler 60 dereceye açılır; yuvanın çevresi az, aradaki oluk çok gerilir."""
    p = mesh.points - axis
    angle = np.degrees(np.arctan2(p[:, 1], p[:, 0]))
    middle = p[mesh.faces].mean(1)
    slot = np.round((np.degrees(np.arctan2(middle[:, 1], middle[:, 0])) - 90) / 45).astype(int) % 8
    out = []
    for k in range(ROUNDS):
        if not (slot == k).any():
            continue
        part = mesh.part(slot == k)
        p = part.points - axis
        away = (np.degrees(np.arctan2(p[:, 1], p[:, 0])) - 90 - 45 * k + 180) % 360 - 180
        whole = np.round(away / 45)
        rest = away - 45 * whole
        moved = 60 * whole + rest + 7.5 * np.sign(rest) * (np.abs(rest) / 22.5) ** 4
        r = turn(np.array([[0.0, 0, 1]]), np.radians(60 * k - 45 * k + moved - away))
        out.append(Mesh(np.einsum("nij,nj->ni", r, p) + axis, np.einsum("nij,nj->ni", r, part.normals), part.uv, part.faces))
    return join(out)


def lathe(line, sides=12):
    """Kesiti (yarıçap, geri) çizgisi olan yuvarlak parça; her kuşağın kenarı keskindir."""
    a = np.arange(sides + 1) * 2 * np.pi / sides
    points, normals, faces, k = [], [], [], np.arange(sides)
    for (r0, z0), (r1, z1) in zip(line, line[1:]):
        away = unit(np.array([z0 - z1, r1 - r0], float))
        start = len(points) * (sides + 1)
        for r, z in ((r0, z0), (r1, z1)):
            points.append(np.stack([r * np.cos(a), r * np.sin(a), 0 * a + z], -1))
            normals.append(np.stack([away[0] * np.cos(a), away[0] * np.sin(a), 0 * a + away[1]], -1))
        i = k + start
        if r0 > 0:
            faces.append(np.stack([i, i + sides + 1, i + 1], -1))
        if r1 > 0:
            faces.append(np.stack([i + 1, i + sides + 1, i + sides + 2], -1))
    points, normals, faces = np.concatenate(points), np.concatenate(normals), np.concatenate(faces)
    f = points[faces]
    back = np.einsum("ni,ni->n", np.cross(f[:, 1] - f[:, 0], f[:, 2] - f[:, 0]), normals[faces].mean(1)) < 0
    faces[back] = faces[back][:, ::-1]
    return Mesh(points, normals, np.full((len(points), 2), 0.5), faces)


def bed(gun, k):
    """k. yuvanın ortası, duruşta."""
    a = np.radians(90 + 60 * k)
    return gun.points["eksen"] + np.array([np.cos(a), np.sin(a), 0]) * RADIUS


def shape(gun, parts, add):
    """Topu altı yuvaya indirir, fişekleri ekler. add(parça, boya, Mesh)."""
    for part in ("top", "cikarici"):
        parts[part] = [(surface, six(mesh, gun.points["eksen"])) for surface, mesh in parts[part]]
    for k, name in enumerate(NAMES):
        for paint, line in (("celik", CASE), ("koyu", BULLET)):
            add(name, paint, lathe(line).moved(shift(bed(gun, k))))


def keyed(frames, *keys):
    """(kare, değer) duraklarının arası yumuşak geçişle."""
    out = np.full(len(frames), float(keys[0][1]))
    for (f0, a), (f1, b) in zip(keys, keys[1:]):
        out = np.where(frames > f0, a + (b - a) * ease((frames - f0) / (f1 - f0)), out)
    return out


def pinch(hand, left):
    """Destek elinin duruşundan fişek tutan el: fişek işaret parmağının üstünde ileri bakar, başparmak üstünden basar.
    Fişeğin yeri ile iki parmağın bükülmesi birlikte aranır. Döner: (kemikler, fişeğin yeri, parmakların fişeğin dibinden ne kadar öne taştığı)."""
    tips, r = ("thumb", "f_index"), CASE[4][0]
    level = turn([1, 0, 0], np.radians(TILT))  # Elin uzayından fişeğin uzayına: el fişeğe biraz alttan gelir, bilek kırılmaz.
    knuckle = left[hand.chains["f_index"][1]][0, :3, 3]

    def posed(x):
        """Parmak kökünden iki yöne döner (derece/57), boğumları bükülür."""
        out = {}
        for finger, (up, side, a, b) in zip(tips, (x[3:7], x[7:11])):
            chain = hand.chains[finger]
            root = left[chain[0]][0, :3, 3]
            whole = shift(root) @ pose(turn([0, 1, 0], side) @ turn([1, 0, 0], up), np.zeros(3)) @ shift(-root)
            out |= dict(zip(chain, hand.bent({k: whole @ left[k] for k in chain}, finger, np.array([a]), np.array([b]))))
        return out

    def cost(x):
        out, total, middle = posed(x), 0.0, knuckle + x[:3] * 0.01
        for finger, way, along in zip(tips, (1, -1), (0.010, 0.006)):
            skin = hand.points([out[b] for b in hand.chains[finger]], finger)
            skin = (skin - middle) @ level.T  # Fişeğin dibine göre
            tip = skin[-len(hand.skin[hand.chains[finger][2]]):]
            deep = np.where((skin[:, 2] < 0) & (skin[:, 2] > -0.04), (r - np.hypot(skin[:, 0], skin[:, 1])).clip(0), 0).max()
            total += (np.linalg.norm(tip - (0, way * r, -along), axis=1).min() * 1000) ** 2 + 4 * (deep * 1000) ** 2
            total += (np.linalg.norm(tip.mean(0) - (0, way * (r + 0.007), 0.002 - along)) * 1000) ** 2 * 0.3
        return total + 6 * (np.asarray(x[3:]) ** 2 * (1, 1, 1, 1, 1, 6, 1, 1)).sum()

    random, best, wide = np.random.default_rng(1), np.zeros(11), np.array([1.5] * 3 + [0.35] * 8)
    for _ in range(50):  # Her turda en iyi denemelerin çevresinde daralarak arar.
        tries = np.vstack([best, best + random.normal(size=(150, 11)) * wide])
        order = np.argsort([cost(x) for x in tries])[:15]
        best, wide = tries[order[0]], 0.75 * tries[order].std(0) + 0.22 * wide
    print(f"    fişek tutan el: fişek {best[:3].round(1)} cm, başparmak {np.degrees(best[3:7]).round()}°, işaret {np.degrees(best[7:]).round()}°, kalan {cost(best):.1f}")
    out = left | posed(best)
    middle = knuckle + best[:3] * 0.01
    ahead = -min(((hand.points([out[b] for b in hand.chains[f]], f) - middle) @ level.T)[:, 2].min() for f in tips)
    return out, shift(middle) @ pose(level.T, np.zeros(3)) @ shift((0, 0, -CASE[1][1])), ahead


def motions(gun, clips, arms, records, solid):
    """el.adapt'in tabanca kaydından kurduğu hareketlere topu ekler, iki doldurmayı baştan kurar."""
    axis, hinge, rod = (gun.points[k] for k in ("eksen", "mense", "itme"))
    for clip, tracks in clips.items():
        spin = np.zeros(len(tracks[""]))
        if clip == "Fire":  # Horoz düşerken top yeni yuvayı getirmiş olur: fişekler eş olduğu için duruşa geçiş görünmez.
            t = np.arange(len(spin)) / FPS
            spin = np.radians(-60) * (1 - ease(t / 0.09))
            tracks["horoz"] = about(gun.points["horoz"], pose(turn(np.array([[1.0, 0, 0]]), 0.75 * (1 - ease(t / 0.04))), np.zeros(3)))
        turned = about(axis, spun(spin))
        tracks |= {part: turned for part in ("top", "cikarici", *NAMES)}

    hand = Hand(arms, "L", records(gun.record).size)
    idle = {node: m[:1] for node, m in clips["Idle"].items()}
    left = {b: m for b, m in idle.items() if "_L" in b}
    joints = [f"DEF-f_{f}_01_L" for f in ("index", "middle", "ring", "pinky")]
    entry, step, count = round(ENTRY * FPS), round(SHELL * FPS), round((ENTRY + ROUNDS * SHELL + EXIT) * FPS) + 1
    frames, end = np.arange(count), entry + step * ROUNDS

    # Topun hâli: açılır, çubuk iter, her fişekten sonra bir yuva döner, kapanır.
    opened = OPEN * keyed(frames, (11, 0), (19, 1), (end + 2, 1), (end + 9, 0))
    pushed = PUSH * keyed(frames, (25, 0), (29, 1), (33, 1), (38, 0))
    first = np.degrees(np.pi - OPEN) - 90  # Yuva, top açıkken solda dolar.
    spin = keyed(frames, (18, 0), (entry, first), *[(entry + step * k + f, first - 60 * (k + d)) for k in range(ROUNDS) for f, d in ((20, 0), (28, 1))], (end + 1, first - 360), (end + 9, -360))
    arm = about(hinge, spun(opened))
    drum = arm @ about(axis, spun(np.radians(spin)))

    # Fişek kesedeki elle gelir, yuvanın arkasında hizalanır, el topa dayanınca başparmakla sürülür; el yenisine gider.
    seat = (arm[entry] @ np.append(axis, 1))[:3] + (-RADIUS, 0, 0)
    holding, held_round, ahead = pinch(hand, left)
    grip_of = np.linalg.inv(held_round)
    face = gun.points["eksen"][2] + CASE[1][1] - 0.001  # Topun arka yüzü
    stop = shift((seat[0], seat[1], face + 0.002 + ahead - CASE[1][1]))
    ready = stop @ shift((-0.004, -0.004, 0.036)) @ pose(turn([1, 0, 0], np.radians(-8)), np.zeros(3))
    pouch = shift(seat + POUCH) @ pose(turn([0, 1, 0], np.radians(-20)) @ turn([1, 0, 0], np.radians(-25)), np.zeros(3))
    clear = stop @ shift((-0.030, -0.020, 0.030))
    beat = np.clip(frames, entry, end) - entry
    beat = np.where(frames >= end, 0, beat % step)
    shell = np.broadcast_to(pouch, (count, 4, 4)).copy()
    for f0, a, f1, b in ((3, pouch, 9, ready), (9, ready, 13, stop), (13, stop, 16, stop), (16, stop, 21, clear), (21, clear, 30, pouch)):
        share = ease((beat - f0) / (f1 - f0))
        now = between(np.broadcast_to(a, (count, 4, 4)), np.broadcast_to(b, (count, 4, 4)), share)
        shell = np.where(((beat >= f0) & (beat < f1))[:, None, None], now, shell)
    loading = {b: shell @ grip_of @ m[0] for b, m in holding.items()}
    driven = shell @ shift(np.outer(ease((beat - 11) / 4), (0, 0, seat[2] - stop[2, 3])))  # Son anda fişek elden kayıp yuvaya girer.

    def held(palm, r):
        """Destek elinin duruşu, avucu palm'da, r kadar dönmüş."""
        middle = np.mean([left[j][0, :3, 3] for j in joints] + [left["DEF-hand_L"][0, :3, 3]], 0)
        return {b: shift(palm) @ pose(r, np.zeros(3)) @ shift(-middle) @ m for b, m in left.items()}

    centre = (arm @ np.append(axis, 1))[:, :3]
    side = held(centre + (-0.034, -0.012, 0.010), np.eye(3))  # Topu yandan tutar, onunla açılır.
    tip = (arm @ np.append(rod, 1))[:, :3] + np.outer(pushed, (0, 0, 1))
    strike = held(tip + np.outer(keyed(frames, (19, 0.05), (25, 0.0)), (0, 0, -1)) + (0, 0, -0.022), turn([0, 1, 0], np.radians(-80)))
    stops = [(0, left), (10, side), (18, side), (25, strike), (33, strike), (entry, loading), (end - 14, loading), (end + 3, side), (end + 8, side), (end + 17, left)]
    track = {b: np.broadcast_to(m, (count, 4, 4)) for b, m in left.items()}
    for (f0, a), (f1, b) in zip(stops, stops[1:]):
        if a is b:
            track = {k: np.where((frames > f0)[:, None, None], np.broadcast_to(a[k], (count, 4, 4)), m) for k, m in track.items()}
            continue
        share, late = ease((frames - f0) / (f1 - f0)), (frames > f0)[:, None, None]
        track = {k: np.where(late, between(np.broadcast_to(a[k], (count, 4, 4)), np.broadcast_to(b[k], (count, 4, 4)), share), m) for k, m in track.items()}

    # Gövde: namlu kalkar, kovanlar dökülür; sonra namlu iner, top göze döner.
    grip = gun.points["kabza"]
    pitch, roll = keyed(frames, (2, 0), (18, 32), (34, 32), (entry + 6, -16), (end + 4, -16), (end + 17, 0)), keyed(frames, (2, 0), (18, 12), (end + 4, 12), (end + 17, 0))
    yaw = keyed(frames, (2, 0), (18, -10), (entry + 6, -22), (end + 4, -22), (end + 17, 0))
    near = keyed(frames, (2, 0), (18, 1), (end + 4, 1), (end + 17, 0))
    lean = turn(np.array([[0.0, 1, 0]]), np.radians(yaw)) @ turn(np.array([[1.0, 0, 0]]), np.radians(pitch)) @ turn(np.array([[0.0, 0, 1]]), np.radians(roll))
    body = idle[""] @ shift(np.outer(near, (0.005, 0.035, -0.015))) @ about(grip, pose(lean, np.zeros(3)))
    down = np.einsum("nji,j->ni", body[:, :3, :3], np.array([0.0, -1, 0]))  # Aşağının gövde uzayındaki yönü

    right = {b: np.broadcast_to(m, (count, 4, 4)) for b, m in idle.items() if "_R" in b}
    for clip, empty in (("Reload", False), ("ReloadEmpty", True)):
        out = clips[clip] = {"": body, "kol": arm, "top": drum, "cikarici": drum @ shift(np.outer(pushed if empty else pushed * 0.15, (0, 0, 1)))} | right | track
        out |= {part: np.broadcast_to(np.eye(4), (count, 4, 4)) for part in ("horoz", "tetik")}
        for k, name in enumerate(NAMES):
            seated = drum.copy()
            start = entry + step * k  # Bu yuvanın fişeği start'ta alınır, start+15'te yerindedir.
            if empty:  # Kovanlar hep birlikte dökülür.
                gone, slide = 29, out["cikarici"]
            else:  # Yalnız boşalan yuvanın kovanı, sırası gelince düşer.
                gone, slide = start, drum @ shift(np.outer(PUSH * keyed(frames, (start - 7, 0), (start - 1, 1)), (0, 0, 1)))
            time = ((frames - gone) / FPS).clip(0)
            fall = slide[gone][None] @ shift(np.zeros((count, 3)))
            fall[:, :3, 3] += down[gone] * (0.25 * time + 4.9 * time ** 2)[:, None] + np.outer(time * (0.35 + 0.05 * k), (0, 0, 1))
            hidden = shift((0.0, -0.3, 0.9))  # Gözün arkası
            carried = driven @ shift(-bed(gun, k))
            m = np.where((frames < gone)[:, None, None], slide, fall)
            m = np.where((frames > gone + 20)[:, None, None], hidden, m)
            m = np.where((frames >= start + 3)[:, None, None], carried, m)
            out[name] = np.where((frames >= start + 15)[:, None, None], seated, m)
    return clips
