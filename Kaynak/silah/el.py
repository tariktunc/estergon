"""Eldivenli kollar ve el kayıtları; bir kaydı başka bir silaha uydurma.

Kayıtlar (el/*.npz) silahın gövdesinin uzayındadır. Her kayıt ellerin hangi anda nereyi tuttuğunu ve o yerlerin noktasını bilir;
yeni silahın aynı adlı noktaları verilince el oraya taşınır, parmaklar yeni yüzeye oturur.
"""
import copy
import os

import numpy as np

from glb import FPS, Mesh, between, ease, pose, quaternion, rotation, shift, swing, turn, unit
from ham import spots, sprinkle

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "el") + "/"
FINGERS = ("thumb", "f_index", "f_middle", "f_ring", "f_pinky")
STILL = ("Idle", "Walk", "Run", "Aim", "Draw", "Fire")

# Her kayıt: silahın noktaları (metre: sağ, yukarı, geri), ellerin durakları ve oynayan parçaların bugünkü adları.
# Durak: (kare, yer). İki durak arasında el birinden öbürüne geçer. "oturma": parmakların yüzeye değdiği kare.
RECORDS = {
    "karabina": dict(
        yer={"tetik": (0, -0.035, -0.030), "kabza": (0, -0.025, 0.046), "kundak": (0, -0.012, -0.270), "sarjor": (0, -0.045, -0.105), "birak": (-0.018, 0, -0.060)},
        durak={"Reload": {"L": [(2, "kundak"), (18, "sarjor"), (102, "sarjor"), (114, "kundak")]},
               "ReloadEmpty": {"L": [(2, "kundak"), (18, "sarjor"), (90, "sarjor"), (102, "birak"), (118, "birak"), (131, "kundak")]}},
        oturma={"sarjor": 84, "birak": 110}, parca={"surgu": ("bolt", 0.110), "sarjor": "sarjor", "yedek": "yedek"}),
    "pompali": dict(
        yer={"tetik": (0, -0.020, -0.073), "kabza": (0, 0.032, -0.010), "kundak": (0, -0.020, -0.440), "sarjor": (0, -0.005, -0.195)},
        durak={"Reload": {"L": [(0, "kundak"), (12, "sarjor"), (190, "sarjor"), (205, "kundak")]}},
        oturma={"sarjor": 32}, parca={"surgu": ("pump", 0.088), "pompa": ("pump", 0.088), "sarjor": "mermiler"}),
    "agir": dict(
        yer={"tetik": (0, 0.025, -0.050), "kabza": (0, 0.035, 0.006), "kundak": (0, 0.050, -0.340), "sarjor": (-0.002, 0.040, -0.155), "kol": (0.045, 0.066, -0.083), "kapak": (0, 0.125, -0.215), "serit": (0, 0.110, -0.155)},
        durak={"Reload": {"R": [(3, "kabza"), (14, "kol"), (28, "kol"), (40, "kabza"), (205, "kabza"), (217, "kol"), (234, "kol"), (246, "kabza")],
                          "L": [(40, "kundak"), (58, "kapak"), (70, "kapak"), (82, "sarjor"), (132, "sarjor"), (146, "serit"), (162, "serit"), (172, "kapak"), (188, "kapak"), (203, "kundak")]}},
        oturma={"sarjor": 84, "kol": 22, "kapak": 62, "serit": 150}, parca={"surgu": ("bolt", 0.075), "kapak": "lid", "sarjor": "sarjor"}),
    "keskin": dict(
        yer={"tetik": (0, 0, -0.088), "kabza": (0, 0.012, 0.010), "kundak": (0, 0.020, -0.330), "sarjor": (0, -0.022, -0.169), "surgu": (0.050, 0.015, -0.095)},
        durak={"Fire": {"R": [(8, "kabza"), (27, "surgu"), (62, "surgu"), (76, "kabza")]},
               "Reload": {"L": [(4, "kundak"), (22, "sarjor"), (72, "sarjor"), (94, "kundak")], "R": [(96, "kabza"), (112, "surgu"), (156, "surgu"), (170, "kabza")]}},
        oturma={"sarjor": 36, "surgu": 40}, parca={"sarjor": "sarjor"}),
    # kayit.py çıkarır. kabza: kabzanın sırtı, kundak: destek elinin sardığı yer, sarjor: şarjörün tabanı, cekme: sürgünün arka tırtıkları.
    "tabanca": dict(
        yer={"tetik": (0, -0.030, -0.030), "kabza": (0, -0.050, 0.053), "kundak": (0, -0.060, 0.027), "sarjor": (0, -0.130, 0.044), "cekme": (0, 0.015, 0.050)},
        durak={"Reload": {"L": [(0, "kundak"), (13, "sarjor"), (76, "sarjor"), (100, "kundak")]},
               "ReloadEmpty": {"L": [(0, "kundak"), (13, "sarjor"), (74, "sarjor"), (88, "cekme"), (97, "cekme"), (116, "kundak")]}},
        oturma={"cekme": 92}, sabit=("kundak", "sarjor"), parca={"surgu": ("surgu", 0.031), "sarjor": "sarjor"}),
    # Şarjörü kabzanın içindeki kısa hafif makineli. Yalnız sağ elin tutuşu alınır (hold={"kabza": "makineli"}); doldurması karabinadan uyarlanır.
    "makineli": dict(yer={"tetik": (-0.007, -0.035, -0.015), "kabza": (-0.007, -0.024, 0.057)}, durak={}, oturma={}, parca={}),
}
LOAD, CYCLE, CYCLES = 12, 30, 6  # pompali: ilk fişeğe gidiş, bir fişeğin süresi (kare) ve kayıttaki fişek sayısı; oyun eksik fişek kadarını sondan oynatır (Weapon.ReloadClip)
for record in RECORDS.values():
    record["durak"].setdefault("ReloadEmpty", record["durak"].get("Reload", {}))


