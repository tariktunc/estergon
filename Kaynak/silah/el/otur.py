"""Sağ elin insan sınırları içindeki duruşu ve silahın yüzeyine uzaklığı. Uzaklıklar mm, açılar derecedir."""
import numpy as np

from sahne import DOTS, pose, turn, unit

LONG = ("f_index", "f_middle", "f_ring", "f_pinky")
FINGERS = ("thumb",) + LONG
MM = 1000.0
BENDS = ((-12, 85), (0, 100), (0, 65), (-9, 9))  # Dört parmak: kök, orta, uç boğumun bükülmesi ve yana açılma
THUMB = ((-20, 45), (-35, 35), (-25, 25), (-10, 60), (-15, 70))  # Başparmak: kökün içe, karşıya, kendi çevresinde dönüşü; orta ve uç boğum


class Field:
    """Ağların (nokta, normal, üçgen) yüzeyine işaretli uzaklık (içeride eksi), verilen kutunun içinde seyrek ızgarada."""

    def __init__(self, meshes, low, high, step=0.003):
        low, high, points, normals = np.array(low, float), np.array(high, float), [], []
        for p, n, faces in meshes:
            near = ((p[faces].max(1) > low - 0.02) & (p[faces].min(1) < high + 0.02)).all(1)
            corners, slopes = p[faces[near]], n[faces[near]]
            area = np.linalg.norm(np.cross(corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0]), axis=1) / 2
            face = np.repeat(np.arange(len(corners)), np.minimum((area / 1.2e-6).astype(int) + 1, 20000))
            share = DOTS[np.arange(len(face)) % len(DOTS)]
            share = np.concatenate([1 - share.sum(1, keepdims=True), share], 1)[..., None]
            points.append((corners[face] * share).sum(1))
            normals.append(unit((slopes[face] * share).sum(1)))
        points, normals = np.concatenate(points), np.concatenate(normals)
        inside = ((points > low - 0.01) & (points < high + 0.01)).all(1)
        points, normals = points[inside], normals[inside]
        self.low, self.step, self.size = low, step, np.ceil((high - low) / step).astype(int) + 1
        spots = np.stack(np.meshgrid(*map(np.arange, self.size), indexing="ij"), -1) * step + low
        nearest = np.full(self.size, -1)
        nearest[tuple(((points - low) / step).round().astype(int).clip(0, self.size - 1).T)] = np.arange(len(points))
        far = lambda index: np.where(index >= 0, np.linalg.norm(spots - points[index], axis=-1), 9.0)
        best = far(nearest)
        for jump in (32, 16, 8, 4, 2, 1, 1):  # En yakın nokta komşudan komşuya yayılır.
            for axis in range(3):
                for way in (-jump, jump):
                    other = np.roll(nearest, way, axis)
                    other[(slice(None),) * axis + (slice(0, jump) if way > 0 else slice(-jump, None),)] = -1
                    away = far(other)
                    nearest, best = np.where(away < best, other, nearest), np.minimum(away, best)
        self.away = best * np.where(((spots - points[nearest]) * normals[nearest]).sum(-1) < 0, -1, 1) * MM

    def __call__(self, points):
        q = (points - self.low) / self.step
        i = np.floor(q).astype(int).clip(0, self.size - 2)
        t, out = np.clip(q - i, 0, 1), 0
        for corner in np.ndindex(2, 2, 2):
            out = out + self.away[tuple((i + corner).T)] * np.abs(1 - np.array(corner) - t).prod(1)
        return out + np.linalg.norm((q - q.clip(0, self.size - 1)) * self.step, axis=1) * MM


def metal(gun):
    """Silahın duruştaki ağları."""
    for name, p, n, faces in gun.parts:
        if not name.startswith("mermiler"):
            m = np.eye(4) if name == "govde" else gun.track(name)
            yield p @ m[:3, :3].T + m[:3, 3], n @ m[:3, :3].T, faces


