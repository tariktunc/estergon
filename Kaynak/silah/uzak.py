"""Askerlerin elindeki ve yerdeki hafif model: üçgenler, dokunun yapraklarına bakmadan, köşe köşe birleştirilerek azaltılır.

Köşeler birlikte taşındığı için yüzeyde delik açılmaz; en az hata yapan kenar önce kapanır (hatanın ölçüsü alan çarpı uzaklığın karesidir),
küçük parçalar (vida, diş) kendiliğinden sönüp gider. Yaprağından dışarı taşan köşe eski doku yerinde kalır: doku biraz esner, yanlış renk karışmaz.
"""
import heapq

import numpy as np

import ham
from glb import Mesh

STRETCH, SHORT = 0.02, 0.0005  # Dokunun esnemesinin ve uzun kenarın cezası


def plane(n, d, w):
    a, b, c = n
    return np.array([a * a, a * b, a * c, a * d, b * b, b * c, b * d, c * c, c * d, d * d]) * w


def error(q, p):
    x, y, z = p
    return (q[0] * x + 2 * (q[1] * y + q[2] * z + q[3])) * x + (q[4] * y + 2 * (q[5] * z + q[6])) * y + (q[7] * z + 2 * q[8]) * z + q[9]


def thin(meshes, most, loose=()):
    """meshes: dokusu yerleşmiş ağlar. Toplamı en çok most üçgen olan, delinmemiş kopyaları. loose: köşesini ötekilerle paylaşmayan ağların sıraları."""
    points, normals = np.concatenate([m.points for m in meshes]), np.concatenate([m.normals for m in meshes])
    start = np.cumsum([0] + [len(m.points) for m in meshes])
    faces = np.concatenate([m.faces + s for m, s in zip(meshes, start)])
    owner = np.repeat(np.arange(len(meshes)), [len(m.faces) for m in meshes])
    leaf, last = [], 0
    for m in meshes:
        label = ham.joined(m.points, m.faces, m.uv)
        leaf.append(label + last)
        last += label.max() + 1
    leaf = np.concatenate(leaf).tolist()
    group = np.repeat([k + 1 if k in loose else 0 for k in range(len(meshes))], np.diff(start))
    _, first, weld = np.unique(np.column_stack([np.round(points / 0.00015).astype(int), group]), axis=0, return_index=True, return_inverse=True)
    weld = weld.reshape(-1)
    at = points[first]
    corners, ring = faces.tolist(), weld[faces]
    good = (ring != np.roll(ring, 1, 1)).all(1)
    ring = ring.tolist()
    alive = good.tolist()

    f = at[np.array(ring)]
    cross = np.cross(f[:, 1] - f[:, 0], f[:, 2] - f[:, 0])
    double = np.linalg.norm(cross, axis=1)
    flat = cross / double[:, None].clip(1e-15)
    quadric, around, seen, sides = np.zeros((len(at), 10)), [set() for _ in at], {}, {}
    for k, v in enumerate(ring):
        if not alive[k]:
            continue
        q = plane(flat[k], -flat[k] @ f[k, 0], double[k] / 2)
        for i in range(3):
            quadric[v[i]] += q
            around[v[i]].add(k)
            seen.setdefault((v[i], leaf[k]), []).append(corners[k][i])
            edge = (min(v[i], v[i - 1]), max(v[i], v[i - 1]))
            sides[edge] = None if edge in sides else k
    for (a, b), k in sides.items():  # Açık kenar yerinde kalsın
        if k is not None:
            along = at[b] - at[a]
            n = np.cross(flat[k], along)
            long = np.linalg.norm(n)
            if long > 1e-9:
                n /= long
                q = plane(n, -n @ at[a], long * long)
                quadric[a] += q
                quadric[b] += q
    place, quadric = at.tolist(), quadric.tolist()
    normal, count = normals.tolist(), sum(alive)

    def area_normal(p, q, r):
        ux, uy, uz, vx, vy, vz = q[0] - p[0], q[1] - p[1], q[2] - p[2], r[0] - p[0], r[1] - p[1], r[2] - p[2]
        return uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx

    def cost(a, b):
        """a köşesini b'ye taşımanın bedeli; yüzey ters dönecekse yok."""
        p, target, missing, whole = place[a], place[b], 0.0, 0.0
        for k in around[a]:
            v = ring[k]
            if b in v:
                continue
            old = [place[i] for i in v]
            x, y, z = area_normal(*old)
            was = (x * x + y * y + z * z) ** 0.5
            s, t, u = area_normal(*[target if i == a else place[i] for i in v])
            now = (s * s + t * t + u * u) ** 0.5
            if x * s + y * t + z * u < 0.25 * was * now or now < 1e-12:
                return None
            whole += was / 2
            if (b, leaf[k]) not in seen:
                missing += was / 2
        far = (p[0] - target[0]) ** 2 + (p[1] - target[1]) ** 2 + (p[2] - target[2]) ** 2
        return max(0.0, error(quadric[a], target)) + max(0.0, error(quadric[b], target)) + far * (STRETCH * missing + SHORT * whole)

    version, heap = [0] * len(place), []

    def push(a, b):
        for s, t in ((a, b), (b, a)):
            c = cost(s, t)
            if c is not None:
                heapq.heappush(heap, (c, s, t, version[s], version[t]))

    for a, b in sides:
        push(a, b)
    worst = 0.0
    while count > most and heap:
        c, a, b, va, vb = heapq.heappop(heap)
        if version[a] != va or version[b] != vb:
            continue
        worst = max(worst, c)
        for k in list(around[a]):
            v = ring[k]
            if b in v:
                alive[k] = False
                count -= 1
                for i in v:
                    around[i].discard(k)
                continue
            i = v.index(a)
            v[i] = b
            around[b].add(k)
            options = seen.setdefault((b, leaf[k]), [])
            if options:
                n = area_normal(*[place[j] for j in v])
                corners[k][i] = max(options, key=lambda o: sum(x * y for x, y in zip(normal[o], n)))
            else:
                options.append(corners[k][i])
        around[a] = set()
        quadric[b] = [x + y for x, y in zip(quadric[a], quadric[b])]
        near = {i for k in around[b] for i in ring[k]} - {b}
        version[a] += 1
        version[b] += 1
        for i in near:
            push(i, b)
    print(f"    hafif model: {count} üçgen, en büyük hata {worst * 1e9:.1f} mm³·mm")

    out, alive, ring, corners = [], np.array(alive), np.array(ring), np.array(corners)
    for k, (m, s) in enumerate(zip(meshes, start)):
        mine = alive & (owner == k)
        if not mine.any():
            out.append(None)
            continue
        c, v = corners[mine], ring[mine]
        pair, index = np.unique(np.stack([c.reshape(-1), v.reshape(-1)], 1), axis=0, return_inverse=True)
        out.append(Mesh(at[pair[:, 1]], m.normals[pair[:, 0] - s], m.uv[pair[:, 0] - s], index.reshape(-1, 3)))
    return out
