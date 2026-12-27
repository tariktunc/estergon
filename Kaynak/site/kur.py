"""
Oyunun indirme sayfasını kurar: sablon.html -> docs/index.html, sablon-404.html -> docs/404.html, Lisanslar.txt -> docs/.

    python -X utf8 Kaynak/site/kur.py                      yazılar
    python -X utf8 Kaynak/site/kur.py --resim C:/resimler  yazılar ve ekran görüntüleri

Görüntüleri yeniden çekmek için (Godot'nun _console.exe'siyle, hepsi aynı klasöre; harita sırası Kod/Maps.cs'te):
    --path . --resolution 1920x1080 --audio-driver Dummy -- --test=site --harita=0 --sahne=kapak,harita-bozkir,... --klasor=C:/resimler
    aynısı --test=gosterge ve --test=dmresim ile. Sahnelerin yerleri sahneler.json içindedir; her sahne kendi haritasında çekilir.

Görüntüsü henüz olmayan yerde sayfa boş bir çerçeve gösterir; görüntü docs/resim'e girince betik yeniden çalıştırılır.
Eksik görüntü kaldıkça betik hata ile biter: sayfa o hâliyle yayımlanmaz.

Silah, bölge ve oyun türü adları burada yazmaz: Kod/ içindeki Names, Words, Weapon ve HeavyGuns dosyalarından okunur.
Oyunda bir ad değişince bu betiği yeniden çalıştırmak yeter. docs/index.html elle düzeltilmez, şablon düzeltilir.
Biçim docs/stil.css, sürüm bilgisi docs/sayfa.js içindedir; docs/surum.json'u paketleme betiği yazar.
"""
import argparse
import html
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
CODE = ROOT / "Kod"

DEPO = "https://github.com/tariktunc/estergon"
SITE = "https://tariktunc.github.io/estergon/"

