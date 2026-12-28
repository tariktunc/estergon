"""Yetenek dengesinin hesabı: --test=yetenekdenge denemesinin yazdığı satırlardan karakter başına sayılar.

    python Test/denge.py olcum.csv [yeni.csv]        ikinci dosya verilirse önce ve sonra yan yana

pay: takımda bu karakterden bir fazla olmasının kazanma payı (%). Karışık kadrolu takım maçlarında, iki takımdaki sayı farkına en küçük kareler;
berabere yarım sayılır. d/ö: düşürme / ölüm. Botların huyu sonucu karakterden çok değiştirir (keskin 1,6, acemi 0,4), aynı tohum da her türde
aynı kadroyu ve huyları kurar: pay huyların farkıyla birlikte hesaplanır, "düz" sütunu d/ö'nün huydan arındırılmış hâlidir (huyunun ortalamasına
göre). ± işareti yüzde 95 aralığın yarısıdır; aynı kadrolu maçlar birlikte yeniden çekilerek bulunur.
"""
import collections, csv, sys
import numpy as np

SUTUN = "tur harita kadro mac boy sure mavi kirmizi id takim huy kim dusurme olum yardim bolge verdi aldi emilen iyi hayat e r t firlama dolu keski tokat takilma".split()
KIM = "Ceri Tolga Yaman Tunga Barlas Toygar Alpagut".split()
SAYI = [s for s in SUTUN if s not in ("tur", "kadro", "huy", "kim")]


def oku(yol):
    maclar = collections.OrderedDict()
    for satir in csv.reader(open(yol, encoding="utf-8"), delimiter=";"):
        s = dict(zip(SUTUN, satir))
        for k in SAYI: s[k] = float(s[k])
        maclar.setdefault((s["tur"], s["harita"], s["kadro"], s["boy"], s["mac"]), []).append(s)
    return list(maclar.values())


HUY = "Sharp Agile Sneaky Hunter Rookie Holder".split()


def paylar(maclar):
    def fark(m, sutun, deger): return sum(1 if s["takim"] == 0 else -1 for s in m if s[sutun] == deger)
    x = np.array([[fark(m, "kim", k) for k in KIM] + [fark(m, "huy", h) for h in HUY] for m in maclar], float)
    y = np.array([0.5 if m[0]["mavi"] == m[0]["kirmizi"] else float(m[0]["mavi"] > m[0]["kirmizi"]) for m in maclar]) - 0.5
    x = np.hstack([x, np.ones((len(x), 1))]) # Son sütun: mavi takımın yer üstünlüğü. Farkların toplamı sıfırdır, en küçük boylu çözüm ortalamaya göredir.
    b = np.linalg.lstsq(x, y, rcond=None)[0]
    b[:7] -= b[:7].mean()
    return 50 + 100 * np.append(b[:7], b[-1])


def oran(maclar, k):
    a = [s for m in maclar for s in m if s["kim"] == k]
    return sum(s["dusurme"] for s in a) / max(1, sum(s["olum"] for s in a))


def duz(maclar, k):
    huy = {h: [0, 0, 0] for h in HUY}
    for m in maclar:
        for s in m:
            t = huy[s["huy"]]
            t[0] += s["dusurme"]; t[1] += s["olum"]; t[2] += s["sure"]
    a = [s for m in maclar for s in m if s["kim"] == k]
    bekle = [sum(s["sure"] * huy[s["huy"]][i] / huy[s["huy"]][2] for s in a) for i in (0, 1)]
    return sum(s["dusurme"] for s in a) / max(1e-9, bekle[0]) / max(1e-9, sum(s["olum"] for s in a) / max(1e-9, bekle[1]))