class Hand:
    """Bir elin kemikleri, parmak iç yüzeyleri ve açılardan duruş."""

    def __init__(self, gun, side="R"):
        bind = np.linalg.inv(gun.inverse)
        self.root = f"DEF-hand_{side}"
        root = np.linalg.inv(bind[gun.at[self.root]])
        self.names = [b for b in gun.bones if b.endswith("_" + side) and any(k in b for k in ("hand", "palm", "thumb", "f_"))]
        self.place = {b: root @ bind[gun.at[b]] for b in self.names}  # Kemiğin yeri, elin uzayında
        self.chain = {f: [f"DEF-{f}_0{k}_{side}" for k in (1, 2, 3)] for f in FINGERS}
        self.step = {f: [self.place[c[0]]] + [np.linalg.inv(self.place[a]) @ self.place[b] for a, b in zip(c, c[1:])] for f, c in self.chain.items()}
        idle, self.sign = gun.posed(), {}
        for finger, chain in self.chain.items():  # Parmağın kapanma yönü, bugünkü tutuştan
            a = [idle[gun.at[b]] for b in chain]
            curl = np.cross(a[0][:3, 1], a[1][:3, 1]) + np.cross(a[1][:3, 1], a[2][:3, 1])
            self.sign[finger] = np.sign(curl @ a[1][:3, 0])
        knuckle = lambda f: self.place[self.chain[f][0]][:3, 3]
        self.along = unit(knuckle("f_middle"))  # Bilekten orta parmağa, serçeden işarete ve elin sırtına bakan eksenler
        across = knuckle("f_index") - knuckle("f_pinky")
        self.across = unit(across - self.along * (across @ self.along))
        self.back = np.cross(self.across, self.along) * (1 if side == "L" else -1)

        glove = gun.arms["kol_eldiven"]
        share = np.stack([(glove["WEIGHTS_0"] * (glove["JOINTS_0"] == gun.at[b])).sum(1) for b in self.names], 1).astype(float)
        whole = np.nonzero(share.sum(1) > 0.98)[0]
        whole = whole[np.unique(glove["POSITION"][whole].round(4), axis=0, return_index=True)[1]]
        whole = np.random.default_rng(1).permutation(whole)[:1500]
        self.points, self.share = glove["POSITION"][whole].astype(float), share[whole] / share[whole].sum(1, keepdims=True)
        self.inverse = np.stack([gun.inverse[gun.at[b]] for b in self.names])
        spots, slopes, owner = self.points @ root[:3, :3].T + root[:3, 3], glove["NORMAL"][whole] @ root[:3, :3].T, np.array(self.names)[self.share.argmax(1)]
        palm = np.array(["palm" in b or "hand" in b for b in owner])
        self.palm = np.nonzero(palm & (slopes @ self.back < -0.4) & (spots @ self.along > 0.18 * np.linalg.norm(knuckle("f_middle"))))[0]
        self.pad = {}
        for finger, chain in self.chain.items():
            for k, b in enumerate(chain):
                m = self.place[b]
                self.pad[finger, k] = np.nonzero((owner == b) & (self.share.max(1) > 0.6) & (slopes @ np.cross(m[:3, 0] * self.sign[finger], m[:3, 1]) > 0.3))[0]

    def pose(self, hand, angles):
        """Bütün el kemikleri. angles: {parmak: açılar}; dört parmakta kök, orta, uç, yana; başparmakta THUMB sırasıyla."""
        out = {b: hand @ self.place[b] for b in self.names if "palm" in b or "hand" in b}
        spin = lambda axis, angle: pose(turn(np.eye(3)[axis], np.radians(angle)), np.zeros(3))
        for finger, chain in self.chain.items():
            s, a, m = self.sign[finger], angles[finger], hand
            turns = [spin(0, s * a[0]) @ spin(2, a[1]) @ spin(1, a[2]), spin(0, s * a[3]), spin(0, s * a[4])] if finger == "thumb" else [spin(2, a[3]) @ spin(0, s * a[0]), spin(0, s * a[1]), spin(0, s * a[2])]
            for b, step, r in zip(chain, self.step[finger], turns):
                m = out[b] = m @ step @ r
        return out

    def skin(self, bones):
        m = np.einsum("nk,kij->nij", self.share, np.stack([bones[b] for b in self.names]) @ self.inverse)
        return np.einsum("nij,nj->ni", m[:, :3, :3], self.points) + m[:, :3, 3]

    def owned(self, finger):
        """Parmağa bağlı noktalar."""
        return self.share[:, [finger in b for b in self.names]].sum(1) > 0.5


def search(cost, start, spread, rounds, crowd, seed=0):
    """En ucuz sayı dizisini arar (kovaryansını kendi öğrenen evrimsel arama). Döner: ücret, dizi."""
    random, n, half = np.random.default_rng(seed), len(start), crowd // 2
    w = np.log(half + 0.5) - np.log(np.arange(1, half + 1))
    w /= w.sum()
    m = 1 / (w ** 2).sum()
    cs, cc = (m + 2) / (n + m + 5), (4 + m / n) / (n + 4 + 2 * m / n)
    damp = 1 + cs + 2 * max(0, np.sqrt((m - 1) / (n + 1)) - 1)
    c1 = 2 / ((n + 1.3) ** 2 + m)
    cm = min(1 - c1, 2 * (m - 2 + 1 / m) / ((n + 2) ** 2 + m))
    usual = np.sqrt(n) * (1 - 1 / (4 * n) + 1 / (21 * n * n))
    middle, spread, size, shape, ps, pc, best = np.array(start, float), np.array(spread, float), 1.0, np.eye(n), np.zeros(n), np.zeros(n), (np.inf, start)
    for k in range(rounds):
        if k % 5 == 0:
            root, base = np.linalg.eigh((shape + shape.T) / 2)
            root = np.sqrt(root.clip(1e-14))
        steps = (random.standard_normal((crowd, n)) * root) @ base.T
        tries = middle + size * steps * spread
        costs = np.array([cost(x) for x in tries])
        order = np.argsort(costs)
        if costs[order[0]] < best[0]:
            best = costs[order[0]], tries[order[0]]
        chosen = steps[order[:half]]
        mean = w @ chosen
        middle = middle + size * mean * spread
        ps = (1 - cs) * ps + np.sqrt(cs * (2 - cs) * m) * (base / root) @ base.T @ mean
        calm = np.linalg.norm(ps) / np.sqrt(1 - (1 - cs) ** (2 * (k + 1))) < (1.4 + 2 / (n + 1)) * usual
        pc = (1 - cc) * pc + calm * np.sqrt(cc * (2 - cc) * m) * mean
        shape = (1 - c1 - cm) * shape + c1 * np.outer(pc, pc) + cm * (chosen.T * w) @ chosen
        size *= np.exp(cs / damp * (np.linalg.norm(ps) / usual - 1))
    return best
