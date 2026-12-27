"""PARS'ın dipçik oluğunu kapatır: rayların arasına, üstlerinin biraz altına hafif bombeli bir kapak koyar. Oluk nişanda gözün hemen altında, içi boş bir kutu gibi görünüyordu.

    python Kaynak/silah/el/kapak.py

Varliklar/silah/makineli.glb yenilenir. Kapak gövde ağının ikinci yüzeyidir, gövdenin kaplamasını rayın dış yanından alır. İkinci kez yazmak bir şey bozmaz.
"""
import numpy as np

from sahne import OUT, Gun
from tak import Extra

TOP, DEEP, CROWN = 0.0202, 0.006, 0.0016  # Kapağın üstü, kalınlığı ve bombesi (metre, gövdenin uzayı); rayların üstü 0,0224
SPANS = (0.150, 0.262, -0.0184, 0.0033), (0.262, 0.357, -0.0149, -0.0002)  # Oluk arkada daralır: z başı, z sonu, sol ve sağ iç yüz
ROUND = 9  # Bombenin kesit noktası


def lid():
    """Nokta, normal, üçgen."""
    points, normals, faces = [], [], []

    def strip(rows, slopes):
        at = sum(map(len, points))
        wide = len(rows[0])
        points.extend(rows)
        normals.extend(slopes)
        for a in range(wide - 1):
            faces.extend([(at + a, at + wide + a, at + a + 1), (at + a + 1, at + wide + a, at + wide + a + 1)])

    for near, far, left, right in SPANS:
        across = np.linspace(-1, 1, ROUND)
        x = (left + right) / 2 + across * (right - left) / 2
        y = TOP - CROWN * across ** 2
        slope = np.stack([4 * CROWN * across / (right - left), np.ones(ROUND), np.zeros(ROUND)], 1)
        slope /= np.linalg.norm(slope, axis=1, keepdims=True)
        rows = [np.stack([x, y, np.full(ROUND, z)], 1) for z in (near, far)]
        strip(rows, [slope, slope])
        strip([rows[1], rows[1] - (0, DEEP, 0)], [np.tile((0.0, 0, 1), (ROUND, 1))] * 2)  # Arka ucu
    return np.concatenate(points), np.concatenate(normals), np.array(faces)


def skin(gun, body, points):
    """Kapağın kaplamadaki yeri: rayın düz dış yanındaki en büyük üçgenin yanına serilir."""
    p, uv, faces = gun.read(body["attributes"]["POSITION"]), gun.read(body["attributes"]["TEXCOORD_0"]), gun.read(body["indices"]).reshape(-1, 3).astype(int)
    a, b, c = p[faces[:, 0]], p[faces[:, 1]], p[faces[:, 2]]
    area = np.cross(b - a, c - a)
    side = (np.abs(area[:, 0]) > 0.98 * np.linalg.norm(area, axis=1)) & (p[faces][:, :, 2].min(1) > 0.26) & (p[faces][:, :, 1].min(1) > 0.002) & (p[faces][:, :, 1].max(1) < 0.0225)
    best = faces[np.argmax(np.where(side, np.abs(area[:, 0]), 0))]
    plane = np.linalg.solve(np.c_[p[best][:, 2], p[best][:, 1], np.ones(3)], uv[best])  # (z, y, 1) -> (u, v)
    x = points[:, 0]
    z = 0.29 + (points[:, 2] - 0.29) * 0.4  # Ray kısadır, kaplama taşmasın diye boyuna sıkışır.
    return np.c_[z, 0.012 + (x + 0.0075) * 0.6 - (TOP - points[:, 1]) * 0.3, np.ones(len(x))] @ plane


def main():
    path = OUT + "makineli.glb"
    gun, extra = Gun(path), None
    body = next(m for m in gun.info["meshes"] if m["name"] == "govde")["primitives"]
    del body[1:]
    points, normals, faces = lid()
    corners, extra = points[faces], Extra(gun)
    outward = (np.cross(corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0]) * normals[faces[:, 0]]).sum(1) > 0
    faces[~outward] = faces[~outward][:, ::-1]
    uv = skin(gun, body[0], points)
    print("kaplamada", uv.min(0).round(3), uv.max(0).round(3))
    body.append({"attributes": {"POSITION": extra.add(points, "VEC3", True), "NORMAL": extra.add(normals, "VEC3"), "TEXCOORD_0": extra.add(uv, "VEC2")},
                 "indices": extra.add(faces.reshape(-1), "SCALAR", kind=np.uint32), "material": body[0]["material"]})
    extra.save(path)


if __name__ == "__main__":
    main()