class Arms:
    """Eldivenli kolların ağı ve kemiklerin bağlama duruşu."""

    def __init__(self):
        data = np.load(HERE + "kol.npz")
        self.bones, self.bind = [str(b) for b in data["kemik"]], data["bag"].astype(float)
        self.surfaces = [(name, Mesh(*(data[f"{name}/{k}"].astype(float) for k in ("kose", "normal", "uv")), data[f"{name}/ucgen"].astype(int),
                                     data[f"{name}/kemik"].astype(int), data[f"{name}/pay"].astype(float))) for name in ("kol_kumas", "kol_eldiven")]

    def write(self, out, parent, size):
        """Ağı ve iskeleti dosyaya koyar; kemik adından düğüme sözlük döner. size: kolun boy oranı."""
        root = out.node("kol", parent)
        joints = {b: out.node(b, root) for b in self.bones}
        inverse = np.stack([np.linalg.inv(pose(m[:3, :3], m[:3, 3] * size)) for m in self.bind])
        out.info["skins"] = [{"joints": list(joints.values()), "inverseBindMatrices": out.data(inverse.swapaxes(1, 2).reshape(-1, 16), np.float32, "MAT4")}]
        out.node("kollar", parent, skin=0, mesh=out.mesh("kollar", [(name, m.moved(np.diag([size] * 3 + [1.0]))) for name, m in self.surfaces]))
        return joints


