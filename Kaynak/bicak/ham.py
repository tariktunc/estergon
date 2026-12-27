"""Ham modeli okur, hazırlar ve hafifletir: parçalara ayırma, görünmeyen iç yüzeyleri atma, üçgen azaltma."""
import json
import os
import subprocess

import numpy as np

from glb import Mesh, unit

TOOLS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "arac")


def tool(godot, script, *args):
    done = subprocess.run([godot, "--headless", "--path", TOOLS, "--script", script, "--", *args], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if done.returncode or "SCRIPT ERROR" in done.stderr:
        raise SystemExit(f"{script}: {done.stdout[-600:]}{done.stderr[-1500:]}")


def read(folder):
    """ac.gd'nin yazdıkları: (düğüm yolu, malzeme adı, Mesh) listesi ve malzemeler."""
    note = json.load(open(f"{folder}/parcalar.json", encoding="utf-8"))
    blob = np.fromfile(f"{folder}/veri.bin", np.uint8)
    out = []
    for p in note["parcalar"]:
        at, n = p["yer"], p["kose"]

        def take(kind, count, wide):
            nonlocal at
            size = count * wide * 4
            values = blob[at:at + size].view(kind).reshape(count, wide)
            at += size
            return values

        out.append((p["ad"], p["malzeme"], Mesh(take(np.float32, n, 3).astype(float), take(np.float32, n, 3).astype(float), take(np.float32, n, 2).astype(float), take(np.int32, int(p["ucgen"]), 3).astype(int))))
    return out, note["malzemeler"]


def joined(points, faces):
    """Köşe yeri paylaşan üçgenler bir parçadır; her üçgenin parça numarası."""
    spot = np.unique((points[faces.reshape(-1)] * 2e4).round().astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1, 3)
    label = np.arange(spot.max() + 1)
    while True:  # En küçük numara komşulara yayılır.
        fresh = label.copy()
        np.minimum.at(fresh, spot.reshape(-1), np.repeat(label[spot].min(1), 3))
        fresh = fresh[fresh]
        if (fresh == label).all():
            return np.unique(label[spot[:, 0]], return_inverse=True)[1].reshape(-1)
        label = fresh


def rounded(mesh):
    """Her üçgeni dörde böler; yeni köşeler yumuşak yüzeyin yayına oturur, düz yüzey ve keskin kenar yerinde kalır."""
    f, count = mesh.faces, len(mesh.points)
    edges = np.sort(np.stack([f, np.roll(f, -1, 1)], -1).reshape(-1, 2), 1)
    pairs, index = np.unique(edges, axis=0, return_inverse=True)
    a, b = pairs.T
    mix = lambda v: (v[a] + v[b]) / 2
    middle = mix(mesh.points)
    lean = lambda k: np.einsum("ni,ni->n", middle - mesh.points[k], mesh.normals[k])[:, None] * mesh.normals[k]
    out = -(lean(a) + lean(b)) / 4
    # Aynı kenarı paylaşan yüzler ayrılmasın diye kenarın bütün kopyaları aynı yere taşınır.
    spot = np.unique((middle * 2e4).round().astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)
    total = np.zeros((spot.max() + 1, 3))
    np.add.at(total, spot, out)
    middle = middle + total[spot] / np.bincount(spot)[spot][:, None]
    m = count + index.reshape(-1, 3)
    faces = np.concatenate([np.stack([f[:, 0], m[:, 0], m[:, 2]], 1), np.stack([m[:, 0], f[:, 1], m[:, 1]], 1), np.stack([m[:, 2], m[:, 1], f[:, 2]], 1), m])
    return Mesh(np.concatenate([mesh.points, middle]), np.concatenate([mesh.normals, unit(mix(mesh.normals))]), np.concatenate([mesh.uv, mix(mesh.uv)]), faces)


# ------------------------------------------------------------------ Nokta serpme: görünürlük, siluet ve bakma resimleri

def sprinkle(mesh, step):
    """Yüzeye yaklaşık step aralıklı noktalar; hangi üçgende oldukları ve üçgen içindeki yerleri."""
    p = mesh.points[mesh.faces]
    edge = np.linalg.norm(np.roll(p, -1, 1) - p, axis=2)
    first = edge.argmax(1)  # Taban en uzun kenardır; ince uzun üçgene gereksiz nokta düşmez.
    long = edge.max(1)
    high = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1) / long.clip(1e-9)
    n, m = (np.ceil(v / step).astype(int).clip(1, 4000) for v in (long, high))
    face = np.repeat(np.arange(len(p)), n * m)
    k = np.arange(len(face)) - np.repeat(np.cumsum(n * m) - n * m, n * m)
    v = (k // n[face] + 0.5) / m[face]
    u = (k % n[face] + 0.5) / n[face] * (1 - v)
    share = np.empty((len(face), 3))
    row = np.arange(len(face))
    for turn_, value in enumerate((1 - u - v, u, v)):
        share[row, (first[face] + turn_) % 3] = value
    return face, share


def spots(mesh, face, share):
    return np.einsum("ni,nij->nj", share, mesh.points[mesh.faces[face]])


def frames(count):
    """Küreye eşit dağılmış bakış yönleri (her biri 3x3: sağ, yukarı, bakana doğru)."""
    i = np.arange(count) + 0.5
    z, a = 1 - 2 * i / count, np.pi * (1 + 5 ** 0.5) * i
    look = np.stack([np.sqrt(1 - z * z) * np.cos(a), z, np.sqrt(1 - z * z) * np.sin(a)], -1)
    up = np.where(np.abs(look[:, 1:2]) > 0.95, [[1.0, 0, 0]], [[0, 1.0, 0]])
    right = unit(np.cross(up, look))
    return np.stack([right, np.cross(look, right), look], 1)


def visible(meshes, step=0.0011, views=64):
    """Her ağın dışarıdan görünen üçgenleri. Üst üste duran bütün ağlar birbirini örter."""
    found = [sprinkle(m, step * 0.8) for m in meshes]
    points = np.concatenate([spots(m, *f) for m, f in zip(meshes, found)]).astype(np.float32)
    owner = np.repeat(np.arange(len(meshes)), [len(f) for f, _ in found])
    seen = np.zeros(len(points), bool)
    for frame in frames(views).astype(np.float32):
        flat = points @ frame.T
        cell = np.floor((flat[:, :2] - flat[:, :2].min(0)) / step).astype(np.int64)
        wide = cell[:, 0].max() + 1
        key = cell[:, 1] * wide + cell[:, 0]
        depth = np.full(key.max() + 1, -np.inf, np.float32)
        np.maximum.at(depth, key, flat[:, 2])
        seen |= flat[:, 2] > depth[key] - step * 1.5
    return [np.bincount(f[seen[owner == k]], minlength=len(m.faces)) > 0 for k, (m, (f, _)) in enumerate(zip(meshes, found))]


def shell(parts):
    """Hiçbir hâlde görünmeyen iç yüzeyleri atar. parts: {parça: [(malzeme, Mesh)]}; oynayan parça yokken de bakılır."""
    names = [(p, k) for p, list_ in parts.items() for k in range(len(list_))]
    all_ = [parts[p][k][1] for p, k in names]
    seen = visible(all_)
    for part in parts:
        mine = [i for i, (p, _) in enumerate(names) if p == part]
        for i, more in zip(mine, visible([all_[i] for i in mine])):
            seen[i] |= more
    out = {}
    for (part, k), mask in zip(names, seen):
        if mask.any():
            surface, mesh = parts[part][k]
            out.setdefault(part, []).append((surface, mesh.part(mask)))
    return out


# ------------------------------------------------------------------ Üçgen azaltma

def steps(godot, folder, meshes):
    """Her ağın basamakları: [(hata, üçgenler)], ilki ağın kendisi."""
    os.makedirs(folder, exist_ok=True)
    json.dump([[len(m.points), len(m.faces), int(len(m.uv) > 0 and np.ptp(m.uv) == 0)] for m in meshes], open(f"{folder}/ag.json", "w"))
    with open(f"{folder}/ag.bin", "wb") as f:
        for m in meshes:
            for values, kind in ((m.points, np.float32), (m.normals, np.float32), (m.uv, np.float32), (m.faces[:, [0, 2, 1]], np.int32)):
                f.write(np.ascontiguousarray(values, kind).tobytes())
    tool(godot, "azalt.gd", folder)
    out, blob, at = [[(0.0, m.faces)] for m in meshes], np.fromfile(f"{folder}/basamak.bin", np.int32), 0
    for k, error, count in json.load(open(f"{folder}/basamak.json")):
        count = int(count)
        out[int(k)].append((error, blob[at:at + count * 3].reshape(-1, 3)[:, [0, 2, 1]].astype(int)))
        at += count * 3
    return out


def lighten(ladders, most, limit=1.0):
    """Toplam üçgen most'un altına inene ya da hata limit'i aşana kadar en küçük hatalı basamağı atlar; her ağın seçilen üçgenleri ve en büyük hata."""
    at = [0] * len(ladders)
    total = sum(len(l[0][1]) for l in ladders)
    worst = 0.0
    while total > most:
        ready = [(l[i + 1][0], k) for k, (l, i) in enumerate(zip(ladders, at)) if i + 1 < len(l)]
        if not ready or min(ready)[0] > limit:
            break
        error, k = min(ready)
        total -= len(ladders[k][at[k]][1]) - len(ladders[k][at[k] + 1][1])
        at[k] += 1
        worst = max(worst, error)
    return [l[i][1] for l, i in zip(ladders, at)], worst


def sparse(meshes, chosen, most):
    """Basamaklar yetmezse: üçgen başına en az yüzeyi olan kopuk parçaları (vida, diş, pim) atarak most'un altına iner."""
    pieces = []
    for k, (m, faces) in enumerate(zip(meshes, chosen)):
        if not len(faces):
            continue
        label = joined(m.points, faces)
        p = m.points[faces]
        area = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1)
        for name in range(label.max() + 1):
            mine = label == name
            pieces.append((area[mine].sum() / mine.sum(), k, np.nonzero(mine)[0]))
    out, total = [np.ones(len(f), bool) for f in chosen], sum(map(len, chosen))
    for _, k, mine in sorted(pieces, key=lambda v: v[0]):
        if total <= most:
            break
        out[k][mine] = False
        total -= len(mine)
    return [f[keep] for f, keep in zip(chosen, out)]
