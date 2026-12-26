"""
Oyunun indirme sayfasını kurar: sablon.html -> docs/index.html, sablon-404.html -> docs/404.html, Lisanslar.txt -> docs/.

    python -X utf8 Kaynak/site/kur.py                      yazılar
    python -X utf8 Kaynak/site/kur.py --resim C:/resimler  yazılar ve ekran görüntüleri

Görüntüleri yeniden çekmek için (Godot'nun _console.exe'siyle, hepsi aynı klasöre):
    --path . --resolution 1920x1080 --audio-driver Dummy -- --test=site --dil=gokturk --klasor=C:/resimler
    aynısı --test=gosterge ve --test=dmresim ile. Sahnelerin yerleri sahneler.json içindedir.

Silah, takım, harita, bölge ve oyun türü adları burada yazmaz: Kod/Names.cs, Kod/Words.cs ve Kod/Weapon.cs'ten okunur.
Oyunda bir ad değişince bu betiği yeniden çalıştırmak yeter. docs/index.html elle düzeltilmez, şablon düzeltilir.
Biçim docs/stil.css, sürüm bilgisi docs/sayfa.js içindedir; docs/surum.json'u paketleme betiği yazar.
"""
import argparse
import html
import re
import shutil
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
CODE = ROOT / "Kod"

DEPO = "https://github.com/tariktunc/kok-bori"
SITE = "https://tariktunc.github.io/kok-bori/"

# Sayfadaki ad: (--resim klasöründeki dosya, genişlik, açıklaması). Görüntü değişince açıklamasını da değiştir.
PICTURES = {
    "kapak": ("kapak.png", 1920, "Mavi giyimli iki asker, tahta sandıklı bir çöl meydanında nişan alıyor"),
    "tur-kapmaca": ("g06-alindi.png", 1280, "Oyuncunun gözünden bölge kapmaca: ekranın üstünde A bölgesinin alındığı yazıyor, yerde bölgeyi çeviren mavi halka var"),
    "tur-savas": ("tur-savas.png", 1280, "Oyuncunun gözünden takım savaşı: iki takım arkadaşıyla dar sokakta iki rakibe ateş ediliyor"),
    "tur-meydan": ("d3-oyun.png", 1280, "Oyuncunun gözünden herkesin tek başına olduğu tür: sokakta bir rakip, solda sıralama"),
    "silah-karabina": ("silah-karabina.png", 1600, "{Carbine} karabina, oyuncunun gözünden"),
    "silah-makineli": ("silah-makineli.png", 1600, "{Smg} hafif makineli, oyuncunun gözünden"),
    "silah-nisanci": ("silah-nisanci.png", 1600, "{Sniper} keskin nişancı tüfeği, oyuncunun gözünden"),
    "harita-1": ("harita-meydan.png", 1600, "Doğu meydanı: tahta sandıklar, palmiyeler, mavi panjurlu evler ve elektrik direkleri"),
    "harita-2": ("harita-kisa.png", 1280, "Basamaklarla çıkılan kısa yol; solda paslı dükkân kepengi, sağda mavi kapı"),
    "harita-3": ("harita-kapi.png", 1280, "Ortadaki çift kemerli kapı ve ardına kadar açık mavi tahta kanatları"),
    "harita-4": ("harita-tunel.png", 1280, "Ahşap dikmeli, lambalı tünel"),
    "harita-5": ("harita-sokak.png", 1280, "Asfalt uzun yol: tabelalı dükkânlar, direkler, sarı kaldırım taşları ve siperler"),
}
# Kapaktaki askerler görüntünün sağındadır: telefondaki dik kesitin ortası (0 sol, 1 sağ).
COVER_FOCUS = 0.68


def read(name):
    return (CODE / name).read_text(encoding="utf-8")


def lower(text):
    return text.replace("I", "ı").replace("İ", "i").lower()


def title(text):
    return " ".join(w[:1] + lower(w[1:]) for w in text.split())


def names():
    code = read("Names.cs")
    found = dict(re.findall(r'\b(\w+) = "([^"]+)"', code))
    zones = re.search(r"Zones = \[([^\]]+)\]", code)[1]
    return found, re.findall(r'"([^"]+)"', zones)


def weapons():
    shapes = read("WeaponShapes.cs")
    result = {}
    for block in read("Weapon.cs").split("new WeaponSpec\n")[1:]:
        value = lambda key: re.search(rf"\b{key} = ([^,]+),", block)[1].strip()
        kind = value("Kind").split(".")[-1]
        rate = [float(n) for n in re.findall(r"[\d.]+", value("FireInterval"))]
        points = re.search(rf"\b{kind} =\s*\[(.*?)\];", shapes, re.S)[1]
        result[kind] = {
            "hint": re.search(r'Hint = "([^"]+)"', block)[1],
            "magazine": value("MagazineSize"),
            "interval": rate[0] / rate[1] if len(rate) > 1 else rate[0],
            "reload": float(value("ReloadTime").rstrip("f")),
            "shape": " ".join(f"{x},{y}" for x, y in re.findall(r"new\(([\d.]+)f, ([\d.]+)f\)", points)),
        }
    return result


def number(value):
    return f"{value:.1f}".replace(".", ",").removesuffix(",0")


