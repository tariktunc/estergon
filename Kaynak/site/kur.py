"""
Oyunun tanıtım ve indirme sayfasını kurar: sablon.html -> docs/index.html, sablon-surumler.html -> docs/surum-notlari.html,
sablon-404.html -> docs/404.html, Lisanslar.txt -> docs/.

    python -X utf8 Kaynak/site/kur.py                      yazılar
    python -X utf8 Kaynak/site/kur.py --resim C:/kareler   yazılar, harita planları ve paylaşım kartı

Filmleri ve ilk karelerini film.py hazırlar (docs/film); o da işi bitince bu betiği çağırır. Planlar da kart da aynı karelerden çıkar.
Eksik film ya da görüntü kaldıkça betik hata ile biter: sayfa o hâliyle yayımlanmaz.

Silah, bölge, karakter ve oyun türü adları burada yazmaz: Kod/ içindeki Names, Words, Weapon, HeavyGuns ve SkillTable dosyalarından okunur.
Oyunda bir ad değişince bu betiği yeniden çalıştırmak yeter. docs/index.html elle düzeltilmez, şablon düzeltilir.
Biçim docs/stil.css, sürüm bilgisi ve filmlerin oynatılması docs/sayfa.js içindedir; docs/surum.json'u paketleme betiği yazar.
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

# Haritanın tepeden görüntüsü: docs/resim'deki adı -> film.py'nin çektiği sahne
PLANS = {"plan-bozkir": "b-plan", "plan-marmara": "m-plan", "plan-toros": "t-plan"}
# Plan karesinin ortası haritanın ortasıdır; 1080 satırlık karede bir metre 12,7 noktadır, uzun olan TOROS'ta 9.
PLAN_SCALE = {"Bozkir": 12.7 / 1080, "Marmara": 12.7 / 1080, "Toros": 9 / 1080}
# Silah bölümünün sırası: koddaki ad -> yanında yazan tür ve film.py'deki filmi. Yeni silah eklenince buraya, film.py'deki FILMS'e ve
# filmler.json'a birer satır yazılır; sahnesi {"gibi": "s-karabina", "silah": "koddaki adı"} olabilir.
GUNS = {
    "Carbine": ("Karabina", "silah-karabina"), "Smg": ("Hafif makineli", "silah-makineli"), "Sniper": ("Keskin nişancı", "silah-nisanci"),
    "Rifle": ("Tüfek", "silah-tufek"), "Shotgun": ("Pompalı", "silah-pompali"), "Lmg": ("Makineli tüfek", "silah-agir"),
}
# Sayfada filmi olmayan silahların başlıkları: koddaki tür -> yazısı
CLASSES = {"Rifle": "Tüfek ve karabina", "Smg": "Hafif makineli", "Sniper": "Keskin nişancı", "Shotgun": "Pompalı", "Lmg": "Makineli tüfek", "Pistol": "Tabanca"}
NUMBERS = "Sıfır Bir İki Üç Dört Beş Altı Yedi Sekiz Dokuz On".split() + [f"On {n}" for n in "bir iki üç dört beş altı yedi sekiz dokuz".split()] + ["Yirmi"] + [f"Yirmi {n}" for n in "bir iki üç dört beş altı yedi sekiz dokuz".split()] + ["Otuz"]
# Sürüm notları sayfasındaki tarihler. None: gün belli değil; sayfa.js, sürüm yayımlanınca günü surum.json'dan yazar. Yayından sonra buraya da yaz.
DATES = {"0.7.0": None, "0.6.8": "2026-12-28", "0.6.7": "2026-12-28", "0.6.4": "2026-12-28", "0.6.3": "2026-12-28", "0.6.1": "2026-12-28", "0.6.0": "2026-12-27"}
MONTHS = "Ocak Şubat Mart Nisan Mayıs Haziran Temmuz Ağustos Eylül Ekim Kasım Aralık".split()
# Paylaşım kartının karesi: sahne ve saniyesi
CARD = ("b-ekip", 2.3)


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
    for kind, block in re.findall(r"Kind = WeaponKind\.(\w+), Class = [^\n]*?(Name = Names\..*?)\n\s*\}", read("Weapon.cs") + read("HeavyGuns.cs"), re.S):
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


def armory():
    """Oyunda açık olan bütün silahlar: [(koddaki ad, tür)]. Sonradan gelenler Weapon.cs'teki Ready listesinde olanlardır."""
    ready = set(re.findall(r"WeaponKind\.(\w+)", re.search(r"\[\] Ready =\s*\[(.*?)\];", read("Weapon.cs"), re.S)[1]))
    row = r"Kind = WeaponKind\.(\w+), Class = GunClass\.(\w+)"
    old = re.findall(row, read("Weapon.cs") + read("HeavyGuns.cs"))
    return old + [gun for gun in re.findall(row, read("Armory.cs") + read("SmallArms.cs")) if gun[0] in ready]