class Record:
    """Bir silahın bütün hareketleri: gövdenin göze göre, ellerin ve parçaların gövdeye göre yeri (kare, 4, 4)."""

    def __init__(self, name, arms):
        data = np.load(f"{HERE}{name}.npz")
        self.name, self.note, self.still = name, RECORDS[name], ()  # still: kundaktaki elin pompayla gitmediği hareketler
        self.clips = {}
        for key in data.files:
            if "/" in key and not key.endswith("/kare"):
                clip, node = key.split("/")
                v = data[key].astype(float)
                self.clips.setdefault(clip, {})[node] = np.broadcast_to(pose(rotation(v[:, 3:]), v[:, :3]), (int(data[clip + "/kare"]), 4, 4))
        far = lambda bind: np.linalg.norm(bind[arms.bones.index("DEF-forearm_R"), :3, 3] - bind[arms.bones.index("DEF-hand_R"), :3, 3])
        self.size = far(data["bag"].astype(float)) / far(arms.bind)
        self.at = {k: np.array(v, float) for k, v in self.note["yer"].items()}

    def hand(self, clip, side):
        return {b: m for b, m in self.clips[clip].items() if "_" + side in b}

    def firing(self, other):
        """Ateşi başka kayıttan alınmış kopya: eller yerinde kalır, gövde ve oynayan parça öbür kayıttaki gibi teper."""
        out = copy.copy(self)
        idle = {node: m[:1] for node, m in self.clips["Idle"].items()}
        shot, rest = other.clips["Fire"]["govde"], other.clips["Idle"]["govde"][0]
        still = {node: np.broadcast_to(m, (len(shot), 4, 4)) for node, m in idle.items()}
        still["govde"] = idle["govde"] @ np.linalg.inv(rest) @ shot
        node, full = self.note["parca"]["surgu"]
        still[node] = shift(np.outer(other.travel("Fire", "surgu") * full, (0, 0, 1))) @ still[node]
        out.clips, out.still = self.clips | {"Fire": still}, ("Fire",)
        return out

    def travel(self, clip, part):
        """Parçanın gidişi, tamamı 1 olacak biçimde."""
        node, full = self.note["parca"][part]
        tracks = self.clips[clip][node][:, 2, 3] - self.clips["Idle"][node][0, 2, 3]
        return (tracks / full).clip(0, 1)


class Surface:
    """Bir parçanın yüzeyi: noktanın yüzeye işaretli uzaklığı (içeride eksi)."""

    def __init__(self, points, normals):
        self.points, self.normals = points.astype(np.float32), normals.astype(np.float32)

    @staticmethod
    def of(mesh):
        face, share = sprinkle(mesh, 0.0016)
        return Surface(spots(mesh, face, share), unit(np.einsum("ni,nij->nj", share, mesh.normals[mesh.faces[face]])))

    def around(self, place, middle, reach):
        """Parçanın verilen yerdeki hâlinin, middle çevresindeki bölümü."""
        points = self.points @ place[:3, :3].T + place[:3, 3]
        near = np.linalg.norm(points - middle, axis=1) < reach
        return Surface(points[near], self.normals[near] @ place[:3, :3].T)

    def distance(self, p):
        if not len(self.points):
            return np.full(len(p), 1.0)
        p = p.astype(np.float32)
        far = (p * p).sum(1)[:, None] + (self.points * self.points).sum(1) - 2 * p @ self.points.T
        index = far.argmin(1)
        away = p - self.points[index]
        flat, far = np.einsum("ni,ni->n", away, self.normals[index]), np.linalg.norm(away, axis=1)
        return np.where(far < 0.004, flat, np.where(far < 0.015, np.sign(flat) * far, far))


