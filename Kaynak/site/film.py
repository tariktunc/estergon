"""
Sayfanın filmlerini ve onların ilk karelerini hazırlar: oyundan çekilen kareler -> docs/film/*.mp4 ve *.jpg. Sonunda sayfayı da kurar (kur.py).

    python -X utf8 Kaynak/site/film.py C:/kareler                        klasördeki karelerden bütün filmler
    python -X utf8 Kaynak/site/film.py C:/kareler --cek                  önce bütün sahneleri oyundan çeker
    python -X utf8 Kaynak/site/film.py C:/kareler --cek --yalniz goz     yalnız oyuncunun gözünden olanlar: silahlar ve maç
    python -X utf8 Kaynak/site/film.py C:/kareler --yalniz kapak,mac     yalnız bu filmler

Hangi filmin hangi sahnelerden ve saniyelerden kesildiği aşağıdaki FILMS çizelgesindedir. Sahneler filmler.json'dadır, onları Kod/TrailerTests.cs çeker;
"canli" sahneler gerçek bot maçıdır, her çekimde başka bir şey olur. Maç filminin en hareketli yeri olay.txt'ten kendiliğinden bulunur.
Silah ya da el modeli değişince "--cek --yalniz goz" yeter. Birden çok kare klasörü verilebilir; sahne hangisinde önce bulunursa oradan alınır, --cek ilkine yazar.
"""
import argparse
import json
import shutil
import subprocess
import sys
from pathlib import Path

import kur

SCENES = json.loads((kur.HERE / "filmler.json").read_text(encoding="utf-8"))
SCENES = {name: SCENES.get(scene.get("gibi"), {}) | scene for name, scene in SCENES.items()}
GODOT = kur.ROOT.parent / "Araclar/Godot_4.8/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe"
RATE = 60  # çekim hızı

# Film: genişlik, hız, kalite (crf: küçüldükçe hem kalite hem boyut artar), kesitler ve açıklaması.
# Kesit: sahne, başı ve sonu (saniye). Sonraki sayı, telefondaki dik kesitin ortasıdır (0 sol, 1 sağ); iki sayıysa kesit boyunca birinden ötekine kayar.
# Dik kesiti olan film telefonda dik gösterilir. Baş yerine "enhareketli" yazılırsa yanındaki süre kadar en hareketli yer bulunur; sahneler "|" ile sıralanır.
FILMS = {
    "kapak": (1920, 30, 28, [
        ("b-ekip", 0.9, 3.0, .50),
        ("m-sahil", 1.8, 4.5, .60),
        ("b-bolge-kapak", 0.3, 2.5, .33),
        ("m-kiyi", 0.8, 2.6, .5),
        ("b-panel", 3.4, 5.9, .22),
        ("b-cephe-kapak", 0.3, 2.2, .42),
    ], "{Bozkir} haritasında lacivert giyimli üç asker silahları doğrulmuş, güneşli yolda yan yana ilerliyor"),
    "bozkir": (1920, 30, 26, [
        ("b-panel", 0.2, 3.2, .2),
        ("b-avlu", 1.2, 3.9, (.42, .52)),
        ("b-dogu", 0.2, 3.4, .52),
    ], "{Bozkir}: kum tepelerinin önünde güneş panelleri, rüzgâr türbinleri ve kum renkli yerleşke"),
    "marmara": (1920, 30, 27, [
        ("m-sahil", 4.0, 6.9, .62),
        ("m-meydan", 0.5, 3.4, .32),
        ("m-deniz", 0.6, 3.6, (.42, .5)),
    ], "{Marmara}: rıhtımda bağlı teknelerin arkasında beyaz mahalle ve A bölgesi"),
    "toros": (1920, 30, 27, [
        ("t-peron", 0.5, 3.5, .5),
        ("t-carsi", 0.5, 3.5, .5),
        ("t-genel", 0.8, 3.8, (.45, .5)),
    ], "{Toros}: beyaz hızlı trenin yanındaki peron, arkada karlı dağlar"),
    "tur-kapmaca": (1280, 30, 26, [("b-bolge", 0.4, 5.4)], "A bölgesinde mavi bayrağın ve yerdeki mavi halkanın çevresinde iki takım çatışıyor"),
    "tur-savas": (1280, 30, 26, [("b-cephe", 0.0, 4.9)], "Yolun başında iki mavi asker, karşıdaki üç kırmızı askere ateş ediyor"),
    "tur-meydan": (1280, 30, 26, [("m-tek", 0.2, 4.9)], "Meydanda bir oyuncu, çevresinde ona ateş eden rakipler"),
    "mac": (1600, 60, 30, [
        ("b-mac1|b-mac2", "enhareketli", 6),
        ("m-mac1|m-mac2", "enhareketli", 6),
    ], "Oyuncunun gözünden maç: elinde silah, ekranda küçük harita, skor ve mermi sayısı"),
    "son": (1920, 30, 28, [("b-genel", 0, 7, (.5, .5))], "{Bozkir} yerleşkesi havadan: beyaz çatılar, güneş panelleri ve çevresindeki kum"),
    "silah-karabina": (1280, 60, 28, [("s-karabina", 0, 6.2)], "{Carbine} karabina, oyuncunun gözünden"),
    "silah-makineli": (1280, 60, 28, [("s-makineli", 0, 6.2)], "{Smg} hafif makineli, oyuncunun gözünden"),
    "silah-nisanci": (1280, 60, 28, [("s-nisanci", 0, 7.4)], "{Sniper} keskin nişancı tüfeği, oyuncunun gözünden"),
    "silah-tufek": (1280, 60, 28, [("s-tufek", 0, 6.4)], "{Rifle} tüfek, oyuncunun gözünden"),
    "silah-pompali": (1280, 60, 28, [("s-pompali", 0, 7)], "{Shotgun} pompalı tüfek, oyuncunun gözünden"),
    "silah-agir": (1280, 60, 28, [("s-agir", 0, 6)], "{Lmg} makineli tüfek, oyuncunun gözünden"),
}
PHONE, TALL = (720, 1280), "(max-aspect-ratio: 4/5)"  # dik kesit ve gösterildiği ekranlar
MAPS = {"b-": 0, "m-": 1, "t-": 2}  # sahne adının başı -> --harita (Kod/Maps.cs'teki sıra); başka adlar ilk haritadadır


