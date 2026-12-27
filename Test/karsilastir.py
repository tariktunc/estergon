"""Oyunun iki ya da daha çok sürümünü sırayla koşar, hız ölçümlerinin ortancalarını yan yana yazar.

    python Test/karsilastir.py eski=C:/bir/klasor yeni=.              (üç tur; hiz, yuk ve sayim)
    python Test/karsilastir.py eski=C:/bir/klasor yeni=. --tur 5 --deneme hiz

Klasörler derlenmiş ve dosyaları içe aktarılmış olmalı. İlk yazılan, farkın ölçüldüğü taraftır. Her turda sıra ters döner: bilgisayarın ısınması
ya da araya giren iş hep aynı sürüme denk gelmez. `hiz` ve `sayim` pencere açar, `yuk` penceresizdir. Eski sürümde olmayan ölçü boş kalır.
"""
import argparse, pathlib, re, statistics, subprocess, sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
MAC = sys.platform == "darwin"
GODOT = "Araclar/Godot_4.8/" + ("Godot_mono.app/Contents/MacOS/Godot" if MAC else "Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe")
SAYI = r"(-?[\d.,]+)"

# Deneme, ölçünün adı, günlükteki satırı, büyük olan iyi mi (None: yalnız bilgi)
OLCULER = [
    ("hiz", "ortalama FPS", rf"ortalama {SAYI} FPS", True),
    ("hiz", "en yavaş yerde FPS", rf"en yavaş yer {SAYI} FPS", True),
    ("hiz", "en yavaş %1 kare (ms)", rf"%1 kare {SAYI} ms", False),
    ("hiz", "ekran kartı (ms/kare)", rf"ekran kartı {SAYI} ms", False),
    ("hiz", "işlemcide bütün iş (ms/kare)", rf"bütün iş {SAYI} ms", False),
    ("yuk", "işlemcide (ms/kare)", rf"  hepsi: işlemcide {SAYI} ms", False),
    ("yuk", "kare ortancası (ms)", rf"  hepsi: .*?kare ortanca {SAYI} ms", False),
    ("yuk", "ayrılan bellek (KB/kare)", rf"  hepsi: .*?kare başına {SAYI} KB", False),
    ("sayim", "oyunun açılışı (ms)", rf"oyun {SAYI} ms'de açıldı", False),
    ("sayim", "ilk maçın açılışı (ms)", rf"karenin en uzunu \d+ ms, toplam {SAYI} ms", False),
    ("sayim", "ikinci maçın kurulması (ms)", rf"ikinci maçın kurulması {SAYI} ms", False),
    ("sayim", "maçta kurulan düğüm", rf"düğüm: maçta {SAYI},", False),
    ("sayim", "eldeki görünümde düğüm", rf"eldeki görünümde {SAYI} ", False),
    ("sayim", "bellek (MB)", rf"bellek: {SAYI} MB", False),
    ("sayim", "doku belleği (MB)", rf"doku {SAYI} MB", False),
    ("sayim", "ağ belleği (MB)", rf"ağ {SAYI} MB\)", False),
    ("sayim", "çizim çağrısı", rf"sabit sahne: {SAYI} çizim", False),
    ("sayim", "üçgen (bin)", rf"çağrısı, {SAYI} bin", False),
    ("sayim", "silah değişmeden kare (ms)", rf"önceki kareler ortanca {SAYI} ms", None),
    ("sayim", "silah değişince kare (ms)", rf"değişen kareler ortanca {SAYI} ms", False),
]


def kos(godot, klasor, deneme, kalite):
    pencere = ["--resolution", "1600x900", "--audio-driver", "Dummy"] if deneme != "yuk" else ["--headless", "--fixed-fps", "60"]
    ek = {"hiz": [f"--kalite={kalite}"], "yuk": ["--sure=12"]}.get(deneme, [])
    oyun = subprocess.Popen([str(godot), *pencere, "--path", str(klasor), "--", f"--test={deneme}", *ek], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
    try:
        return oyun.communicate(timeout=600)[0].decode("utf-8", "replace")
    except subprocess.TimeoutExpired: # Konsol, oyunu ayrı süreçte açar: yalnız kendi başlattığımız ağaç kapanır.
        oyun.kill() if MAC else subprocess.run(["taskkill", "/T", "/F", "/PID", str(oyun.pid)], capture_output=True)
        return ""


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("surum", nargs="+", help="ad=klasör")
    p.add_argument("--tur", type=int, default=3)
    p.add_argument("--deneme", nargs="+", default=["hiz", "yuk", "sayim"], choices=["hiz", "yuk", "sayim"])
    p.add_argument("--kalite", type=int, default=1)
    p.add_argument("--godot", help="motorun yolu; verilmezse üst klasörlerdeki Araclar içinde aranır")
    a = p.parse_args()
    surumler = {ad: pathlib.Path(klasor).resolve() for ad, klasor in (s.split("=", 1) for s in a.surum)}
    godot = a.godot or next((k / GODOT for k in ROOT.parents if (k / GODOT).exists()), None)
    if godot is None:
        sys.exit("Motor bulunamadı, --godot ile yolunu ver.")
    degerler = {}
    for tur in range(a.tur):
        for deneme in a.deneme:
            for ad in (list(surumler) if tur % 2 == 0 else list(surumler)[::-1]):
                yazi = kos(godot, surumler[ad], deneme, a.kalite)
                print(f"tur {tur + 1}, {deneme}, {ad}: {(re.findall(r'SONUÇ: .*', yazi) or ['bitmedi'])[-1].strip()}", flush=True)
                for sira, (hangi, _, desen, _) in enumerate(OLCULER):
                    if hangi == deneme and (m := re.search(desen, yazi)):
                        degerler.setdefault((sira, ad), []).append(float(m[1].replace(",", ".")))
    ilk = next(iter(surumler))
    print("\n" + "ortancalar".ljust(38) + "".join(ad.rjust(12) for ad in surumler) + "   fark (parantezde en az ve en çok)")
    for sira, (deneme, ad, _, iyi) in enumerate(OLCULER):
        bulunan = {s: degerler[sira, s] for s in surumler if (sira, s) in degerler}
        if not bulunan:
            continue
        orta = {s: statistics.median(v) for s, v in bulunan.items()}
        satir = f"{deneme}: {ad}".ljust(38) + "".join((f"{orta[s]:.4g}" if s in orta else "-").rjust(12) for s in surumler)
        for s in list(surumler)[1:]:
            if s in orta and orta.get(ilk):
                oran = orta[s] / orta[ilk] - 1
                yargi = "" if iyi is None or abs(oran) < 0.03 else " iyi" if (oran > 0) == iyi else " KÖTÜ"
                satir += f"   {s} %{oran * 100:+.0f}{yargi} ({min(bulunan[s]):.4g}-{max(bulunan[s]):.4g}; {ilk} {min(bulunan[ilk]):.4g}-{max(bulunan[ilk]):.4g})"
        print(satir)


if __name__ == "__main__":
    main()