def characters():
    """Karakterler: [(adı, kısa hikâyesi, [(tuş, yetenek adı, cümlesi)])]. Hepsi oyundaki yazılardır; sıra SkillTable.cs'tekidir."""
    title = dict(re.findall(r'new\(CharacterKind\.(\w+), "([^"]+)"', read("Characters.cs")))
    found = []
    for who, skills, short in re.findall(r'new\(CharacterKind\.(\w+), [^\n]*\n\s*\[\n(.*?)\n\s*\],\n\s*"([^"]+)"', read("SkillTable.cs"), re.S):
        rows = re.findall(r'new\(SkillKind\.\w+, Names\.(\w+), "([^"]+)"', skills)
        found.append((title[who], short, [(key, names()[skill], text) for key, (skill, text) in zip("ERT", rows, strict=True)]))
    return found


def zones(town):
    """A ve B bölgelerinin plandaki yeri, yüzde olarak."""
    line = re.search(r"Zones = \[(.*)\]", read(f"Town{town}.cs"))[1]
    return [(50 + float(x) * PLAN_SCALE[town] * 100, 50 + float(z) * PLAN_SCALE[town] * 100) for x, z in re.findall(r"new\((-?[\d.]+)f, -?[\d.]+f, (-?[\d.]+)f\)", line)]


def number(value):
    return f"{value:.1f}".replace(".", ",").removesuffix(",0")


def day(version):
    """Sürümün günü; belli değilse yeri boş ve gizli durur."""
    if not (date := DATES[version]):
        return f'<time data-tarih="{version}" hidden></time>'
    year, month, number = date.split("-")
    return f'<time datetime="{date}">{int(number)} {MONTHS[int(month) - 1]} {year}</time>'