# Sayfadaki ad: (--resim klasöründeki dosya, genişlik, açıklaması). Hepsi 16:9. Görüntü değişince açıklamasını da değiştir.
PICTURES = {
    "kapak": ("kapak.png", 1920, "{Bozkir} haritasında lacivert giyimli iki asker, beyaz ve yuvarlak köşeli yapıların önünde: biri nişan alıyor, öteki yolda ilerliyor"),
    "harita-bozkir": ("harita-bozkir.png", 1600, "{Bozkir}: kum renkli ve beyaz, yuvarlak köşeli yapılar arasından geçen orta yol"),
    "harita-bozkir-2": ("harita-bozkir-2.png", 1280, "{Bozkir}: duvarında A harfi yazan beyaz teras ve ortasındaki siper"),
    "harita-marmara": ("harita-marmara.png", 1600, "{Marmara}: beyaz mahallenin ortasındaki geniş meydan ve kıvrımlı siper"),
    "harita-marmara-2": ("harita-marmara-2.png", 1280, "{Marmara}: deniz kıyısındaki A bölgesi, arkada deniz"),
    "tur-kapmaca": ("g06-alindi.png", 1280, "Oyuncunun gözünden bölge kapmaca: ekranın üstünde A bölgesinin alındığı yazıyor, yerde bölgeyi çeviren mavi halka var"),
    "tur-savas": ("tur-savas.png", 1280, "Oyuncunun gözünden takım savaşı: iki takım arkadaşıyla yolda iki rakibe ateş ediliyor"),
    "tur-meydan": ("d3-oyun.png", 1280, "Oyuncunun gözünden herkesin tek başına olduğu tür: yolda bir rakip, solda sıralama"),
    "silah-karabina": ("silah-karabina.png", 1600, "{Carbine} karabina, oyuncunun gözünden"),
    "silah-makineli": ("silah-makineli.png", 1600, "{Smg} hafif makineli, oyuncunun gözünden"),
    "silah-nisanci": ("silah-nisanci.png", 1600, "{Sniper} keskin nişancı tüfeği, oyuncunun gözünden"),
    "silah-tufek": ("silah-tufek.png", 1600, "{Rifle} tüfek, oyuncunun gözünden"),
    "silah-pompali": ("silah-pompali.png", 1600, "{Shotgun} pompalı tüfek, oyuncunun gözünden"),
    "silah-agir": ("silah-agir.png", 1600, "{Lmg} makineli tüfek, oyuncunun gözünden"),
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
    return {"Bozkir": "BOZKIR", "Marmara": "MARMARA"} | found


def weapons():
    """Bıçak dışındaki silahların adı, sayıları ve yandan silueti; ağır üçü HeavyGuns.cs ile HeavyShapes.cs'tedir."""
    shapes = read("WeaponShapes.cs") + read("HeavyShapes.cs")
    result = {}
    for kind, block in re.findall(r"Kind = WeaponKind\.(\w+), (Name = Names\..*?)\n\s*\}", read("Weapon.cs") + read("HeavyGuns.cs"), re.S):
        value = lambda key: re.search(rf"\b{key} = ([^,]+),", block)[1].strip()
        rate = [float(n) for n in re.findall(r"[\d.]+", value("FireInterval"))]
        points = re.search(rf"\b{kind} =\s*\[(.*?)\];", shapes, re.S)
        hint, shell = re.search(r'Hint = "([^"]+)"', block), re.search(r"ShellTime = ([\d.]+)f", block)
        result[kind] = {
            "hint": hint and hint[1],
            "magazine": value("MagazineSize"),
            "interval": rate[0] / rate[1] if len(rate) > 1 else rate[0],
            "reload": float(value("ReloadTime").rstrip("f")),
            "shell": shell and float(shell[1]),
            "shape": " ".join(f"{x},{y}" for x, y in re.findall(r"new\(([\d.]+)f, ([\d.]+)f\)", points[1])) if points else "",
        }
    return result


def number(value):
    return f"{value:.1f}".replace(".", ",").removesuffix(",0")


def build(docs):
    name = names()
    words = dict(re.findall(r'\["([^"]+)"\] = "([^"]+)"', read("Words.cs")))
    guns = weapons()
    game = name["Game"]
    kinds = {"Carbine": "Karabina", "Smg": "Hafif makineli", "Sniper": "Keskin nişancı", "Rifle": "Tüfek", "Shotgun": "Pompalı", "Lmg": "Makineli tüfek"}

    def gun(kind):
        g = guns[kind]
        speed = f"dakikada {round(60 / g['interval'])}" if g["interval"] < 0.5 else f"{number(g['interval'])} saniyede bir"
        load = f"fişek başına {number(g['shell'])} saniye" if g["shell"] else f"{number(g['reload'])} saniye"
        rows = [("Şarjör", f"{g['magazine']} mermi"), ("Atış", speed), ("Doldurma", load)]
        return (
            f'<span class="silah-ad"><b>{name[kind]}</b> {kinds[kind]}</span>'
            f'<svg viewBox="0 0 100 41" aria-hidden="true"><polygon points="{g["shape"]}"/></svg>'
            f'<span class="ozellik">{words[g["hint"]]}</span>'
            + "".join(f'<span class="satir"><span>{k}</span> {v}</span>' for k, v in rows)
        )

    def alt(picture):
        return html.escape(PICTURES[picture][2].format(**name))

    def image(picture, style):
        width = PICTURES[picture][1]
        style = f' class="{style}"' if style else ""
        if not (docs / "resim" / f"{picture}.jpg").exists():
            return f'<span{style} data-bekleyen="{picture}">Görüntü hazırlanıyor</span>'
        return f'<img{style} src="resim/{picture}.jpg" width="{width}" height="{width * 9 // 16}" loading="lazy" alt="{alt(picture)}">'

    def fill(match):
        key, _, arg = match[1].partition(":")
        match key:
            case "oyun": return game
            case "ad": return name[arg]
            case "söz": return words[arg]
            case "küçük": return lower(words[arg])
            case "oyunda": return "" if words[arg] == arg else f'<p class="oyunda">Oyundaki adı: {title(words[arg])}</p>'
            case "düğme": return f"<b>{words[arg]}</b>" + ("" if words[arg] == arg else f" ({lower(arg)})")
            case "silah": return gun(arg)
            case "resim": return image(*(arg + "::").split(":")[:2])
            case "alt": return alt(arg)
            case "depo": return DEPO
            case "surumler": return DEPO + "/releases"
            case "site": return SITE
            case "kok": return "/" + SITE.split("/", 3)[3]
        raise KeyError(f"şablonda bilinmeyen ad: {match[0]}")

    docs.mkdir(parents=True, exist_ok=True)
    for source, target in [("sablon.html", "index.html"), ("sablon-404.html", "404.html")]:
        text = re.sub(r"\{\{([^}]+)\}\}", fill, (HERE / source).read_text(encoding="utf-8"))
        (docs / target).write_text(text, encoding="utf-8", newline="\n")
    (docs / "Lisanslar.txt").write_bytes((ROOT / "Lisanslar.txt").read_bytes())
    (docs / ".nojekyll").touch()


def pictures(folder, docs, game):
    from PIL import Image, ImageDraw, ImageFont

    out = docs / "resim"
    out.mkdir(parents=True, exist_ok=True)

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
        card.paste((18, 34, 50), mask=shade)
        pen, fonts = ImageDraw.Draw(card), ROOT / "Varliklar" / "yazi"
        pen.text((64, 292), game, "#ffffff", ImageFont.truetype(fonts / "BarlowCondensed-Bold.ttf", 168), anchor="lm")
        pen.text((70, 414), "Windows ve macOS için ücretsiz nişancı oyunu", "#cfe3f2", ImageFont.truetype(fonts / "BarlowCondensed-SemiBold.ttf", 44), anchor="lm")
        save(card, "og")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--resim", type=Path, help="ekran görüntülerinin klasörü (alt klasörlere de bakılır)")
    parser.add_argument("--docs", type=Path, default=ROOT / "docs")
    args = parser.parse_args()
    if args.resim:
        pictures(args.resim, args.docs, names()["Game"])
    build(args.docs)
    missing = [p for p in [*PICTURES, "kapak-dik", "og"] if not (args.docs / "resim" / f"{p}.jpg").exists()]
    if missing:
        sys.exit("Eksik görüntü: " + ", ".join(missing))
    sys.stdout.write(f"Sayfa hazır: {args.docs}\n")
