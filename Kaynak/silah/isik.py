"""Dokusuz modeli dokulu görünür yapar: ağı düzleme açar, kenarlarını yumuşatıp hafif parlatır, ince yüzey dokusu ve ortam gölgesi pişirir."""
import cv2
import numpy as np

from glb import Mesh, unit
from ham import frames, joined, spots, sprinkle


def unwrap(mesh):
    """Yüzeyi baktığı ana yöne göre (altı yön) düz parçalara ayırıp düzleme açar; doku birimi metredir."""
    p = mesh.points[mesh.faces]
    normal = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
    axis = np.abs(normal).argmax(1)
    way = axis * 2 + (normal[np.arange(len(axis)), axis] > 0)
    chart = np.zeros(len(way), int)
    for k in np.unique(way):
        mine = np.nonzero(way == k)[0]
        chart[mine] = chart.max() + 1 + joined(mesh.points, mesh.faces[mine])
    pairs, index = np.unique(np.stack([mesh.faces.reshape(-1), np.repeat(chart, 3)], 1), axis=0, return_inverse=True)
    old, axis_of = pairs[:, 0], np.zeros(chart.max() + 1, int)
    axis_of[chart] = axis
    side = axis_of[pairs[:, 1]]
    points = mesh.points[old]
    row = np.arange(len(old))
    uv = np.stack([points[row, np.where(side == 2, 0, 2)], points[row, np.where(side == 1, 0, 1)]], -1) + pairs[:, 1:] * 10
    out = Mesh(points, mesh.normals[old], uv, index.reshape(-1, 3))
    out.flat = True
    return out


def shade(meshes, step=0.0016, views=128):
    """Yüzeydeki noktaların gökyüzüne açıklığı (0-1): [(üçgen, pay, açıklık)]."""
    found = [sprinkle(m, step) for m in meshes]
    points = np.concatenate([spots(m, *f) for m, f in zip(meshes, found)]).astype(np.float32)
    normals = np.concatenate([unit(np.einsum("ni,nij->nj", s, m.normals[m.faces[f]])) for m, (f, s) in zip(meshes, found)]).astype(np.float32)
    lit, total = np.zeros(len(points), np.float32), np.full(len(points), 1e-6, np.float32)
    size = step * 1.4
    for frame in frames(views).astype(np.float32):
        toward = normals @ frame[2]
        flat = points @ frame.T
        cell = np.floor((flat[:, :2] - flat[:, :2].min(0)) / size).astype(np.int64)
        key = cell[:, 1] * (cell[:, 0].max() + 1) + cell[:, 0]
        depth = np.full(key.max() + 1, -np.inf, np.float32)
        np.maximum.at(depth, key, flat[:, 2])
        up = toward > 0.25
        slope = np.sqrt(1 - toward[up].clip(0, 1) ** 2) / toward[up]
        total[up] += toward[up]
        lit[up] += toward[up] * (flat[up, 2] > depth[key[up]] - size * (1.3 + slope))
    return [(f, s, v) for (f, s), v in zip(found, np.split(lit / total, np.cumsum([len(f) for f, _ in found])[:-1]))]


def spread(meshes, uvs, shades, size):
    """Noktaların açıklığını dokuya yayar."""
    total, count = np.zeros(size * size, np.float32), np.zeros(size * size, np.float32)
    for m, uv, (face, share, value) in zip(meshes, uvs, shades):
        x, y = (np.einsum("ni,nij->nj", share, uv[m.faces[face]]) * size).astype(int).clip(0, size - 1).T
        total += np.bincount(y * size + x, value, size * size).astype(np.float32)
        count += np.bincount(y * size + x, minlength=size * size).astype(np.float32)
    total, count = total.reshape(size, size), count.reshape(size, size)
    for wide in (1, 2, 4, 8):  # Noktasız kalan yer en yakın çevresinden dolar.
        gap = count < 0.05
        if not gap.any():
            break
        more, weight = cv2.GaussianBlur(total, (0, 0), wide), cv2.GaussianBlur(count, (0, 0), wide)
        total, count = np.where(gap, more, total), np.where(gap, weight, count)
    return cv2.GaussianBlur(np.where(count > 1e-4, total / count.clip(1e-4), 1), (0, 0), 1)


def polish(meshes, uvs, color, orm, bump):
    """Dokusuz parçalara pah, hafif kenar parlaması ve ince yüzey dokusu verir. Resimler yerinde değişir; renk doğrusaldır."""
    size = len(color)
    random = np.random.default_rng(4)
    grain = cv2.GaussianBlur(random.standard_normal((size, size)).astype(np.float32), (0, 0), 0.8)
    cloud = cv2.GaussianBlur(random.standard_normal((size, size)).astype(np.float32), (0, 0), 24)
    grain, cloud = grain / grain.std(), cloud / cloud.std()
    mask, glint, tilt, weight = (np.zeros((size, size) + s, np.float32) for s in ((), (), (3,), ()))
    for m, uv in zip(meshes, uvs):
        if not m.flat:
            continue
        q = (uv[m.faces] * size)
        for corner in q.round().astype(np.int32):
            cv2.fillConvexPoly(mask, corner, 1.0)
            cv2.polylines(mask, [corner], True, 1.0, 3)
        p = m.points[m.faces]
        normal = unit(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]))
        middle = p.mean(1)
        a, b, c, d = q[:, 1, 0] - q[:, 0, 0], q[:, 1, 1] - q[:, 0, 1], q[:, 2, 0] - q[:, 0, 0], q[:, 2, 1] - q[:, 0, 1]
        det = np.where(np.abs(a * d - b * c) < 1e-9, 1e-9, a * d - b * c)[:, None]
        e, f = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]
        right, down = unit((e * d[:, None] - f * b[:, None]) / det), unit((f * a[:, None] - e * c[:, None]) / det)
        spot = np.unique((m.points * 2e4).round().astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)[m.faces]
        edges = np.sort(np.stack([spot, np.roll(spot, -1, 1)], -1).reshape(-1, 2), 1)
        order = np.lexsort((edges[:, 1], edges[:, 0]))
        same = (edges[order[1:]] == edges[order[:-1]]).all(1)
        for i, j in zip(order[:-1][same], order[1:][same]):
            one, two = i // 3, j // 3
            if normal[one] @ normal[two] > 0.93 or (middle[two] - middle[one]) @ normal[one] > 0:
                continue
            between = unit(normal[one] + normal[two])
            for face, k in ((one, i % 3), (two, j % 3)):
                line = [tuple(int(v) for v in (q[face, n] * 16).round()) for n in (k, (k + 1) % 3)]
                lean = np.array([between @ right[face], -(between @ down[face]), between @ normal[face]])
                cv2.line(tilt, *line, lean.tolist(), 3, cv2.LINE_8, 4)
                cv2.line(weight, *line, 1.0, 3, cv2.LINE_8, 4)
                cv2.line(glint, *line, 1.0, 1, cv2.LINE_8, 4)
    soft = cv2.GaussianBlur(weight, (0, 0), 1.0)[..., None]
    fresh = bump * (1 - soft) + cv2.GaussianBlur(tilt, (0, 0), 1.0)
    fresh[..., :2] += np.stack([grain, np.roll(grain, 7, 0)], -1) * 0.018
    bump[:] = np.where(mask[..., None] > 0, unit(fresh), bump)
    glint = cv2.GaussianBlur(glint, (0, 0), 0.9)
    color *= 1 + mask[..., None] * (0.025 * grain + 0.035 * cloud + 0.5 * glint)[..., None]
    orm[..., 1] += mask * (0.02 * grain + 0.02 * cloud - 0.10 * glint)
