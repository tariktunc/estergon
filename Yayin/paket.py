"""Godot paketini (.pck) böler: küçük ana paket (kod, ekranlar, yazı tipleri) ve büyük varlik_*.pck dosyaları.

Varlıklar kendi paketlerinde durur; yalnız kod değişen bir güncellemede yeniden inmezler. Dosyalar ada göre dizilir,
pakete tarih yazılmaz: aynı girdi hep aynı baytları verir, güncelleme de değişen paketi özetinden tanır.
Oyunun hiçbir yerden çağırmadığı varlıklar pakete girmez.
"""
import collections, hashlib, json, re, struct

MAIN, LIST = "Estergon.pck", "paketler.json"  # Listeyi Kod/Packs.cs okur.

# Varliklar altındaki klasörlerin paketleri. Sık değişenle seyrek değişen ayrı durur: güncellemede az dosya iner.
PACKS = {
    "asker": "varlik_sahne.pck",
    "bozkir": "varlik_bozkir.pck",  # BOZKIR'ın bütünü: yapılar, çarpışma, dokular
    "marmara": "varlik_marmara.pck",
    "toros": "varlik_toros.pck",  # Dokuları varlik_bozkir.pck içindedir
    "gok": "varlik_yuzey.pck",  # Gökyüzü
    "silah": "varlik_silah.pck", "ses": "varlik_ses.pck", "muzik": "varlik_ses.pck",
    "yazi": MAIN, "ekran": MAIN,  # Küçükler; varlık paketi eksikse hata ekranı da bunlarla çizilir.
}
OTHER = "varlik_yuzey.pck"  # Listede olmayan yeni klasör

# varlik_silah.pck 0.6.7'deki hâliyle kalır ki yeni silah gelince eskiler yeniden inmesin. Adı bu sözcüklerden biriyle
# başlamayan silah dosyaları (sonradan gelen silahlar ve desenler) ikinci pakete girer.
FIRST_GUNS = {"agir", "bicak", "caki", "elbombasi", "karabina", "kelebek", "keskin", "kol", "makineli", "mehmetcik", "pala",
              "pompali", "tabanca", "tokat", "tufek", "yanici"}
MORE_GUNS = "varlik_silah2.pck"

HEADER, BASE, ALIGN = struct.Struct("<4s5I2Q64x"), 128, 32  # Başlık, dosyaların başladığı yer, dosyaların hizası
Entry = collections.namedtuple("Entry", "name offset size md5 flags")


class Pack:
    """Şifresiz bir .pck dosyası: içindekilerin listesi ve baytları."""

    def __init__(self, path):
        self.path, self.file = path, open(path, "rb")
        magic, version, *self.godot, flags, base, start = HEADER.unpack(self.file.read(HEADER.size))
        if magic != b"GDPC" or version != 4 or flags != 2:
            raise ValueError(f"{path}: beklenmeyen paket biçimi (Godot sürümü değiştiyse paket.py güncellenmeli)")
        self.file.seek(start)
        data = self.file.read()
        count, at, self.entries = struct.unpack_from("<I", data)[0], 4, []
        for _ in range(count):
            size = struct.unpack_from("<I", data, at)[0]
            name = data[at + 4:at + 4 + size].rstrip(b"\0").decode()
            at += 4 + size
            offset, length, md5, mark = struct.unpack_from("<2Q16sI", data, at)
            at += 36
            self.entries.append(Entry(name, offset + base, length, md5, mark))

    def read(self, entry):
        self.file.seek(entry.offset)
        return self.file.read(entry.size)

    def close(self):
        self.file.close()


