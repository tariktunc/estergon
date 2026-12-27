"""Dağıtılacak oyunu hazırlar. Hiçbir şeyi internete yüklemez; onu yukle.py yapar.

    python -X utf8 -I Yayin/hazirla.py [--denemesiz] [--zip] [--kurulumsuz]

Girdi: proje, epic.cfg, Yayin/notlar.md, docs/surum.json (yayında olan sürüm; ilk sürümde yoktur).
Varsa Dagitim/Estergon-macOS.zip de sürüme eklenir.
Çıktı: Dagitim/Estergon (oyun), Dagitim/Estergon-Kurulum.exe (arkadaşa gönderilecek dosya),
       Dagitim/Arkadasina-Oku.txt (kurulum dosyasının SHA-256 özetiyle),
       Dagitim/yayin (güncelleme parçaları, yeni surum.json ve sürüm notu).
Kurulum dosyasını Inno Setup, Yayin/kurulum.iss betiğiyle yapar. --zip verilirse Estergon-Windows.zip de çıkar.

--kurulumsuz: yeni kurulum dosyası yapılmaz, sayfada yayındaki eski kurulum dosyası kalır. Onunla kuran oyun ilk
açılışta kendini yeni sürüme günceller. Mac'te bu hep böyledir: Inno Setup orada çalışmaz, Estergon.exe de denenemez.
Godot başka yerdeyse yolu ESTERGON_GODOT ortam değişkenine yaz.
"""
import argparse, concurrent.futures, datetime, hashlib, json, os, pathlib, plistlib, re, shutil, subprocess, sys, zipfile, zlib

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import denetim, paket

ROOT = pathlib.Path(__file__).resolve().parent.parent
MAC = sys.platform == "darwin"
GODOT = pathlib.Path(os.environ.get("ESTERGON_GODOT") or ROOT.parent / "Araclar/Godot_4.8" / (
    "Godot_mono.app/Contents/MacOS/Godot" if MAC else "Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe"))
ISCC = ROOT.parent / "Araclar/InnoSetup/ISCC.exe"
DOTNET = ROOT.parent / "Araclar/dotnet"
if MAC and (DOTNET / "dotnet").exists():  # .NET sisteme kurulu değildir; Godot onu buradan bulur.
    os.environ |= {"DOTNET_ROOT": str(DOTNET), "PATH": f"{DOTNET}{os.pathsep}{os.environ['PATH']}"}
OUT = ROOT / "Dagitim"
GAME, NEW, RELEASE = OUT / "Estergon", OUT / "yeni", OUT / "yayin"
SETUP, ZIP, MAC_ZIP = "Estergon-Kurulum.exe", "Estergon-Windows.zip", "Estergon-macOS.zip"
README, LIST = "Arkadasina-Oku.txt", "dosyalar.txt"
# Oyunun eski adları. 0.3.0 öncesi duyurulmadan elle verildiği için yayındaki listede yoktur; klasörde kalmışsa silinsin.
OLD = [f"{name}{kind}" for name in ("KasabaCephesi", "KokBori") for kind in (".exe", ".pck", ".console.exe")]
PAGE = "docs/surum.json"
EXTRAS = ("epic.cfg", "Lisanslar.txt", README)
STORE = "https://github.com/tariktunc/estergon/releases/download/v{version}/{name}"
LIMIT = 2 * 1024 ** 3  # GitHub sürüm dosyası başına en çok 2 GB alır.


class Stop(Exception):
    """Kullanıcıya olduğu gibi gösterilecek sorun."""


def megabytes(size):
    return f"{size / 1e6:,.1f} MB".replace(",", " ").replace(".", ",")


def number(version):
    return tuple(int(part) for part in version.split("."))


# ---------------------------------------------------------------- Sürüm

def read_version():
    found = re.search(r'^config/version="(\d+\.\d+\.\d+)"$', (ROOT / "project.godot").read_text(encoding="utf-8"), re.M)
    if not found:
        raise Stop('project.godot içinde config/version="0.3.0" biçiminde sürüm numarası yok.')
    return found[1]