def tall(name):
    """Telefonda dik gösterilen film mi?"""
    return all(len(cut) > 3 for cut in FILMS[name][3])


def scenes(name):
    return [scene for cut in FILMS[name][3] for scene in cut[0].split("|")]


def first_person(name):
    return all("kamera" not in SCENES[scene] for scene in scenes(name))


def capture(folder, wanted, godot=GODOT):
    """Sahneleri oyundan çeker. Göstergesiz olanlar büyük çekilip küçültülür: kenarlar daha temiz çıkar."""
    if not Path(godot).exists():
        sys.exit(f"Godot bulunamadı: {godot} (yeri --godot ile verilir)")
    groups = {}
    for scene in wanted:
        groups.setdefault((MAPS.get(scene[:2], 0), "gosterge" in SCENES[scene]), []).append(scene)
    for (place, hud), names in groups.items():
        for scene in names:
            shutil.rmtree(folder / scene, ignore_errors=True)
        print("çekiliyor:", ", ".join(names), flush=True)
        answer = subprocess.run([godot, "--path", kur.ROOT, "--resolution", "1920x1080" if hud else "2560x1440", "--audio-driver", "Dummy", "--fixed-fps", str(RATE), "--",
                                 "--test=tanitim", f"--harita={place}", "--kalite=2", f"--film={','.join(names)}", f"--klasor={folder.as_posix()}"],
                                capture_output=True, text=True, encoding="utf-8", errors="replace")
        if answer.returncode or "SONUÇ: TAMAM" not in answer.stdout:
            sys.exit(f"Çekim bitmedi:\n{answer.stdout[-3000:]}\n{answer.stderr[-1000:]}")


