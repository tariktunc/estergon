"""hazirla.py'nin hazırladığı sürümü GitHub'a yükler. --yayimla yazılmadıkça yalnız ne yapacağını söyler.

    python -X utf8 -I Yayin/yukle.py --depo <klasör>            deneme: hiçbir şey yüklenmez
    python -X utf8 -I Yayin/yukle.py --depo <klasör> --yayimla  gerçekten yayımlar

--depo, depo_hazirla.py'nin kurduğu herkese açık depo klasörüdür; surum.json oradan siteye gider.

Sıra önemlidir: önce dosyalar taslak sürüme yüklenir, sonra sürüm açılır ve bütün bağlantılar denenir, en son
docs/surum.json değişir. Oyunlar güncellemeyi o dosyadan öğrenir; yarım kalan yükleme kimsenin oyununu bozmaz,
komut yeniden çalıştırılınca kaldığı yerden sürer.
"""
import argparse, concurrent.futures, json, pathlib, shutil, subprocess, sys, time, urllib.request

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from denetim import epic_ready
from hazirla import OUT, PAGE, RELEASE, ROOT, Stop, digest, megabytes, number, read_live, read_version

REPO = "tariktunc/estergon"
BATCH, PAUSE = 20, 20  # GitHub dakikada en çok 80 yüklemeye izin verir: 20 saniyede en çok 20 dosya.


def ask(*command):
    """Komutun çıktısı; komut başarısızsa None."""
    done = subprocess.run(command, cwd=ROOT, stdin=subprocess.DEVNULL, capture_output=True)
    return done.stdout.decode("utf-8", "replace").strip() if done.returncode == 0 else None


def do(*command, cwd=ROOT):
    done = subprocess.run(command, cwd=cwd, stdin=subprocess.DEVNULL, capture_output=True)
    if done.returncode:
        raise Stop(f"{' '.join(command[:3])} başarısız:\n{done.stderr.decode('utf-8', 'replace').strip()}")


def rows(info):
    """surum.json'daki bütün bağlantılar: adres, indirilecek boyut, içeriğin özeti ve gzip olup olmadığı."""
    for side in info["platformlar"].values():
        for package in (side[kind] for kind in ("kurulum", "zip") if kind in side):
            yield package["url"], package["boyut"], package["sha256"], False
        for row in side["dosyalar"]:
            yield row["url"], row["indirme"], row["sha256"], row["sikistirma"] == "gzip"


def gather(info, tag):
    """Bu sürümle yüklenecek dosyalar ve özetleri; diskteki hâlleri surum.json ile aynı mı diye bakılır."""
    files = {}
    for url, size, sha, packed in rows(info):
        folder, name = url.rsplit("/", 1)
        if not folder.endswith("/" + tag) or name in files:
            continue
        path = (RELEASE if name.startswith("parca-") else OUT) / name
        if not path.exists() or path.stat().st_size != size:
            raise Stop(f"{name} eksik ya da değişmiş. SurumCikar.cmd dosyasını yeniden çalıştır.")
        own = digest(path)
        if not packed and own != sha:
            raise Stop(f"{name} değişmiş. SurumCikar.cmd dosyasını yeniden çalıştır.")
        files[name] = path, own
    return files


def remote(tag):
    """GitHub'daki sürüm: taslak mı, yüklenmiş dosyalar ve özetleri. Sürüm yoksa None."""
    text = ask("gh", "release", "view", tag, "--repo", REPO, "--json", "isDraft,assets")
    if text is None:
        return None
    data = json.loads(text)
    return data["isDraft"], {a["name"]: a["digest"].removeprefix("sha256:") for a in data["assets"] if a["state"] == "uploaded" and a["digest"]}


def reachable(link):
    """Dosyanın ilk baytını ister; adres çalışıyor ve boyut doğruysa True."""
    url, size, *_ = link
    try:
        with urllib.request.urlopen(urllib.request.Request(url, headers={"Range": "bytes=0-0", "User-Agent": "yayin"}), timeout=60) as answer:
            return int(answer.headers.get("Content-Range", "/-1").rsplit("/", 1)[1]) == size
    except OSError:
        return False


def waiting(have, files):
    """GitHub'da olmayan ya da orada başka içerikle duran dosyalar."""
    return [path for name, (path, own) in files.items() if have.get(name) != own]


def obstacles(info, tag, files, args):
    """Yayımlamadan önce giderilmesi gerekenler."""
    old = read_live()
    if info["surum"] != read_version():
        yield f"Hazırlanan sürüm {info['surum']}, project.godot {read_version()} diyor. SurumCikar.cmd dosyasını yeniden çalıştır."
    if old and number(old["surum"]) >= number(info["surum"]):
        yield f"{old['surum']} zaten yayında. project.godot içindeki config/version numarasını artır."
    if ask("gh", "auth", "status") is None:
        yield "gh ile GitHub'a giriş yapılmamış."
    elif ask("gh", "repo", "view", REPO, "--json", "name") is None:
        yield f"{REPO} deposu yok ya da görünmüyor."
    elif (there := remote(tag)) and not there[0] and waiting(there[1], files):  # Aynıysa yarım kalan yayın sürdürülür.
        yield f"{tag} GitHub'da başka dosyalarla yayımlanmış. project.godot içindeki config/version numarasını artır."
    if pathlib.Path(ask("git", "-C", str(args.depo), "rev-parse", "--show-toplevel") or "/").resolve() != args.depo:
        yield f"Bu klasör bir git deposu değil, surum.json siteye gönderilemez: {args.depo} (--depo ile göster)"
    elif not (ask("git", "-C", str(args.depo), "config", "user.email") or "").endswith("@users.noreply.github.com"):
        yield "git, kayıtlara gerçek e-posta adresini yazacak. Depoda user.email için GitHub'ın noreply adresini ayarla."
    elif ask("git", "-C", str(args.depo), "rev-parse", "--abbrev-ref", "@{upstream}") is None:
        yield "Depo klasörü GitHub'a bağlı değil. Önce orada bir kez: git push -u origin HEAD"
    if epic_ready(OUT / "Estergon/epic.cfg") and not args.epic_herkese_acik:
        yield "Pakette dolu bir epic.cfg var: Epic istemcisinin gizli anahtarı herkese açık olacak. Bunu biliyorsan --epic-herkese-acik ekle."


