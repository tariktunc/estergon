"""Oyundaki bıçağın kolları ve hareketleri; sağ elin parmaklarını yeni kabzaya oturtma. Ölçüler bıçağın gövdesinin uzayındadır."""
import numpy as np

from glb import Reader, pose, turn, unit
from ham import spots, sprinkle

FINGERS = ("thumb", "f_index", "f_middle", "f_ring", "f_pinky")
SLEEVE, GLOVE = "kol_kumas", "kol_eldiven"


def along(p, a, b):
    """Noktaların a-b doğru parçasına uzaklığı."""
    share = ((p - a) @ (b - a) / ((b - a) @ (b - a))).clip(0, 1)
    return np.linalg.norm(p - a - share[:, None] * (b - a), axis=1)


class Hands:
    """Var olan bıçak dosyasından kolların ağı, kemikleri ve bütün hareketler. Eldiven değişince betik yeniden çalıştırılır."""

    def __init__(self, path):
        file = Reader(path)
        skin = file.info["skins"][0]
        self.bones = [file.names[k] for k in skin["joints"]]
        self.bind = np.linalg.inv(file.data(skin["inverseBindMatrices"]).reshape(-1, 4, 4).swapaxes(1, 2).astype(float))
        self.surfaces = file.mesh("kollar")
        self.clips = {a["name"]: file.clip(a) for a in file.info["animations"]}
        self.grip = {b: self.clips["Idle"][b][0] for b in self.bones}  # Sağ el bütün kayıtlarda kabzada aynı durur.
        glove = next(m for name, m in self.surfaces if name == GLOVE)
        self.skin = {}
        for i, b in enumerate(self.bones):
            p = np.unique(glove.points[(glove.weights * (glove.joints == i)).sum(1) > 0.6].round(4), axis=0)
            self.skin[b] = (p[::1 + len(p) // 70] - self.bind[i][:3, 3]) @ self.bind[i][:3, :3] if len(p) else p

    def write(self, out, parent):
        """Ağı ve iskeleti dosyaya koyar; kemik adından düğüme sözlük döner."""
        root = out.node("kol", parent)
        joints = {b: out.node(b, root) for b in self.bones}
        out.info["skins"] = [{"joints": list(joints.values()), "inverseBindMatrices": out.data(np.linalg.inv(self.bind).swapaxes(1, 2).reshape(-1, 16), np.float32, "MAT4")}]
        out.node("kollar", parent, skin=0, mesh=out.mesh("kollar", self.surfaces))
        return joints

    def points(self, chain):
        return [self.skin[b] @ m[:3, :3].T + m[:3, 3] for b, m in chain.items()]

    def bent(self, finger, first, rest):
        """Sağ elin parmağı; ilk boğum first, ötekiler rest kadar (derece) daha kapanır: {kemik: duruş}."""
        names = [f"DEF-{finger}_0{k}_R" for k in (1, 2, 3)]
        old = [self.grip[b] for b in names]
        hinge = old[1][:3, 0] * np.sign(np.cross(old[0][:3, 1], old[1][:3, 1]) @ old[1][:3, 0])
        out, total, root = {}, 0.0, old[0][:3, 3]
        for k, more in enumerate((first, rest, rest * 0.8)):
            total += np.radians(more)
            r = turn(hinge, total) @ old[k][:3, :3]
            out[names[k]] = pose(r, root)
            if k < 2:
                root = root + r @ old[k][:3, :3].T @ (old[k + 1][:3, 3] - old[k][:3, 3])
        return out

    def settle(self, meshes):
        """Parmakları kabzaya oturtur: içine gireni açar, boşta kalanı değene kadar kapatır. Döner: {parmak: (ilk boğum, ötekiler)}."""
        points, normals = [], []
        for m in meshes:
            face, share = sprinkle(m, 0.0014)
            points.append(spots(m, face, share))
            normals.append(unit(np.einsum("ni,nij->nj", share, m.normals[m.faces[face]])))
        points, normals = np.concatenate(points).astype(np.float32), np.concatenate(normals).astype(np.float32)

        def gap(p, near):
            """Noktaların yüzeye işaretli uzaklığı (milimetre, içeride eksi)."""
            p = p.astype(np.float32)
            index = ((p * p).sum(1)[:, None] + (near[0] * near[0]).sum(1) - 2 * p @ near[0].T).argmin(1)
            away = p - near[0][index]
            far = np.linalg.norm(away, axis=1)
            return np.where(np.einsum("ni,ni->n", away, near[1][index]) < 0, -far, far) * 1000

        palm = np.concatenate([self.skin[b] @ self.grip[b][:3, :3].T + self.grip[b][:3, 3] for b in self.bones if b.endswith("_R") and ("palm" in b or "hand" in b) and len(self.skin[b])])
        d = gap(palm, (points, normals))
        print(f"    avuç: en yakın {d.min():.1f} mm, içeride kalan nokta %{100 * (d < -1).mean():.0f}")
        tried, limbs = {}, []  # limbs: yerine oturmuş parmakların boğumları (baş, son, yarıçap); başparmak içlerine girmez

        def cost(finger, first, rest):
            key = finger, first, rest
            if key not in tried:
                mine = np.linalg.norm(points - self.grip[f"DEF-{finger}_01_R"][:3, 3], axis=1) < 0.13
                parts = [gap(p, (points[mine], normals[mine])) for p in self.points(self.bent(finger, first, rest))]
                deep = sum(np.maximum(-0.6 - d, 0).mean() for d in parts)
                loose = sum(np.clip(d.min(), 0, 12) * w for d, w in zip(parts, (0.03, 0.08, 0.12)))
                if finger == "thumb":
                    deep += sum(np.maximum(wide - along(p, a, b), 0).mean() * 1000 for p in self.points(self.bent(finger, first, rest)) for a, b, wide in limbs)
                tried[key] = deep * 3 + loose + 0.012 * (abs(first) + abs(rest)), min(d.min() for d in parts), deep
            return tried[key][0]

        def refine(finger, best):
            for step in (6, 3, 1):
                best = min(((best[0] + i * step, best[1] + j * step) for i in (-1, 0, 1) for j in (-1, 0, 1)), key=lambda v: cost(finger, *v))
            print(f"    {finger}: {best[0]}°, {best[1]}°; en yakın {tried[finger, *best][1]:.1f} mm, ortalama batma {tried[finger, *best][2]:.2f} mm")
            return best

        # Önce dört parmak birlikte kapanır, sonra her biri birkaç derece kendi yerini bulur: yan yana, doğal dururlar. Başparmak eski yerinden az oynar.
        grid = [(a, b) for a in range(-24, 37, 6) for b in range(-24, 49, 6)]
        whole = min(grid, key=lambda v: sum(cost(f, *v) for f in FINGERS[1:]))
        out = {finger: refine(finger, whole) for finger in FINGERS[1:]}
        for finger, bend in out.items():
            for b, m in self.bent(finger, *bend).items():
                tip = m[:3, 3] + m[:3, 1] * self.skin[b][:, 1].max()
                limbs.append((m[:3, 3], tip, np.median(along(self.points({b: m})[0], m[:3, 3], tip))))
        out["thumb"] = refine("thumb", (0, 0))
        return out