def build(docs):
    from film import FILMS, PHONE, TALL, tall as is_tall

    name = names()
    words = dict(re.findall(r'\["([^"]+)"\] = "([^"]+)"', read("Words.cs")))
    guns = weapons()
    game = name["Game"]
    open_guns = armory()
    count = sum(kind != "Pistol" for _, kind in open_guns)
    if gone := set(GUNS) - set(guns):
        sys.exit("Sayfadaki silah kodda yok, GUNS'tan çıkar ya da adını düzelt: " + ", ".join(sorted(gone)))
    if absent := set(guns) - set(GUNS) - {"Pistol"}:
        print("Kodda var, sayfada yok (GUNS):", ", ".join(sorted(absent)))

    def gun(kind):
        g = guns[kind]
        speed = f"dakikada {round(60 / g['interval'])}" if g["interval"] < 0.5 else f"{number(g['interval'])} saniyede bir"
        load = f"fişek başına {number(g['shell'])} saniye" if g["shell"] else f"{number(g['reload'])} saniye"
        rows = [("Şarjör", f"{g['magazine']} mermi"), ("Atış", speed), ("Doldurma", load)]
        return (
            f'<span class="ad">{name[kind]}</span> <span class="tur">{GUNS[kind][0]}</span>'
            f'<svg viewBox="0 0 100 41" aria-hidden="true"><polygon points="{g["shape"]}"/></svg>'
            f'<span class="bilgi"><span class="ozellik">{words[g["hint"]]}.</span>'
            + "".join(f'<span class="satir"><span>{k}</span> {v}</span>' for k, v in rows)
            + "</span>"
        )

    def gun_list():
        """Seçim düğmeleri listenin içindedir; hangisi seçiliyse onun filmi görünür. Bu kural silah sayısına bağlı olduğu için burada yazılır."""
        shown = ",".join(f"fieldset:has(#s{i}:checked) .gorus>:nth-child({i})" for i in range(1, len(GUNS) + 1))
        films = "\n      ".join(film(key) for _, key in GUNS.values())
        rows = "\n      ".join(f'<label><input type="radio" name="silah" id="s{i}"{" checked" if i == 1 else ""}>{gun(kind)}</label>' for i, kind in enumerate(GUNS, 1))
        return f'<style>{shown}{{display:block}}</style>\n    <div class="gorus">\n      {films}\n    </div>\n    <div class="liste">\n      {rows}\n    </div>'

    def others():
        rest = {kind: [name[gun] for gun, of in open_guns if of == kind and gun not in GUNS] for kind in CLASSES}
        return "\n      ".join(f"<div><dt>{CLASSES[kind]}</dt><dd>{', '.join(found)}.</dd></div>" for kind, found in rest.items() if found)

    def cast():
        return "\n      ".join(
            f'<div><dt>{who}</dt><dd>{short}</dd>' + "".join(f"<dd><kbd>{key}</kbd> <b>{skill}</b> {text}</dd>" for key, skill, text in skills) + "</div>"
            for who, short, skills in characters())

    def film(key):
        """İlk kare resim olarak durur; filmi sayfa.js üstüne koyar. Betik çalışmazsa sayfada resimler görünür."""
        width, height, text = FILMS[key][0], FILMS[key][0] * 9 // 16, html.escape(FILMS[key][4].format(**name))
        first = key == "kapak"
        tall = f'<source media="{TALL}" srcset="film/{key}-dik.jpg" width="{PHONE[0]}" height="{PHONE[1]}">' if is_tall(key) else ""
        load = 'fetchpriority="high"' if first else 'loading="lazy" decoding="async"'
        return (
            f'<div class="film" data-film="film/{key}"{" data-dik" if tall else ""}><picture>{tall}'
            f'<img src="film/{key}.jpg" width="{width}" height="{height}" {load} alt="{text}"></picture></div>'
        )

    def plan(town):
        marks = "".join(f'<span class="im {letter.lower()}" style="left:{x:.1f}%;top:{y:.1f}%">{letter}</span>' for letter, (x, y) in zip("AB", zones(town)))
        key = lower(name[town]).replace("ı", "i")
        return (
            f'<figure class="plan"><img src="resim/plan-{key}.jpg" width="720" height="720" loading="lazy" '
            f'alt="{name[town]} haritasının tepeden görünüşü, A ve B bölgeleri işaretli">{marks}</figure>'
        )

    def fill(match):
        key, _, arg = match[1].partition(":")
        match key:
            case "oyun": return game
            case "ad": return name[arg]
            case "söz": return words[arg]
            case "küçük": return lower(words[arg])
            case "oyunda": return "" if words[arg] == arg else f'<p class="oyunda">Oyundaki adı {title(words[arg])}</p>'
            case "düğme": return f"<b>{words[arg]}</b>" + ("" if words[arg] == arg else f" ({lower(arg)})")
            case "silahlar": return gun_list()
            case "silah sayısı": return lower(NUMBERS[count]) if arg else NUMBERS[count]
            case "filmli silah sayısı": return lower(NUMBERS[len(GUNS)])
            case "öbür silahlar": return others()
            case "karakterler": return cast()
            case "şarjör": return guns[arg]["magazine"]
            case "film": return film(arg)
            case "plan": return plan(arg)
            case "alt": return html.escape(FILMS[arg][4].format(**name))
            case "tarih": return day(arg)
            case "depo": return DEPO
            case "surumler": return DEPO + "/releases"
            case "site": return SITE
            case "kok": return "/" + SITE.split("/", 3)[3]
        raise KeyError(f"şablonda bilinmeyen ad: {match[0]}")

    docs.mkdir(parents=True, exist_ok=True)
    for source, target in [("sablon.html", "index.html"), ("sablon-surumler.html", "surum-notlari.html"), ("sablon-404.html", "404.html")]:
        text = re.sub(r"\{\{([^}]+)\}\}", fill, (HERE / source).read_text(encoding="utf-8"))
        (docs / target).write_text(text, encoding="utf-8", newline="\n")
    (docs / "Lisanslar.txt").write_bytes((ROOT / "Lisanslar.txt").read_bytes())
    (docs / ".nojekyll").touch()