def busiest(folders, length):
    """En çok vurulan, oyuncunun hep görebildiği yer: (klasör, ilk kare). Vuruş yoksa en çok ateş edilen yer."""
    best = (-1, folders[0], 0)
    count = round(length * RATE)
    for folder in folders:
        if not (folder / "olay.txt").exists():
            continue
        events = [tuple(map(int, line.split())) for line in (folder / "olay.txt").read_text().split("\n") if line]
        for start in range(0, len(events) - count, 6):
            part = events[start:start + count]
            if not all(sees for sees, _, _ in part):
                continue
            # Son vuruştan sonra en az yarım saniye kalsın, ilkinden önce de.
            inner = part[RATE // 2:-RATE // 2]
            kills = inner[-1][1] - inner[0][1]
            shots = sum(max(0, a[2] - b[2]) for a, b in zip(part, part[1:]))
            best = max(best, (kills * 100 + min(shots, 60), folder, start), key=lambda found: found[0])
    return best[1:]


def pieces(name, roots):
    """Filmin kesitleri: (klasör, ilk kare, kare sayısı, dik kesitin ortası)."""
    result = []
    for scene, start, end, *focus in FILMS[name][3]:
        folders = [next((root / one for root in roots if any((root / one).glob("00000.jpg"))), None) for one in scene.split("|")]
        folders = [folder for folder in folders if folder]
        if not folders:
            return None
        if start == "enhareketli":
            folder, first = busiest(folders, end)
            count = round(end * RATE)
        else:
            folder, first, count = folders[0], round(start * RATE), round((end - start) * RATE)
        result.append((folder, first, min(count, len(list(folder.glob("*.jpg"))) - first), focus[0] if focus else .5))
    return result


def encode(cuts, target, width, height, rate, quality):
    from PIL import Image

    inputs, chains = [], []
    for i, (folder, first, count, focus) in enumerate(cuts):
        inputs += ["-framerate", str(RATE), "-start_number", str(first), "-t", f"{count / RATE:.4f}", "-i", str(folder / "%05d.jpg")]
        a, b = focus if isinstance(focus, tuple) else (focus, focus)
        across = f"(iw*({a}+({b}-({a}))*t/{count / RATE:.4f})-ow/2)"
        crop = f"crop='min(iw,ih*{width}/{height})':ih:'max(0,min(iw-ow,{across}))':0," if height > width else ""
        chains.append(f"[{i}]{crop}scale={width}:{height}:flags=lanczos:in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,setsar=1,format=yuv420p,setpts=PTS-STARTPTS[k{i}]")
    chains.append("".join(f"[k{i}]" for i in range(len(cuts))) + f"concat=n={len(cuts)},fps={rate}[son]")
    subprocess.run(["ffmpeg", "-v", "error", "-y", *inputs, "-filter_complex", ";".join(chains), "-map", "[son]", "-an", "-map_metadata", "-1", "-fflags", "+bitexact",
                    "-c:v", "libx264", "-preset", "veryslow", "-profile:v", "high", "-crf", str(quality), "-g", str(rate * 4), "-flags:v", "+bitexact",
                    "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv", "-movflags", "+faststart", str(target)], check=True)

    # Filmden önce ve film oynatılmayınca görünen kare: filmin ilk karesi.
    folder, first, _, focus = cuts[0]
    image = Image.open(folder / f"{first:05d}.jpg").convert("RGB")
    if height > width:
        part = image.height * width / height
        left = min(max(0, image.width * (focus[0] if isinstance(focus, tuple) else focus) - part / 2), image.width - part)
        image = image.crop((round(left), 0, round(left + part), image.height))
    image.resize((width, height), Image.LANCZOS).save(target.with_suffix(".jpg"), quality=80, optimize=True, progressive=True)
    print(f"{target.name:22} {sum(c[2] for c in cuts) / RATE:5.1f} sn  {target.stat().st_size / 1048576:5.2f} MB   ilk kare {target.with_suffix('.jpg').stat().st_size // 1024} KB", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("kareler", type=Path, nargs="+", help="kare klasörleri: <klasör>/<sahne>/00000.jpg")
    parser.add_argument("--cek", action="store_true", help="sahneleri önce oyundan çek")
    parser.add_argument("--godot", type=Path, default=GODOT, help="Godot'nun _console.exe'si")
    parser.add_argument("--yalniz", help="film adları, ya da goz: oyuncunun gözünden olan bütün filmler")
    parser.add_argument("--docs", type=Path, default=kur.ROOT / "docs")
    args = parser.parse_args()

    chosen = [n for part in (args.yalniz or ",".join(FILMS)).split(",") for n in ([f for f in FILMS if first_person(f)] if part == "goz" else [part])]
    if unknown := [n for n in chosen if n not in FILMS]:
        sys.exit("Böyle bir film yok: " + ", ".join(unknown))
    if args.cek:
        capture(args.kareler[0].resolve(), dict.fromkeys([s for n in chosen for s in scenes(n)] + ([] if args.yalniz else list(kur.PLANS.values()))), args.godot)

    out = args.docs / "film"
    out.mkdir(parents=True, exist_ok=True)
    for name in chosen:
        width, rate, quality, _, _ = FILMS[name]
        cuts = pieces(name, args.kareler)
        if cuts is None:
            print(f"{name}: kareler bulunamadı, film eskisi gibi kaldı")
            continue
        encode(cuts, out / f"{name}.mp4", width, width * 9 // 16, rate, quality)
        if tall(name):
            encode(cuts, out / f"{name}-dik.mp4", *PHONE, rate, quality + 1)
    kur.main(["--docs", str(args.docs), "--resim", *map(str, args.kareler)])