def upload(info, tag, files, repo):
    print("[1/4] Dosyalar taslak sürüme yükleniyor...")
    if remote(tag) is None:
        do("gh", "release", "create", tag, "--repo", REPO, "--draft", "--title", f"Estergon {info['surum']}", "--notes-file", str(RELEASE / "surum_notu.md"))
    for attempt in range(4):
        todo = waiting((remote(tag) or (True, {}))[1], files)
        if not todo:
            break
        if attempt == 3:
            raise Stop(f"{len(todo)} dosya yüklenemedi. Bağlantını denetleyip komutu yeniden çalıştır; kaldığı yerden sürer.")
        for i in range(0, len(todo), BATCH):
            began = time.monotonic()
            print(f"      {i + 1}-{min(i + BATCH, len(todo))} / {len(todo)}")
            ask("gh", "release", "upload", tag, *map(str, todo[i:i + BATCH]), "--repo", REPO, "--clobber")
            if i + BATCH < len(todo):
                time.sleep(max(0.0, PAUSE - (time.monotonic() - began)))
    print("[2/4] Sürüm açılıyor...")
    do("git", "push", cwd=repo)  # Sürüm etiketi main'in ucuna konur, kaynak önce gitsin. surum.json henüz eskidir; oyunlar bir şey görmez.
    do("gh", "release", "edit", tag, "--repo", REPO, "--draft=false", "--latest")
    print("[3/4] Bütün indirme bağlantıları deneniyor...")
    links = {row[0]: row for row in rows(info)}
    with concurrent.futures.ThreadPoolExecutor(6) as pool:
        broken = [link[0] for link, good in zip(links.values(), pool.map(reachable, links.values())) if not good]
    if broken:
        raise Stop(f"{len(broken)} bağlantı çalışmıyor, ilki: {broken[0]}\nGüncelleme duyurulmadı. Biraz sonra komutu yeniden çalıştır; kaldığı yerden sürer.")
    print("[4/4] Güncelleme duyuruluyor (docs/surum.json)...")
    (repo / PAGE).parent.mkdir(exist_ok=True)
    shutil.copyfile(RELEASE / "surum.json", repo / PAGE)
    do("git", "add", "--", PAGE, cwd=repo)
    if ask("git", "-C", str(repo), "diff", "--cached", "--quiet", "--", PAGE) is None:  # Yarım kalan yayında kayıt hazır olabilir.
        do("git", "commit", "-m", f"Sürüm {info['surum']}", "--", PAGE, cwd=repo)
    do("git", "push", cwd=repo)
    if repo != ROOT:
        shutil.copyfile(RELEASE / "surum.json", ROOT / PAGE)  # Sonraki sürüm neyin değiştiğini buradan bilir.
    print(f"\nYayında: https://github.com/{REPO}/releases/tag/{tag}\nOyunlar birkaç dakika içinde güncellemeyi görür.")


def main():
    parser = argparse.ArgumentParser(description="Hazırlanan sürümü GitHub'a yükler.")
    parser.add_argument("--yayimla", action="store_true", help="gerçekten yükle; yoksa yalnız ne yapılacağı yazılır")
    parser.add_argument("--epic-herkese-acik", action="store_true", help="epic.cfg'nin herkese açık pakette olacağını onayla")
    parser.add_argument("--depo", type=lambda text: pathlib.Path(text).resolve(), default=ROOT, help="herkese açık deponun klasörü")
    args = parser.parse_args()
    if not (RELEASE / "surum.json").exists():
        raise Stop("Hazırlanmış sürüm yok. Önce SurumCikar.cmd dosyasını çalıştır.")
    info = json.loads((RELEASE / "surum.json").read_text(encoding="utf-8"))
    tag = f"v{info['surum']}"
    files = gather(info, tag)
    parts = {name: path.stat().st_size for name, (path, _) in files.items() if name.startswith("parca-")}
    others = {name: path.stat().st_size for name, (path, _) in files.items() if name not in parts}
    print(f"{REPO} deposuna {tag} sürümü: {len(files)} dosya, {megabytes(sum(others.values()) + sum(parts.values()))}")
    for name, size in others.items():
        print(f"  {name}  {megabytes(size)}")
    print(f"  {len(parts)} güncelleme parçası  {megabytes(sum(parts.values()))}")
    print("\nSürüm notu:\n" + "".join(f"  {line}\n" for line in (RELEASE / "surum_notu.md").read_text(encoding="utf-8").splitlines()))
    problems = list(obstacles(info, tag, files, args))
    for problem in problems:
        print(f"EKSİK: {problem}")
    if not args.yayimla:
        print("Bu bir denemeydi, hiçbir şey yüklenmedi. Yayımlamak için: aynı komuta --yayimla ekle.")
    elif problems:
        raise Stop("Önce yukarıdaki eksikleri gider.")
    else:
        upload(info, tag, files, args.depo)


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)  # Çıktı dosyaya yönlense de ilerleme hemen görünsün.
    try:
        main()
    except Stop as problem:
        sys.exit(f"\nHATA: {problem}")