def pictures(folders, docs, game):
    from PIL import Image, ImageDraw, ImageFont

    out = docs / "resim"
    out.mkdir(parents=True, exist_ok=True)

    def frame(scene, number):
        found = next((f / scene / f"{number:05d}.jpg" for f in folders if (f / scene / f"{number:05d}.jpg").exists()), None)
        if found is None:
            print(f"{scene} karesi bulunamadı, resmi eskisi gibi kaldı")
        return found and Image.open(found).convert("RGB")

    for name, scene in PLANS.items():
        if image := frame(scene, 2):
            left = (image.width - image.height) // 2
            image.crop((left, 0, left + image.height, image.height)).resize((720, 720), Image.LANCZOS).save(out / f"{name}.jpg", quality=80, optimize=True, progressive=True)

    # Bağlantı paylaşılınca görünen kart: sayfanın kapağı gibi, ad görüntünün altında
    if image := frame(CARD[0], round(CARD[1] * 60)):
        card = image.resize((1200, 675), Image.LANCZOS).crop((0, 0, 1200, 630))
        shade = Image.new("L", (1, 630))
        shade.putdata([round(255 * min(1, max(0, (y - 250) / 230)) ** 1.2) for y in range(630)])
        card.paste((15, 31, 46), mask=shade.resize((1200, 630)))
        pen, fonts = ImageDraw.Draw(card), ROOT / "Varliklar" / "yazi"
        width = pen.textlength(game, ImageFont.truetype(fonts / "BarlowCondensed-Bold.ttf", 100))
        pen.text((56, 556), game, "#ffffff", ImageFont.truetype(fonts / "BarlowCondensed-Bold.ttf", 1088 / width * 100), anchor="ls")
        pen.text((62, 604), "Windows ve macOS için ücretsiz nişancı oyunu", "#d5e4ef", ImageFont.truetype(fonts / "BarlowCondensed-SemiBold.ttf", 34), anchor="ls")
        card.save(out / "og.jpg", quality=84, optimize=True, progressive=True)


def main(argv=None):
    from film import FILMS, tall as is_tall

    parser = argparse.ArgumentParser()
    parser.add_argument("--resim", type=Path, nargs="+", help="film.py'nin kare klasörleri: <klasör>/<sahne>/00000.jpg")
    parser.add_argument("--docs", type=Path, default=ROOT / "docs")
    args = parser.parse_args(argv)
    if args.resim:
        pictures(args.resim, args.docs, names()["Game"])
    build(args.docs)
    needed = [f"resim/{p}.jpg" for p in [*PLANS, "og"]]
    for key in FILMS:
        needed += [f"film/{key}{end}{kind}" for end in (["", "-dik"] if is_tall(key) else [""]) for kind in (".mp4", ".jpg")]
    needed += re.findall(r'src="(resim/[^"]+)"', (args.docs / "surum-notlari.html").read_text(encoding="utf-8"))
    if missing := [p for p in needed if not (args.docs / p).exists()]:
        sys.exit("Eksik film ya da görüntü: " + ", ".join(missing))
    sys.stdout.write(f"Sayfa hazır: {args.docs}\n")


if __name__ == "__main__":
    main()