def build(docs):
    name, zones = names()
    words = dict(re.findall(r'\["([^"]+)"\] = "([^"]+)"', read("Words.cs")))
    guns = weapons()
    game, side = f'{name["First"]} {name["Second"]}', words["{0} TAKIM"]
    kinds = {"Carbine": "Karabina", "Smg": "Hafif makineli", "Sniper": "Keskin nişancı"}

    def gun(kind):
        g = guns[kind]
        speed = f"dakikada {round(60 / g['interval'])}" if g["interval"] < 0.5 else f"{number(g['interval'])} saniyede bir"
        rows = [("Şarjör", f"{g['magazine']} mermi"), ("Atış", speed), ("Doldurma", f"{number(g['reload'])} saniye")]
        return (
            f'<span class="sira" aria-hidden="true">{list(kinds).index(kind) + 1}</span><b>{name[kind]}</b><span class="cins">{kinds[kind]}</span>'
            f'<svg viewBox="0 0 100 41" aria-hidden="true"><polygon points="{g["shape"]}"/></svg>'
            f'<span class="ozellik">{words[g["hint"]]}</span>'
            + "".join(f'<span class="satir"><span>{k}</span> {v}</span>' for k, v in rows)
        )

    def fill(match):
        key, _, arg = match[1].partition(":")
        match key:
            case "oyun": return game
            case "harita": return name["Map"]
            case "Harita": return title(name["Map"])
            case "bolge": return title(zones[int(arg)])
            case "mavi-takim": return title(side.format(name["Blue"]))
            case "kirmizi-takim": return title(side.format(name["Red"]))
            case "alay": return lower(side.format("").strip())
            case "söz": return words[arg]
            case "küçük": return lower(words[arg])
            case "asil": return "" if words[arg] == arg else f'<p class="asil">{title(arg).split()[0]} {" ".join(lower(w) for w in arg.split()[1:])}'.rstrip() + "</p>"
            case "düğme": return f"<b>{words[arg]}</b>" + ("" if words[arg] == arg else f" ({lower(arg)})")
            case "silah": return gun(arg)
            case "alt": return html.escape(PICTURES[arg][2].format(**name))
            case "depo": return DEPO
            case "surumler": return DEPO + "/releases"
            case "site": return SITE
            case "kok": return "/" + SITE.split("/", 3)[3]
        raise KeyError(f"şablonda bilinmeyen ad: {match[0]}")

    docs.mkdir(parents=True, exist_ok=True)
    for source, target in [("sablon.html", "index.html"), ("sablon-404.html", "404.html")]:
        text = re.sub(r"\{\{([^}]+)\}\}", fill, (HERE / source).read_text(encoding="utf-8"))
        (docs / target).write_text(text, encoding="utf-8", newline="\n")
    shutil.copy(ROOT / "Lisanslar.txt", docs)
    (docs / ".nojekyll").touch()
    return game


def pictures(folder, docs, game):
    from PIL import Image, ImageDraw, ImageFont

    out = docs / "resim"
    out.mkdir(exist_ok=True)

    def save(image, name):
        image.save(out / f"{name}.jpg", quality=80, optimize=True, progressive=True)

    for name, (file, width, _) in PICTURES.items():
        found = next(iter(folder.rglob(file)), None)
        if found is None:
            print(f"{file} bulunamadı, {name}.jpg eskisi gibi kaldı")
            continue
        image = Image.open(found).convert("RGB")
        save(image.resize((width, round(image.height * width / image.width)), Image.LANCZOS), name)
        if name != "kapak":
            continue
        wide = round(image.height * 900 / 1100)
        left = min(max(0, round(image.width * COVER_FOCUS - wide / 2)), image.width - wide)
        save(image.crop((left, 0, left + wide, image.height)).resize((900, 1100), Image.LANCZOS), "kapak-dik")

        # Bağlantı paylaşılınca görünen kart
        card = image.resize((1200, 675), Image.LANCZOS).crop((0, 22, 1200, 652))
        shade = Image.linear_gradient("L").rotate(-90).resize((1200, 630)).point(lambda v: min(225, round(v * 1.25)))
        card.paste((20, 17, 12), mask=shade)
        pen, fonts = ImageDraw.Draw(card), ROOT / "Varliklar" / "yazi"
        pen.text((64, 292), game, "#f2f0ea", ImageFont.truetype(fonts / "BarlowCondensed-Bold.ttf", 168), anchor="lm")
        pen.text((70, 414), "Windows ve macOS için ücretsiz nişancı oyunu", "#e3cb9c", ImageFont.truetype(fonts / "BarlowCondensed-SemiBold.ttf", 44), anchor="lm")
        save(card, "og")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--resim", type=Path, help="ekran görüntülerinin klasörü (alt klasörlere de bakılır)")
    parser.add_argument("--docs", type=Path, default=ROOT / "docs")
    args = parser.parse_args()
    built = build(args.docs)
    if args.resim:
        pictures(args.resim, args.docs, built)
    missing = [p for p in [*PICTURES, "kapak-dik", "og"] if not (args.docs / "resim" / f"{p}.jpg").exists()]
    if missing:
        sys.exit("Eksik görüntü: " + ", ".join(missing))
    sys.stdout.write(f"Sayfa hazır: {args.docs}\n")