def read_notes(version):
    text = (ROOT / "Yayin/notlar.md").read_text(encoding="utf-8")
    part = re.search(rf"^## {re.escape(version)}\n(.*?)(?=^## |\Z)", text, re.M | re.S)
    notes = re.findall(r"^- (.+)$", part[1], re.M) if part else []
    if not notes:
        raise Stop(f"Yayin/notlar.md içinde {version} sürümünün notu yok. '## {version}' başlığı açıp ne değiştiğini yaz.")
    return notes


def stamp_preset(version):
    """Estergon.exe'nin dosya bilgisi. Son sayı bilerek 0 kalır: yalnız o değişince exe aynı kalır ve güncellemede yeniden inmez."""
    major, minor, _ = version.split(".")
    path = ROOT / "export_presets.cfg"
    old = path.read_bytes()
    new = re.sub(rb'(application/(?:file|product)_version=)"[^"]*"', rf'\1"{major}.{minor}.0.0"'.encode(), old)
    if new != old:
        path.write_bytes(new)


# ---------------------------------------------------------------- Oyun

def run(step, *command, log=None):
    """Komutu çalıştırır; çıktısı günlüğe gider, olmazsa hatalı satırları gösterir."""
    done = subprocess.run([str(c) for c in command], cwd=ROOT, stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    text = done.stdout.decode("utf-8", "replace")
    if log and log.exists():
        text += log.read_text(encoding="utf-8", errors="replace")
    (OUT / "gunluk.txt").write_text(text, encoding="utf-8")
    if done.returncode:
        lines = [line for line in text.splitlines() if re.search(r"error|\[-\]|SONUÇ", line, re.I)] or text.splitlines()
        raise Stop(f"{step}\n" + "\n".join(lines[:12]) + f"\nTamamı: {OUT / 'gunluk.txt'}")
    return text


def godot(step, *args):
    return run(step, GODOT, "--headless", "--path", ROOT, *args)


def build():
    """Oyunu Dagitim/yeni içine çıkarır, paketini böler."""
    for folder in (OUT, ROOT / "docs", ROOT / "Yayin"):  # Godot bunları projenin parçası sanmasın.
        if folder.exists():
            (folder / ".gdignore").touch()
    shutil.rmtree(NEW, ignore_errors=True)
    raw, game = NEW / "ham", NEW / "Estergon"
    raw.mkdir(parents=True)
    print("[1/6] Varlıklar içe aktarılıyor...")
    godot("Varlıklar içe aktarılamadı.", "--import")
    links = NEW / "bagimlilik.json"
    godot("Varlıkların bağları okunamadı.", "--script", "res://Yayin/bagimlilik.gd", "--", links)
    print("[2/6] Oyun derlenip paketleniyor...")
    godot("Oyun paketlenemedi.", "--export-release", "Windows", raw / "Estergon.exe")
    if missing := [name for name in ("Estergon.exe", "Estergon.pck", "data_Estergon_windows_x86_64/Estergon.dll") if not (raw / name).exists()]:
        raise Stop(f"Godot bitti ama şu dosya çıkmadı: {missing[0]}")
    print("[3/6] Paket bölünüyor...")
    whole = (raw / "Estergon.pck").rename(NEW / "tam.pck")
    raw.rename(game)
    sizes, left = paket.split(whole, game, ROOT, json.loads(links.read_text(encoding="utf-8")))
    whole.unlink()
    for name, size in sizes.items():
        print(f"      {name:<28}{megabytes(size):>12}")
    print(f"      Oyunun kullanmadığı {len(left)} varlık dışarıda kaldı ({megabytes(sum(left.values()))}).")
    (OUT / "disarida-kalanlar.txt").write_text("".join(f"{size:>10}  {name}\n" for name, size in sorted(left.items())), encoding="utf-8")
    return game


def try_out(game):
    """Paketten çıkan oyunu penceresiz açıp kural testini koşar: eksik varlık burada ortaya çıkar."""
    log = OUT / "deneme.txt"
    log.unlink(missing_ok=True)
    text = run("Paketten çıkan oyun denemeyi geçemedi.", game / "Estergon.exe", "--headless", "--log-file", log, "--", "--test=kurallar", log=log)
    if "SONUÇ: TAMAM" not in text or re.search(r"Failed loading|Cannot open file|No loader found", text):
        raise Stop(f"Paketten çıkan oyun varlıklarını yükleyemedi. Tamamı: {OUT / 'gunluk.txt'}")


# ---------------------------------------------------------------- Kurulum dosyası

def write_list(game, skip=()):
    """Oyuna ait bütün dosyaların listesi. Kaldırma programı yalnız bunları siler; liste güncellemeyle birlikte yenilenir."""
    names = {p.relative_to(game).as_posix() for p in game.rglob("*") if p.is_file()} | {LIST}
    (game / LIST).write_text("".join(f"{name}\n" for name in sorted(names) if not name.startswith(tuple(skip))), encoding="utf-8", newline="\n")


def draw_art(folder):
    """Kurulum dosyasının simgesi ve küçük resimleri, icon.svg'den."""
    folder.mkdir(parents=True, exist_ok=True)
    godot("Kurulum simgesi çizilemedi.", "--script", "res://Yayin/simge.gd", "--", folder)
    if not (folder / "yan.png").exists():
        raise Stop(f"Kurulum simgesi çizilemedi. Tamamı: {OUT / 'gunluk.txt'}")
    return folder


def make_setup(game, target, version, art, own=None):
    """game klasöründen kurulum dosyasını yapar. own: yalnız denemede kurulum.iss'in kısayol, ayar ve kimlik yerleri."""
    values = {"Version": version, "Game": game.resolve(), "Art": art.resolve()} | (own or {})
    run("Kurulum dosyası yapılamadı.", ISCC, "/Qp", *(f"/D{name}={value}" for name, value in values.items()),
        f"/O{target.parent}", f"/F{target.stem}", ROOT / "Yayin/kurulum.iss")
    return target


def write_readme(sha):
    """Kurulum dosyasıyla birlikte gönderilecek açıklama: oyunun içindekiyle aynı, yalnız özet satırı dolu."""
    text, count = re.subn(r"(SHA-256 özeti: )[^\r\n]*", rf"\g<1>{sha}", (ROOT / README).read_bytes().decode("utf-8"))
    if count != 1:
        raise Stop(f"{README} içinde 'SHA-256 özeti: ' satırı yok.")
    (OUT / README).write_bytes(text.encode("utf-8"))


# ---------------------------------------------------------------- Zip ve güncelleme parçaları

def make_zip(game, target, day):
    """Tek klasörlü zip. Dosya tarihleri sabittir: aynı oyun aynı zip'i verir."""
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as out:
        for path in sorted(p for p in game.rglob("*") if p.is_file()):
            entry = zipfile.ZipInfo(f"Estergon/{path.relative_to(game).as_posix()}", (day.year, day.month, day.day, 0, 0, 0))
            entry.compress_type, entry.external_attr = zipfile.ZIP_DEFLATED, 0o644 << 16
            with path.open("rb") as source, out.open(entry, "w", force_zip64=True) as sink:
                shutil.copyfileobj(source, sink, 1 << 20)


def digest(path):
    with path.open("rb") as file:
        return hashlib.file_digest(file, "sha256").hexdigest()


def gzip(data):
    """Tarihsiz ve adsız gzip: aynı girdi aynı baytları verir."""
    pack = zlib.compressobj(6, zlib.DEFLATED, 31)
    return pack.compress(data) + pack.flush()


def part(name, data, version, known):
    """Bir oyun dosyasının surum.json satırı. İçeriği daha önce yayımlandıysa eski bağlantı kalır, yoksa parçası yazılır."""
    sha = hashlib.sha256(data).hexdigest()
    row = {"yol": name, "boyut": len(data), "sha256": sha}
    if sha in known:
        return row | known[sha]
    small = gzip(data)
    packed = len(small) < len(data) * 0.95
    target = RELEASE / f"parca-{sha[:20]}{'.gz' if packed else ''}"
    target.write_bytes(small if packed else data)
    return row | {"url": STORE.format(version=version, name=target.name), "indirme": target.stat().st_size, "sikistirma": "gzip" if packed else "yok"}


def package(path, version):
    """Elle indirilen dosyanın surum.json kaydı."""
    return {"url": STORE.format(version=version, name=path.name), "boyut": path.stat().st_size, "sha256": digest(path)}


def platform(name, packages, files, version, live):
    """surum.json'un bir platformu. packages: elle indirilen dosyalar (kurulum, zip); files: (yol, bayt okuyan işlev).

    Oyunlar Windows'ta yalnız "dosyalar" ve "silinecek" alanlarını okur (0.3.0'dan beri); "kurulum" sayfa içindir.
    """
    rows = [row for old in live.get("platformlar", {}).values() for row in old["dosyalar"]]
    known = {row["sha256"]: {key: row[key] for key in ("url", "indirme", "sikistirma")} for row in rows}
    with concurrent.futures.ThreadPoolExecutor(4) as pool:
        table = list(pool.map(lambda file: part(file[0], file[1](), version, known), files))
    by_sha = {}
    for row in table:
        by_sha.setdefault(row["sha256"], []).append(row["yol"])
    if twins := [names for names in by_sha.values() if len(names) > 1]:
        raise Stop("0.4.x ve öncesi aynı içerikli iki dosyayı birlikte indiremez, güncelleme yarıda kalır. Birini çıkar:\n" + "\n".join(twins[0]))
    before = live.get("platformlar", {}).get(name, {"dosyalar": [], "silinecek": []})
    gone = {row["yol"] for row in before["dosyalar"]} | set(before["silinecek"]) | set(OLD if name == "windows" else ())
    return {
        **{kind: package(path, version) for kind, path in packages.items()},
        "dosyalar": table,
        "silinecek": sorted(gone - {row["yol"] for row in table}),
    }


def mac_ready(path, version):
    """macOS paketi bu sürümün mü, yoksa eskiden mi kalma?"""
    with zipfile.ZipFile(path) as source:
        info = next((n for n in source.namelist() if re.fullmatch(r"[^/]+\.app/Contents/Info\.plist", n)), None)
        return info is not None and plistlib.loads(source.read(info)).get("CFBundleShortVersionString") == version


def mac_sealed(path):
    """Paketin mührü sağlam mı? Epic'in sertifika koşulu mühürde duruyorsa Godot onu bozuk yazmıştır (addons/mac-paketi çevirememiş)."""
    with zipfile.ZipFile(path) as source:
        seal = next((n for n in source.namelist() if n.endswith("libeosg.macos.template_release.framework/_CodeSignature/CodeResources")), None)
        return seal is not None and b"anchor apple" not in source.read(seal)


def release(version, notes, live, day, with_zip, with_setup=True):
    """Dagitim/yayin klasörünü kurar: parçalar, surum.json, sürüm notu."""
    shutil.rmtree(RELEASE, ignore_errors=True)
    RELEASE.mkdir()
    files = [(p.relative_to(GAME).as_posix(), p.read_bytes) for p in sorted(GAME.rglob("*")) if p.is_file()]
    windows = ({"kurulum": OUT / SETUP} if with_setup else {}) | ({"zip": OUT / ZIP} if with_zip else {})
    platforms = {"windows": platform("windows", windows, files, version, live)}
    if not with_setup:
        platforms["windows"] = {"kurulum": live["platformlar"]["windows"]["kurulum"]} | platforms["windows"]
    if (OUT / MAC_ZIP).exists():
        if mac_ready(OUT / MAC_ZIP, version):
            if not mac_sealed(OUT / MAC_ZIP):
                raise Stop(f"{MAC_ZIP} imzası bozuk, macOS oyuna \"hasarlı\" der. {'MacSurumCikar.command' if MAC else 'MacSurumCikar.cmd'} dosyasını yeniden çalıştır.")
            # macOS'ta uygulama bütün olarak değişir: oyun zip'in kendisini indirir, parça gerekmez.
            platforms["macos"] = platform("macos", {"zip": OUT / MAC_ZIP}, [], version, live)
        else:
            print(f"      DİKKAT: {MAC_ZIP} {version} sürümü değil, eklenmedi.")
    info = {"surum": version, "tarih": day.isoformat(), "zorunlu": True, "notlar": notes, "platformlar": platforms}
    (RELEASE / "surum.json").write_text(json.dumps(info, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    setup = f"`{SETUP}` dosyasını indir ve aç." if with_setup else (
        f"[{SETUP}]({platforms['windows']['kurulum']['url']}) dosyasını indir ve aç. Dosya önceki sürümündür; oyun ilk açılışta kendini {version} sürümüne günceller.")
    lines = [f"- {note}" for note in notes] + ["", f"**Windows:** {setup} Yönetici izni gerekmez; sonraki sürümleri oyun kendisi indirir.",
                                               f"SHA-256: `{platforms['windows']['kurulum']['sha256']}`"]
    if MAC:
        lines.append("Bu sürümün Windows dosyaları Mac'te hazırlandı, Windows'ta açılıp denenmedi.")
    if "macos" in platforms:
        lines.append(f"**macOS:** `{MAC_ZIP}` dosyasını indir. Deneme sürümüdür; Intel işlemcili Mac'te denenmedi.")
    lines += ["", "`parca-` ile başlayan dosyalar oyunun kendi güncellemesi içindir; elle indirmen gerekmez."]
    (RELEASE / "surum_notu.md").write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
    if big := [p.name for p in [*RELEASE.iterdir(), *windows.values()] if p.stat().st_size >= LIMIT]:
        raise Stop(f"GitHub bu dosyayı almaz, 2 GB'ı geçiyor: {big[0]}")
    return info


def summary(info, live):
    old = {name: {row["yol"]: row["sha256"] for row in side["dosyalar"]} for name, side in live.get("platformlar", {}).items()}
    for name, side in info["platformlar"].items():
        whole = f", kurulu hâli {megabytes(sum(row['boyut'] for row in side['dosyalar']))}" if side["dosyalar"] else ""
        print(f"      {name}: " + ", ".join(f"{kind} {megabytes(side[kind]['boyut'])}" for kind in ("kurulum", "zip") if kind in side) + whole)
        if old.get(name):
            fresh = [row for row in side["dosyalar"] if old[name].get(row["yol"]) != row["sha256"]]
            print(f"      {name}: {live['surum']} sürümünden güncelleyen {megabytes(sum(row['indirme'] for row in fresh))} indirir ({len(fresh)} dosya)")
            for row in sorted(fresh, key=lambda row: -row["indirme"])[:6]:
                print(f"        {megabytes(row['indirme']):>10}  {row['yol']}")
    parts = list(RELEASE.glob("parca-*"))
    print(f"      Yüklenecek güncelleme parçası: {len(parts)} dosya, {megabytes(sum(p.stat().st_size for p in parts))}")


# ---------------------------------------------------------------- Akış

def read_live():
    """Sitedeki son duyuru. Dosya listesi boşsa örnek dosyadır, henüz yayın yoktur."""
    page = ROOT / PAGE
    live = json.loads(page.read_text(encoding="utf-8")) if page.exists() else {}
    return live if any(side["dosyalar"] for side in live.get("platformlar", {}).values()) else {}


def main():
    parser = argparse.ArgumentParser(description="Dağıtılacak oyunu hazırlar.")
    parser.add_argument("--denemesiz", action="store_true", help="paketten çıkan oyunu açıp sınama")
    parser.add_argument("--zip", action="store_true", help=f"{ZIP} de hazırlansın")
    parser.add_argument("--kurulumsuz", action="store_true", help="yeni kurulum dosyası yapma, yayındaki kalsın (Mac'te hep böyledir)")
    args = parser.parse_args()
    setup = not (args.kurulumsuz or MAC)
    if not GODOT.exists():
        raise Stop(f"Godot bulunamadı: {GODOT}")
    if setup and not ISCC.exists():
        raise Stop(f"Inno Setup bulunamadı: {ISCC}\njrsoftware.org adresinden indirip bu klasöre kur.")
    if missing := [name for name in EXTRAS if not (ROOT / name).exists()]:
        raise Stop(f"Bu dosya yok: {missing[0]}")
    if (GAME / "Estergon.exe").exists():
        try:
            (GAME / "Estergon.exe").open("r+b").close()
        except PermissionError:
            raise Stop("Oyun açık. Kapatıp yeniden dene.")
    version, day = read_version(), datetime.date.today()
    notes = read_notes(version)
    live = read_live()
    if not setup and not live:
        raise Stop(f"{PAGE} içinde yayındaki sürüm yok; ilk kurulum dosyası Windows'ta yapılmalı.")
    print(f"Estergon {version}")
    OUT.mkdir(exist_ok=True)
    stamp_preset(version)

    game = build()
    if MAC:
        print("[4/6] ATLANDI: Estergon.exe Mac'te açılamaz. Sürüm notunda Windows paketinin denenmediği yazar.")
    elif not args.denemesiz:
        print("[4/6] Paketten çıkan oyun deneniyor...")
        try_out(game)
    for name in EXTRAS:
        shutil.copyfile(ROOT / name, game / name)
    write_list(game)
    print("[5/6] Pakette kişisel bilgi ve gereksiz dosya aranıyor...")
    if problems := denetim.check(game, ROOT):
        raise Stop("Paket denetimden geçmedi:\n" + "\n".join(problems[:20]))
    shutil.rmtree(GAME, ignore_errors=True)
    game.rename(GAME)
    print(f"[6/6] {'Kurulum dosyası ve güncelleme' if setup else 'Güncelleme'} parçaları hazırlanıyor...")
    if setup:
        make_setup(GAME, OUT / SETUP, version, draw_art(NEW / "simge"))
        write_readme(digest(OUT / SETUP))
    shutil.rmtree(NEW)
    (OUT / ZIP).unlink(missing_ok=True)  # Eski sürümden kalan zip yanlışlıkla gönderilmesin.
    if args.zip:
        make_zip(GAME, OUT / ZIP, day)
    if live and number(version) <= number(live["surum"]):
        shutil.rmtree(RELEASE, ignore_errors=True)
        print(f"      {live['surum']} zaten yayında; güncelleme parçaları hazırlanmadı.")
        print("      Yeni sürüm yayımlayacaksan önce project.godot içindeki config/version numarasını artır.")
    else:
        summary(release(version, notes, live, day, args.zip, setup), live)
    if setup:
        print(f"\nHazır. Arkadaşına gönderebileceğin dosyalar:\n  {OUT / SETUP}\n  {OUT / README}")
    else:
        print(f"\nHazır. Yeni kurulum dosyası yapılmadı; sayfada {live['platformlar']['windows']['kurulum']['url'].split('/')[-2]} sürümününki kalır.")
    if not denetim.epic_ready(ROOT / "epic.cfg"):
        print("\nDİKKAT: epic.cfg içindeki Epic bilgileri eksik.\n"
              "Bu sürümle internetten oda kurulamaz, yalnızca yerel ağ çalışır. Adımlar README.md içinde.")


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)  # Çıktı dosyaya yönlense de ilerleme hemen görünsün.
    try:
        main()
    except (Stop, ValueError) as problem:
        sys.exit(f"\nHATA: {problem}\nPaket hazırlanmadı.")