def write(path, godot, items):
    """items: (ad, bayt okuyan işlev, md5, işaret). Dizin sona yazılır; dizinin SHA-256 özetini döner."""
    table = b""
    with open(path, "wb") as out:
        out.write(b"\0" * BASE)
        for name, read, md5, flags in items:
            out.write(b"\0" * (-out.tell() % ALIGN))
            at, data = out.tell() - BASE, read()
            out.write(data)
            label = name.encode()
            label += b"\0" * (-len(label) % 4)
            table += struct.pack("<I", len(label)) + label + struct.pack("<2Q16sI", at, len(data), md5, flags)
        out.write(b"\0" * (-out.tell() % ALIGN))
        start, table = out.tell(), struct.pack("<I", len(items)) + table
        out.write(table)
        out.seek(0)
        out.write(HEADER.pack(b"GDPC", 4, *godot, 2, BASE, start))
    return hashlib.sha256(table).hexdigest()


def owners(pack):
    """Godot'nun .godot/ altında ürettiği dosyaların hangi varlığa ait olduğu (.import ve .remap dosyalarında yazar)."""
    made = {}
    for entry in pack.entries:
        if entry.name.endswith((".import", ".remap")):
            source = entry.name.rsplit(".", 1)[0]
            made |= {name: source for name in re.findall(r'"res://(\.godot/[^"]+)"', pack.read(entry).decode())}
    return {e.name: made.get(e.name, e.name.removesuffix(".import").removesuffix(".remap")) for e in pack.entries}


def unused(root, links):
    """Ne kodda adı geçen ne de adı geçen bir varlığın bağlı olduğu dosyalar.

    links: her varlığın bağlı olduğu dosyalar (bagimlilik.gd). Kod adları parçalardan kurar ("kum" + "_renk.jpg"); bu
    yüzden dosya adının baştan herhangi bir bölümü koddaki bir yazıda sözcük olarak geçiyorsa dosya kullanılıyor sayılır.
    """
    words = set()
    for source in [*root.glob("Kod/*.cs"), *root.glob("Sahneler/*.tscn"), root / "project.godot"]:
        for text in re.findall(r'"([^"\n]*)"', source.read_text(encoding="utf-8")):
            words |= {word.strip("_") for word in re.findall(r"\w+", text.replace("-", "_"))}

    def named(path):
        parts = path.rsplit("/", 1)[-1].split(".")[0].replace("-", "_").split("_")
        starts = {"_".join(parts[:i + 1]) for i in range(len(parts))}
        return not words.isdisjoint(starts | {s.rstrip("0123456789") for s in starts})

    used, waiting = set(), [path for path in links if named(path)]
    while waiting:
        path = waiting.pop()
        if path not in used:
            used.add(path)
            waiting += links.get(path, [])
    return set(links) - used


def home(source):
    """Varlığın gireceği paketin adı."""
    root, *folders = source.split("/")[:-1] or [""]
    if root != "Varliklar" or not folders:
        return MAIN
    if folders[0] == "silah" and re.split(r"[_.]", source.rsplit("/", 1)[1])[0] not in FIRST_GUNS:
        return MORE_GUNS
    return PACKS.get(folders[0], OTHER)


def split(source, folder, root, links):
    """Dışa aktarılan paketi folder içine böler. Paketlerin boyutlarını ve dışarıda kalan varlıkların boyutlarını döner."""
    pack = Pack(source)
    owner, skip = owners(pack), unused(root, links)
    groups, left = collections.defaultdict(list), collections.Counter()
    for entry in sorted(pack.entries):
        if owner[entry.name] in skip:
            left[owner[entry.name]] += entry.size
        else:
            groups[home(owner[entry.name])].append((entry.name, lambda e=entry: pack.read(e), entry.md5, entry.flags))
    main, stamps = groups.pop(MAIN), {}
    for name in sorted(groups):
        stamps[name] = write(folder / name, pack.godot, groups[name])
    data = json.dumps(stamps, indent=1).encode()
    write(folder / MAIN, pack.godot, sorted([*main, (LIST, lambda: data, hashlib.md5(data).digest(), 0)], key=lambda item: item[0]))
    pack.close()
    return {name: (folder / name).stat().st_size for name in [MAIN, *stamps]}, left
