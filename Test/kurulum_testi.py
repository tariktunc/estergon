"""Kurulum dosyasını dener: kur, güncelleme taklidi, üstüne kur, kaldır. Geride kalan dosya, kısayol ve kayıt aranır.

    python -X utf8 -I Test/kurulum_testi.py                          küçük, sahte bir oyunla (yarım dakika)
    python -X utf8 -I Test/kurulum_testi.py --oyun Dagitim/Estergon  gerçek oyun klasörüyle (epic.cfg kopyalanmaz)

Kısayollar, ayarlar ve Windows'taki kayıt denemeye özeldir: bilgisayarda kurulu olan oyuna ve ayarlarına dokunulmaz.
Oyun açılmaz. Çalışan oyunun yerine Windows'un ping.exe'si konur.
"""
import argparse, os, pathlib, shutil, subprocess, sys, tempfile, time, uuid, winreg

ROOT = pathlib.Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "Yayin"))
import hazirla

SILENT = ["/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART"]
PING = pathlib.Path(os.environ["SystemRoot"], "System32/ping.exe")
bad = 0


def check(good, what):
    global bad
    bad += not good
    print(("  tamam  " if good else "  HATA   ") + what)


def write(path, text="x"):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


def tree(folder):
    return sorted(p.relative_to(folder).as_posix() for p in folder.rglob("*") if p.is_file()) if folder.exists() else []


def marked(folder):
    """İnternetten geldi işareti (Zone.Identifier) taşıyan dosyalar."""
    found = []
    for path in folder.rglob("*"):
        if path.is_file():
            try:
                open(f"{path}:Zone.Identifier", "rb").close()
                found.append(path.name)
            except OSError:
                pass
    return found


def shortcut(path):
    script = "$s = (New-Object -ComObject WScript.Shell).CreateShortcut($env:LNK); $s.TargetPath; $s.WorkingDirectory"
    done = subprocess.run(["powershell", "-NoProfile", "-Command", script], env=os.environ | {"LNK": str(path)}, capture_output=True, text=True)
    return [pathlib.Path(line) for line in done.stdout.split("\n") if line.strip()]


def link(path, target):
    script = "$s = (New-Object -ComObject WScript.Shell).CreateShortcut($env:LNK); $s.TargetPath = $env:HEDEF; $s.Save()"
    path.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["powershell", "-NoProfile", "-Command", script], env=os.environ | {"LNK": str(path), "HEDEF": str(target)}, check=True)


def entry(app_id):
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, rf"Software\Microsoft\Windows\CurrentVersion\Uninstall\{{{app_id}}}_is1") as key:
            return {name: value for name, value, _ in (winreg.EnumValue(key, i) for i in range(winreg.QueryInfoKey(key)[1]))}
    except FileNotFoundError:
        return None


def finish(app):
    """Kaldırma programı kendini geçici klasöre kopyalayıp sürer; kendi dosyasını silmesi bitti demek değildir.
    Kurulumla ilgili klasörlerde bir saniye hiçbir şey değişmeyene dek beklenir."""
    done = subprocess.run([app / "unins000.exe", *SILENT]).returncode
    root, last, still = app.parent.parent, None, 0
    for _ in range(300):
        now = sorted(str(path) for path in root.rglob("*"))
        still = still + 1 if now == last and (done or not (app / "unins000.exe").exists()) else 0
        if still == 10:
            break
        last = now
        time.sleep(0.1)
    return done


def fake_game(folder, version, files):
    shutil.rmtree(folder, ignore_errors=True)
    folder.mkdir(parents=True)
    shutil.copyfile(PING, folder / "Estergon.exe")
    for name in files:
        write(folder / name, f"{name} {version}")
    hazirla.write_list(folder)


