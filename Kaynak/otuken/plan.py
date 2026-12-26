"""ÖTÜKEN'in planı: 34 × 42 kare, kare 3 m. '#' yapı, '.' açık, ',' üstü kapalı geçit.
    python -X utf8 -I plan.py <plan.txt>
Üç yol: doğuda kapılı UZUN yol, ortada çift kapılı ORTA ve ona bağlı yüksek KISA yol, batıda TÜNEL.
Üç bölge orta çizgidedir (z = 0); güney yarısı kuzeyin aynadaki görüntüsüdür, iki takıma eşittir."""
import sys

COLS, ROWS = 34, 42
north = [["#"] * COLS for _ in range(ROWS // 2)]


def cut(r0, r1, c0, c1, kind="."):
    for r in range(r0, r1 + 1):
        for c in range(c0, c1 + 1): north[r][c] = kind


cut(1, 4, 12, 21)        # Üs
cut(2, 3, 3, 30)         # Üssün iki yanındaki sokak
cut(4, 7, 3, 5)          # Batı sokağı
cut(8, 15, 4, 5, ",")    # Tünel
cut(10, 11, 6, 13, ",")  # Alt tünel: tünelden ortaya
cut(16, 20, 2, 8)        # Batı meydanı (tünelin ağzı)
cut(20, 20, 9, 12, ",")  # Batı meydanından ortaya kapı
cut(5, 6, 14, 15, ",")   # Üsten ortaya geçit
cut(7, 11, 14, 19)       # Üst orta
cut(12, 13, 17, 18, ",") # Orta kapı
cut(14, 15, 16, 19)      # Orta kapının önü
cut(16, 20, 13, 20)      # Orta meydan
cut(8, 9, 20, 23)        # Üst ortadan kısa yola
cut(10, 16, 22, 23)      # Kısa yol (11-13 yüksek, 10 ve 14 basamak)
cut(15, 16, 24, 27)      # Kısa yolun doğu ucu
cut(4, 5, 28, 30)        # Doğu sokağı
cut(6, 7, 28, 29, ",")   # Uzun kapı
cut(8, 16, 28, 30)       # Uzun yol
cut(17, 20, 26, 31)      # Doğu meydanı
cut(20, 20, 21, 25)      # Orta meydandan doğu meydanına
plan = ["".join(r) for r in north]
open(sys.argv[1], "w", encoding="utf-8", newline="\n").write("\n".join(plan + plan[::-1]))
