"""Yüzeyin ortam gölgesini hesaplar ve dokuya yayar."""
import cv2
import numpy as np

from glb import unit
from ham import frames, spots, sprinkle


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