def main():
    parser = argparse.ArgumentParser(description="Kurulum dosyasını dener.")
    parser.add_argument("--oyun", type=pathlib.Path, help="denenecek oyun klasörü")
    parser.add_argument("--klasor", type=pathlib.Path, help="geçici dosyaların yeri; bitince silinir")
    parser.add_argument("--hizli", action="store_true", help="sıkıştırmadan paketle")
    args = parser.parse_args()
    base = pathlib.Path(tempfile.mkdtemp(prefix="estergon-kurulum-", dir=args.klasor))
    app, desktop, programs, data = base / "Programs/Estergon", base / "Masaüstü", base / "Başlat", base / "app_userdata"
    app_id = str(uuid.uuid4()).upper()
    own = {"Id": app_id, "Desktop": desktop, "Programs": programs, "UserData": data} | ({"Packing": "none"} if args.hizli else {})
    files = ["Estergon.pck", "varlik_doku.pck", "varlik_eski.pck", "Lisanslar.txt", "data_Estergon_windows_x86_64/a.dll"]
    try:
        print("Kurulum dosyaları hazırlanıyor...")
        art = hazirla.draw_art(base / "resim")
        game = base / "oyun1"
        if args.oyun:
            shutil.copytree(args.oyun, game, ignore=shutil.ignore_patterns("epic.cfg"))
            write(game / "varlik_eski.pck")
            hazirla.write_list(game)
        else:
            fake_game(game, 1, files)
        began = time.monotonic()
        first = hazirla.make_setup(game, base / "kurulum1/Estergon-Kurulum.exe", "0.5.0", art, own)
        print(f"  {hazirla.megabytes(first.stat().st_size)}, {time.monotonic() - began:.0f} sn")
        pathlib.Path(f"{first}:Zone.Identifier").write_text("[ZoneTransfer]\nZoneId=3\n")  # İnternetten inmiş gibi

        print("Kurma")
        began = time.monotonic()
        code = subprocess.run([first, *SILENT, f"/DIR={app}", f"/LOG={base / 'kur.txt'}"]).returncode
        print(f"  {time.monotonic() - began:.0f} sn")
        check(code == 0, f"kuruldu ({code})")
        check([f for f in tree(app) if not f.startswith("unins000.")] == tree(game), "klasördeki dosyalar paketle aynı")
        check(not marked(app), "kurulan dosyalarda internetten geldi işareti yok")
        links = [desktop / "Estergon.lnk", programs / "Estergon/Estergon.lnk"]
        check(all(shortcut(link) == [app / "Estergon.exe", app] for link in links), "masaüstü ve Başlat kısayolları Estergon.exe'yi açıyor")
        remove = shortcut(programs / "Estergon/Estergon’u kaldır.lnk")
        check(remove[:1] == [app / "unins000.exe"], "Başlat menüsünde kaldırma kısayolu var")
        row = entry(app_id) or {}
        check((row.get("DisplayName"), row.get("Publisher")) == ("Estergon", "Estergon") and "DisplayVersion" not in row and row.get("EstimatedSize", 0) > 0, "Windows'un uygulama listesinde görünüyor")

        print("Üstüne kurma")
        write(app / "guncelleme/hazir.json", "{}")  # Yerine konmamış eski güncelleme
        write(app / "varlik_yeni.pck")  # Oyunun kendi güncellemesiyle gelen dosya
        for name in ("KokBori.exe", "KokBori.pck", "KasabaCephesi.exe", "data_KasabaCephesi_windows_x86_64/KasabaCephesi.dll", "data_KasabaCephesi_windows_x86_64/createdump.exe"):
            write(app / name)  # Eski adlı sürümden kalanlar
        old_links = [desktop / "Kök Böri.lnk", programs / "KasabaCephesi.lnk"]
        link(old_links[0], app / "KokBori.exe")
        link(old_links[1], base / "eski/KasabaCephesi.exe")
        link(desktop / "Başka oyun.lnk", PING)
        hazirla.write_list(app, skip=("unins000.", "guncelleme/", "KokBori", "KasabaCephesi", "data_KasabaCephesi"))
        if args.oyun:
            second, expected = first, tree(game)
        else:
            fake_game(base / "oyun2", 2, [f for f in files if f != "varlik_eski.pck"])
            second, expected = hazirla.make_setup(base / "oyun2", base / "kurulum2/Estergon-Kurulum.exe", "0.5.1", art, own), tree(base / "oyun2")
        code = subprocess.run([second, *SILENT, f"/LOG={base / 'ustune.txt'}"]).returncode
        check(code == 0, f"klasör sorulmadan eskisinin üstüne kuruldu ({code})")
        check([f for f in tree(app) if not f.startswith("unins000.")] == expected, "eski sürümden dosya ve yarım güncelleme kalmadı")
        check(not (app / "data_KasabaCephesi_windows_x86_64").exists(), "eski adlı klasör silindi")
        check(not any(old.exists() for old in old_links) and (desktop / "Başka oyun.lnk").exists(), "eski adlı kısayollar gitti, başka kısayola dokunulmadı")
        (desktop / "Başka oyun.lnk").unlink()

        if not args.oyun:
            print("Oyun açıkken")
            running = subprocess.Popen([app / "Estergon.exe", "-n", "60", "127.0.0.1"], stdout=subprocess.DEVNULL)
            time.sleep(0.5)
            before = tree(app)
            code = subprocess.run([second, *SILENT]).returncode
            check(code != 0 and tree(app) == before, f"kurulum başlamıyor ({code})")
            code = subprocess.run([app / "unins000.exe", *SILENT]).returncode
            time.sleep(1)
            check(tree(app) == before and entry(app_id) is not None, f"kaldırma başlamıyor ({code})")
            running.kill()
            running.wait()

        print("Kaldırma")
        write(app / "varlik_yeni.pck")
        write(app / "yeni/alt/dosya.dll")
        hazirla.write_list(app, skip=("unins000.",))
        with open(app / "dosyalar.txt", "a", encoding="utf-8") as listing:  # Bozuk liste klasörün dışına çıkamamalı.
            listing.write(f"../disarida.txt\nyeni/../../disarida.txt\n{base / 'disarida.txt'}\n")
        write(app / "guncelleme/eski/1/Estergon.pck")
        write(app / "benim-notum.txt")
        write(base / "Programs/disarida.txt")
        write(base / "disarida.txt")
        for name in ("Estergon/ayarlar.cfg", "Estergon/logs/godot.log", "Estergon/eosg-cache/a/b", "Kök Böri/ayarlar.cfg", "Kök Böri/shader_cache/x/y", "Kasaba Cephesi/ayarlar.cfg", "Kasaba Cephesi/benim.txt", "Başka Oyun/ayarlar.cfg"):
            write(data / name)
        code = finish(app)
        check(code == 0, f"kaldırıldı ({code})")
        check(tree(app) == ["benim-notum.txt"], f"oyunun bütün dosyaları gitti, oyuncunun kendi dosyası kaldı {tree(app)[:5]}")
        check((base / "Programs/disarida.txt").exists() and (base / "disarida.txt").exists(), "klasörün dışına dokunulmadı")
        check(tree(data) == ["Başka Oyun/ayarlar.cfg", "Kasaba Cephesi/benim.txt"], f"ayarlar, günlükler ve önbellek silindi, başka oyunlarınki kaldı {tree(data)}")
        check(not tree(desktop) and not (programs / "Estergon").exists(), "kısayol kalmadı")
        check(entry(app_id) is None, "Windows'un uygulama listesinden çıktı")

        shutil.rmtree(app)
        shutil.rmtree(data)
        subprocess.run([first, *SILENT, f"/DIR={app}", "/TASKS="])
        check(app.exists() and not (desktop / "Estergon.lnk").exists(), "kutu işaretsizken masaüstüne kısayol konmuyor")
        finish(app)
        check(not app.exists(), "başka dosya yokken klasörün kendisi de siliniyor")
    finally:
        if entry(app_id):
            finish(app)
        shutil.rmtree(base, ignore_errors=True)
    print("SONUÇ: TAMAM" if not bad else f"SONUÇ: {bad} HATA")
    return bad > 0


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    sys.exit(main())