class Hand:
    """Tek elin parmakları: eklem ekseni ve boğumların köşeleri."""

    def __init__(self, arms, side, size):
        self.side, self.chains, self.skin = side, {}, {}
        glove = next(m for name, m in arms.surfaces if name == "kol_eldiven")
        for finger in FINGERS:
            chain = [f"DEF-{finger}_0{k}_{side}" for k in (1, 2, 3)]
            self.chains[finger] = chain
            for b in chain:
                i = arms.bones.index(b)
                p = np.unique(glove.points[(glove.weights * (glove.joints == i)).sum(1) > 0.6].round(4), axis=0)
                self.skin[b] = (p[::1 + len(p) // 60] - arms.bind[i][:3, 3]) @ arms.bind[i][:3, :3] * size

    def hinge(self, bones, finger):
        """Kapanma ekseni (kare, 3): işaret parmağından serçeye eller aynı yöne kapanır."""
        a, b = (bones[k] for k in self.chains[finger][:2])
        curl = np.cross(a[:, :3, 1], b[:, :3, 1])
        return b[:, :3, 0] * np.sign(np.einsum("ni,ni->", curl, b[:, :3, 0]))

    def bent(self, bones, finger, first, rest, aside=0):
        """Parmağın ilk boğumu first, ötekiler rest kadar (radyan, kare başına) daha kapanır; bütünü kökünde aside kadar yana döner."""
        old, axis = [bones[b] for b in self.chains[finger]], self.hinge(bones, finger)
        if np.any(aside):
            swept = pose(turn(old[0][:, :3, 2], np.broadcast_to(aside, len(old[0]))), np.zeros(3))
            to = shift(old[0][:, :3, 3]) @ swept @ shift(-old[0][:, :3, 3])
            old, axis = [to @ m for m in old], np.einsum("nij,nj->ni", swept[:, :3, :3], axis)
        out, total, root = [], np.zeros(len(old[0])), old[0][:, :3, 3]
        for k, more in enumerate((first, rest, rest * 0.8)):
            total = total + more
            r = turn(axis, total) @ old[k][:, :3, :3]
            out.append(pose(r, root))
            if k < 2:
                root = root + np.einsum("nij,nj->ni", r, np.einsum("nji,nj->ni", old[k][:, :3, :3], old[k + 1][:, :3, 3] - old[k][:, :3, 3]))
        return out

    def points(self, chain, finger):
        return np.concatenate([self.skin[b] @ m[0, :3, :3].T + m[0, :3, 3] for b, m in zip(self.chains[finger], chain)])

    def press(self, bones, trigger):
        """İşaret parmağının ucunu tetiğe indiren açılar (ilk boğum, ötekiler, yana), radyan. Parmak kökünde en çok 12° yana açılır."""
        a, b, c = np.radians(np.stack(np.meshgrid(np.arange(-40, 61, 5), np.arange(-50, 71, 5), np.arange(-12, 13, 4)), -1).reshape(-1, 3)).T
        last = self.bent({k: np.broadcast_to(m[:1], (len(a), 4, 4)) for k, m in bones.items()}, "f_index", a, b, c)[2]
        away = (last[:, :3, :3] @ self.skin[self.chains["f_index"][2]].mean(0) + last[:, :3, 3] - trigger) * 100
        cost = np.linalg.norm(away, axis=1) * 10 + 0.02 * np.degrees(abs(a) + abs(b) + abs(c))
        best = int(cost.argmin())
        print(f"      ateşte parmak tetiğe {cost[best]:.0f} mm (cm: {away[best].round(1).tolist()}, yana {np.degrees(c[best]):.0f}°)")
        return a[best], b[best], c[best]

    def wrap(self, bones, surfaces):
        """Sağ başparmağı kabzaya dolayan açılar (ilk boğum, ötekiler, yana): metale girmez, ucu değer, duruşu az değişir."""
        spots, slopes = (np.concatenate([getattr(s, key) for s in surfaces]) for key in ("points", "normals"))
        few = Surface(spots[::1 + len(spots) // 4000], slopes[::1 + len(spots) // 4000])
        near = lambda p: few.distance(p) * 1000
        ahead = lambda chain: unit(chain[2][0, :3, 1])
        old, best = ahead([bones[b] for b in self.chains["thumb"]]), None
        for step, reach in ((12, 36), (4, 8)):  # Önce kaba, sonra en iyisinin çevresinde ince
            middle = best[1:] if best else (0, 0, 0)
            for a, b, c in np.stack(np.meshgrid(*[np.arange(-reach, reach + 1, step)] * 3), -1).reshape(-1, 3) + middle:
                chain = self.bent(bones, "thumb", *np.radians([[a], [b], [c]]))
                away = near(self.points(chain, "thumb"))
                tip = away[-len(self.skin[self.chains["thumb"][2]]):].min()
                cost = 4 * np.maximum(-1.5 - away, 0).mean() + 0.3 * max(tip, 0) + 0.06 * np.degrees(np.arccos(np.clip(ahead(chain) @ old, -1, 1))) + 0.01 * (abs(a) + abs(b) + abs(c))
                if best is None or cost < best[0]:
                    best = cost, a, b, c
        return np.radians(best[1:])

    def settle(self, bones, surfaces):
        """Tek karede parmakları oturtur: metale gireni açar, boşta kalanı yüzeye değene kadar kapatır. surfaces: [(Surface, yeri)].
        Her parmağın (ilk boğum, ötekiler) açısı döner. Sağ elin işaret parmağı gövdenin yanında düz durur: açılır ama kapanmaz."""
        out, text = {}, []
        for finger in FINGERS:
            reach = [s.around(m, bones[self.chains[finger][0]][0, :3, 3], 0.13) for s, m in surfaces]
            near = lambda p: np.min([s.distance(p) for s in reach], axis=0) * 1000
            if finger == "thumb" and self.side == "R":
                out[finger] = self.wrap(bones, reach)
                text.append(f"thumb {np.degrees(out[finger]).round()}")
                continue
            angles = np.radians(np.arange(-48, 13 if finger == "f_index" and self.side == "R" else 61, 4))
            found = [near(self.points(self.bent(bones, finger, np.array([a * 0.6]), np.array([a])), finger)) for a in angles]
            gap, deep = np.array([v.min() for v in found]), np.array([np.maximum(-1.0 - v, 0).mean() for v in found])
            zero = int(np.abs(angles).argmin())
            best = int((deep + np.abs(np.degrees(angles)) * 0.012).argmin())
            if best >= zero and gap[best] > 0.5:  # Boşta: yüzeye değene kadar kapanır.
                held = np.nonzero(gap[best:] <= 0.5)[0]
                best = best + held[0] if len(held) else zero
            out[finger] = angles[best] * 0.6, angles[best]
            text.append(f"{finger[-5:]} {np.degrees(angles[best]):.0f}° ({gap[best]:.0f} mm, batma {deep[best]:.1f})")
        print("     ", self.side, "; ".join(text))
        return out


def adapt(gun, record, arms, surfaces, holds):
    """Kaydı silaha uydurur. gun.points: silahın aynı adlı noktaları (gövde uzayında). surfaces: {parça: Mesh} (duruştaki yerinde).
    holds: {yer: (Record, hareket, nokta)}; o yerde elin duruşu başka kayıttan alınır. Döner: {hareket: {düğüm: (kare, 4, 4)}}."""
    solid = {p: Surface.of(m) for p, m in surfaces.items()}
    delta = {k: gun.points.get(k, record.at[k]) - record.at[k] for k in record.at}
    print("    kaymalar (cm):", {k: (v * 100).round(1).tolist() for k, v in delta.items()})
    hands = {s: Hand(arms, s, record.size) for s in "LR"}
    motions, bends = {}, {}
    for clip, tracks in record.clips.items():
        count = len(tracks["govde"])
        out = motions[clip] = {"": tracks["govde"]} | parts(gun, record, clip, count, delta)
        feed = breech(gun, record, clip, count, out) if "mentese" in gun.points else None
        for side, hand in hands.items():
            stops = record.note["durak"].get(clip, {}).get(side) or [(0, "kundak" if side == "L" else "kabza")]
            stops = [(f, k) if k in record.at else (f, "kundak") for f, k in stops]
            moves = record.hand(clip, side)

            def held(place):
                """El bütün hareket boyunca bu yerin kaymasıyla."""
                if place in holds:
                    other, source, point = holds[place]
                    grow = record.size / other.size
                    return {b: np.broadcast_to(pose(m[0, :3, :3], (m[0, :3, 3] - other.at[place]) * grow + point), (count, 4, 4)) for b, m in other.hand(source, side).items()}
                if place == "sarjor" and feed is not None:
                    return {b: feed @ m for b, m in moves.items()}
                away = delta.get(place, np.zeros(3))
                if place == "kundak" and "pump" in tracks and clip not in record.still:  # El pompayla gider; pompasız silahta kundakta kalır.
                    old = tracks["pump"] @ np.linalg.inv(record.clips["Idle"]["pump"][0]) @ np.append(record.at[place], 1)
                    away = (out.get("pompa", np.eye(4)) @ np.append(gun.points[place], 1) - old)[..., :3]
                if place == "surgu":  # El topuzu bırakmaz: yeni topuzun gittiği yer eksi kayıttakinin gittiği yer.
                    old = tracks["bolt"] @ np.linalg.inv(record.clips["Idle"]["bolt"][0]) @ np.append(record.at[place], 1)
                    away = (out["surgu"] @ np.append(gun.points[place], 1) - old)[:, :3]
                move = carry(gun, record) if place == "sarjor" else shift(away)
                return {b: (out["namlu"] if place == "kundak" and "namlu" in out else np.eye(4)) @ move @ m for b, m in moves.items()}

            def fitted(place, frame):
                bones = held(place)
                key = (side, place)
                if place in record.note.get("sabit", ()):  # Kaydın kendi parmakları olduğu gibi kalır.
                    return bones
                if key not in bends:
                    at = record.note["oturma"].get(place, frame)
                    there = [(s, out[p][min(at, count - 1)] if p and p in out else np.eye(4)) for p, s in solid.items()]
                    print(f"      {clip} {at}. kare, {place}:", end="")
                    bends[key] = hand.settle({b: m[at:at + 1] for b, m in bones.items()}, there)
                turns = {finger: np.full((count, len(angles)), angles) for finger, angles in bends[key].items()}
                if place == "kabza" and clip == "Fire" and "tetik" in gun.points:  # Parmak yalnız ateşte tetiktedir, sonra gövdenin yanına döner.
                    if "tetik" not in bends:
                        bends["tetik"] = hand.press({b: m[:1] for b, m in bones.items()}, gun.points["tetik"])
                    rest = np.pad(turns["f_index"], ((0, 0), (0, 1)))
                    turns["f_index"] = rest + (bends["tetik"] - rest) * (1 - ease((np.linspace(0, 1, count) - 0.55) / 0.4))[:, None]
                for finger, angles in turns.items():
                    fresh = hand.bent(bones, finger, *angles.T)
                    bones |= dict(zip(hand.chains[finger], fresh))
                return bones

            ready = {place: fitted(place, f) for f, place in stops}
            frames, now = np.arange(count), ready[stops[0][1]]
            for (f0, a), (f1, b) in zip(stops, stops[1:]):
                if a != b:
                    share = ease((frames - f0) / (f1 - f0))
                    late = frames > f0
                    now = {k: np.where(late[:, None, None], between(ready[a][k], ready[b][k], share), now[k]) for k in now}
            out |= now
    return motions


def carry(gun, record):
    """Şarjörün ve onu tutan elin kayıttaki yerinden silahtaki yerine taşınması; eğik kabzada yolu da kabzayla yatar (gun.rake)."""
    return shift(gun.points.get("sarjor", record.at["sarjor"])) @ pose(turn([1, 0, 0], -np.radians(getattr(gun, "rake", 0))), np.zeros(3)) @ shift(-record.at["sarjor"])


def parts(gun, record, clip, count, delta):
    """Oynayan parçaların hareketi: hepsi duruşta birim matristir (ağları duruştaki yerindedir)."""
    out, t = {}, np.arange(count) / FPS
    for part, how in gun.moves.items():
        if part in ("sarjor", "yedek"):
            source = record.note["parca"].get(part)
            if source is None:
                continue
            seat = np.linalg.inv(record.clips["Idle"][record.note["parca"]["sarjor"]][0])
            to = carry(gun, record)
            out[part] = to @ record.clips[clip][source] @ seat @ np.linalg.inv(to)
        elif part == "namlu":
            continue
        elif part == "kapak":
            base, now = record.clips["Idle"]["lid"][0], record.clips[clip]["lid"]
            opened = now[:, :3, :3] @ base[:3, :3].T
            out[part] = pose(turn([1, 0, 0], np.arctan2(opened[:, 2, 1], opened[:, 1, 1]) * how), np.zeros(3))
            hinge = gun.points["kapak"]
            out[part] = shift(hinge) @ out[part] @ shift(-hinge)
        elif part == "tetik":
            press = np.where(clip == "Fire", ease(1 - t / 0.12), 0)
            hinge = gun.points["tetik"] + (0, 0.018, 0)
            out[part] = shift(hinge) @ pose(turn(np.array([[1.0, 0, 0]]), press * how), np.zeros(3)) @ shift(-hinge)
        elif part == "horoz":  # Sürgü geri gelince kurulur, onunla iner.
            hinge = gun.points["horoz"]
            out[part] = shift(hinge) @ pose(turn(np.array([[1.0, 0, 0]]), record.travel(clip, "surgu") * how), np.zeros(3)) @ shift(-hinge)
        elif part == "surgu" and "mil" in gun.points:  # Sürgü kolu mil çevresinde kalkar, sonra geri gelir.
            turned = record.clips[clip]["bolt"] @ np.linalg.inv(record.clips["Idle"]["bolt"][0])
            back = record.clips[clip]["bolt"][:, 2, 3] - record.clips["Idle"]["bolt"][0, 2, 3]
            axis = gun.points["mil"]
            out[part] = shift(np.outer(back * how[1], (0, 0, 1)) + axis) @ pose(turn(np.array([[0, 0, 1.0]]), np.arctan2(turned[:, 1, 0], turned[:, 0, 0]) * how[0]), np.zeros(3)) @ shift(-axis)
        else:
            out[part] = shift(np.outer(record.travel(clip, part), how))
    return out


def breech(gun, record, clip, count, out):
    """Namlusu kırılan tüfek: doldururken namlu menteşesinde aşağı açılır, son iki fişek yataklara (yatak1, yatak2) arkadan girer, sonra kapanır.
    Namlunun ve iki fişeğin (sarjor, yedek) hareketini out'a yazar; kayıttaki doldurma hareketini yatağa taşıyan yeri döndürür."""
    frames, end, reloading = np.arange(count), LOAD + CYCLE * CYCLES, clip.startswith("Reload")
    share = ease((frames - 2) / 10) * (1 - ease((frames - end - 6) / 9)) * reloading
    hinge = gun.points["mentese"]
    barrel = out["namlu"] = shift(hinge) @ pose(turn(np.array([[1.0, 0, 0]]), -np.radians(gun.moves["namlu"]) * share), np.zeros(3)) @ shift(-hinge)
    beds = np.stack([gun.points["yatak1"], gun.points["yatak2"]])
    turned = pose(turn([0, 0, 1], np.radians(-70)), np.zeros(3)) @ shift(-(record.at["sarjor"] + (0, 0.019, -0.010)))  # Kayıtta alttan gelen el burada soldan gelir.
    feed = barrel @ shift(beds[(frames >= end - CYCLE).astype(int)]) @ turned
    seat = np.linalg.inv(record.clips["Idle"]["mermiler"][0])
    hidden = barrel @ shift((0, 0, -0.12))  # Boş yatağın fişeği namlunun içinde durur, görünmez.
    waiting = reloading & (frames < end) & ((frames < LOAD) | ((frames - LOAD) % CYCLE < 4))  # El fişeği daha almadı
    out["sarjor"] = np.where(waiting[:, None, None], hidden, feed @ record.clips[clip]["mermiler"] @ seat @ np.linalg.inv(shift(beds[0]) @ turned))
    out["yedek"] = np.where((reloading & (frames >= end - CYCLE))[:, None, None], barrel, hidden)  # İlk yatağa giren fişek
    return feed


def aim(motions, eye, front, distance):
    """Nişan hareketinin sonunda gez ile arpacık gözün tam önünde olur; göz gezden distance kadar geridedir."""
    path = motions["Aim"][""]
    turned = swing(unit(front - eye), np.array([0.0, 0, -1]))
    end = pose(turned, np.array([0, 0, -distance]) - turned @ eye)
    motions["Aim"][""] = between(np.broadcast_to(path[:1], path.shape), np.broadcast_to(end, path.shape), ease(np.linspace(0, 1, len(path))))