def aralik(maclar, hesap, kere=200):
    zar = np.random.default_rng(1)
    if len(maclar) < 2: return 0
    kume = collections.defaultdict(list)
    for m in maclar: kume[m[0]["kadro"], m[0]["boy"], m[0]["mac"]].append(m)
    kume = list(kume.values())
    v = np.array([hesap([m for i in zar.integers(0, len(kume), len(kume)) for m in kume[i]]) for _ in range(kere)])
    return 1.96 * v.std(axis=0)


def tablo(ad, maclar):
    if not maclar: return
    takimli = [m for m in maclar if m[0]["tur"] != "deathmatch" and m[0]["kadro"] == "karisik"]
    print(f"\n{ad}: {len(maclar)} maç, ortalama {np.mean([m[0]['sure'] for m in maclar]):.0f} sn")
    p, pa = (paylar(takimli), aralik(takimli, paylar)) if len(takimli) > 20 else (None, None)
    if p is not None: print(f"  mavi takımın payı %{p[-1]:.1f} ±{pa[-1]:.1f}")
    print("  karakter   pay         d/ö   düz          asker-maç  E/dk  R/dk  T/dk  T arası  fırl/T  dolu%  iyi/dk  emilen/dk keski% tokat%")
    for i, k in enumerate(KIM):
        a = [s for m in maclar for s in m if s["kim"] == k]
        if not a: continue
        t = lambda n: sum(s[n] for s in a)
        dk = t("sure") / 60
        pay = f"{p[i]:5.1f} ±{pa[i]:3.1f}" if p is not None else "          "
        print(f"  {k:8} {pay}  {oran(maclar, k):.2f}  {duz(maclar, k):.2f} ±{aralik(maclar, lambda v: duz(v, k)):.2f}  {len(a):6}   {t('e')/dk:5.2f} {t('r')/dk:5.2f} {t('t')/dk:5.2f}  {t('sure')/max(1, t('t')):5.0f}  {t('firlama')/max(1, t('t')):5.2f}  {100*t('dolu')/t('hayat'):5.1f}  {t('iyi')/dk:5.1f}  {t('emilen')/dk:5.1f}   {100*t('keski')/max(1, t('dusurme')):5.1f}  {100*t('tokat')/max(1, t('dusurme')):5.1f}")
    hepsi = [s for m in maclar for s in m]
    d = sum(s["dusurme"] for s in hepsi)
    print(f"  bütün düşürmelerin %{100 * sum(s['keski'] for s in hepsi) / d:.1f}'i keskiyle, %{100 * sum(s['tokat'] for s in hepsi) / d:.1f}'i tokatla; takılma asker başına dakikada {sum(m[0]['takilma'] for m in maclar) / sum(s['sure'] for s in hepsi) * 60:.2f}")


def main():
    for yol in sys.argv[1:]:
        maclar = oku(yol)
        print(f"==== {yol}")
        karisik = [m for m in maclar if m[0]["kadro"] == "karisik"]
        tablo("karışık takımlar, takımlı türler", [m for m in karisik if m[0]["tur"] != "deathmatch"])
        tablo("karışık, Er Meydanı", [m for m in karisik if m[0]["tur"] == "deathmatch"])
        ayna = [m for m in maclar if m[0]["kadro"] == "ayna"]
        if ayna: tablo("ayna takımlar", ayna)
        print("\n  tür ve harita: pay (düz d/ö)")
        for tur in ("takim", "kapmaca", "deathmatch"):
            for h in (0, 1, 2):
                g = [m for m in karisik if m[0]["tur"] == tur and m[0]["harita"] == h]
                if len(g) < 21: continue
                p = paylar(g) if tur != "deathmatch" else None
                pa = aralik(g, paylar, 100) if p is not None else None
                print(f"  {tur:10} {h} ({len(g)} maç): " + "  ".join(f"{k[:3]} " + (f"{p[i]:.0f} " if p is not None else "") + f"({duz(g, k):.2f})" for i, k in enumerate(KIM)) + (f"   ±{np.mean(pa[:7]):.0f}" if p is not None else ""))


main()
