"""Yayın öncesi denetim: pakette bu bilgisayarın izi, geliştirme dosyası ya da günlük kalmış mı?

Bulunan değerler yazılmaz, yalnız nerede oldukları söylenir. epic.cfg okunmaz.
"""
import os, pathlib, re

from paket import Pack

# Oyunla dağıtılmayacak klasörler ve dosyalar
FOLDERS = ("Kaynak/", "Cikti/", "Test/", "Dagitim/", "Yayin/", "docs/")
FILES = re.compile(r"(^|/)(override\.cfg|epic\.cfg|\.env[^/]*|[^/]+\.(log|pdb|bak|tmp|py|cmd|md))$", re.I)
IMAGES = (".ctex", ".ctexarray")  # Sıkıştırılmış resimlerde yazı olmaz, rastgele baytları yanıltır.

USERS = re.compile(rb"[A-Za-z]:[\\/]{1,2}Users[\\/]")
MAIL = re.compile(rb"[A-Za-z0-9._%+-]{2,64}@[A-Za-z0-9-]{2,63}\.(?:com|net|org|edu|gov|io|dev|info|tr|me|co)\b")

PUBLIC = [text.encode(code) for text in ("tariktunc.github.io", "tariktunc/estergon") for code in ("utf-8", "utf-16-le")]  # Oyunun açık adresleri


def traces(root):
    """Bu bilgisayarı ele veren sözcükler: kullanıcı ve bilgisayar adı, ev klasörü, projenin yeri."""
    names = [os.environ.get("USERNAME", ""), os.environ.get("COMPUTERNAME", ""), str(pathlib.Path.home()), str(root)]
    names += [name.replace("\\", "/") for name in names]
    return {form.encode(code) for name in names if len(name) > 3 for form in (name, name.lower(), name.upper()) for code in ("utf-8", "utf-16-le")}


def inspect(data, names, ours):
    for address in PUBLIC:
        data = data.replace(address, b"")
    if any(name in data for name in names):
        yield "bu bilgisayarın kullanıcı adı ya da klasörü"
    elif USERS.search(data) or USERS.search(data.replace(b"\0", b"")):
        yield "bir kullanıcı klasörünün yolu"
    if ours and MAIL.search(data):  # Godot'nun, Epic'in ve .NET'in kendi dosyalarında yapımcıların açık adresleri var.
        yield "e-posta adresi"


def check(folder, root):
    """folder içindeki oyunu tarar, bulduğu sorunların listesini döner."""
    names, problems = traces(root), []
    for path in sorted(p for p in folder.rglob("*") if p.is_file()):
        name = path.relative_to(folder).as_posix()
        if name == "epic.cfg":
            continue
        if FILES.search(name):
            problems.append(f"{name}: pakete girmemeli")
        if path.suffix != ".pck":
            ours = path.suffix == ".txt" or path.name.startswith("Estergon.") and path.suffix != ".exe"  # exe Godot'nundur
            problems += [f"{name}: {found}" for found in inspect(path.read_bytes(), names, ours)]
            continue
        pack = Pack(path)
        for entry in pack.entries:
            if entry.name.startswith(FOLDERS) or FILES.search(entry.name):
                problems.append(f"{name} içinde {entry.name}: pakete girmemeli")
            if not entry.name.endswith(IMAGES):
                problems += [f"{name} içinde {entry.name}: {found}" for found in inspect(pack.read(entry), names, True)]
        pack.close()
    return problems


def epic_ready(path):
    """Beş Epic bilgisi dolu mu? Değerler okunup saklanmaz, yazılmaz; yalnız satırın boş olmadığına bakılır."""
    with open(path, encoding="utf-8") as file:
        filled = {m[1] for m in (re.match(r"(\w+) *= *\"?[A-Za-z0-9+/_=-]", line) for line in file) if m}
    return {"product_id", "sandbox_id", "deployment_id", "client_id", "client_secret"} <= filled
