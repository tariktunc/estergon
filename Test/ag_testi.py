"""İki ya da daha çok oyun kopyasını, araya gecikme ve paket kaybı koyarak birbirine bağlar.

    python Test/ag_testi.py oda        --gecikme 60 --oynama 20 --kayip 3
    python Test/ag_testi.py bombaoda   (bombaların ağ üzerinden atılması, denetimi ve sonradan giren konuk)
    python Test/ag_testi.py takim      (maç sürerken takım değiştirme: istek, kabul, ret)
    python Test/ag_testi.py karakter   (karakter seçimi: maç ortasında giren, değiştiren, yanlış sayı yollayan ve dönen konuk)
    python Test/ag_testi.py yetenekoda (yetenekler: istek, ret, çift ve bayat istek, kalkan, süren T'ye sonradan giren konuk, paket boyu)
    python Test/ag_testi.py yeteneknesne (yerdeki nesneler: sonradan giren konuk, konuğun köpüğü, yavaşlama, ret, kırılma)
    python Test/ag_testi.py yetenekbarlas (ışın keskisi: izinsiz keski, tek vuruş, silah değiştirme, ret, süren T'ye sonradan giren konuk)
    python Test/ag_testi.py yetenekkarmaoda (bütün karakterlerin yetenekleri sürerken giren konuk; herkes yetenek kullanırken paket boyu)
    python Test/ag_testi.py yetenekgozcu (TOLGA ve YAMAN: arkadaş ve rakip konuk; rakibin yeri yalnız hakkı olana gider, sonradan giren, ret)
    python Test/ag_testi.py kalabalik  --kisi 8 --takim 4   (boş yerleri bot doldurur; --tur deathmatch)
    python Test/ag_testi.py bekleyen   (dolu maçta sıra bekleyenler)
    python Test/ag_testi.py yerdeki    (yere düşen silahları iki kişi alıyor)
    python Test/ag_testi.py desen      (silah desenleri iki ekranda da aynı)
    python Test/ag_testi.py kopma      (oda sahibinin oyunu birden kapanırsa)
    python Test/ag_testi.py donma      (oda sahibi sık sık donarken konuk tam hızda ateş eder)
    python Test/ag_testi.py sacma      (pompalı: konuk ile oda sahibi birbirini vurur)
    python Test/ag_testi.py kod        (gerçek Epic odası: kod ne kadar sürede bulunuyor)
    python Test/ag_testi.py oda --internet   (gerçek Epic odası; epic.cfg dolu olmalı, gecikme eklenmez)

Gecikme tek yönlüdür (60 = gidiş dönüş 120 ms). Yalnızca kendi başlattığı kopyaları kapatır.
"""
import argparse, heapq, pathlib, random, re, select, socket, subprocess, sys, threading, time

ROOT = pathlib.Path(__file__).resolve().parent.parent
MAC = sys.platform == "darwin"
GODOT = ROOT.parent / "Araclar/Godot_4.8" / ("Godot_mono.app/Contents/MacOS/Godot" if MAC else "Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe")


class Relay(threading.Thread):
    """Kötü internet taklidi: her paketi geciktirir, sırasını bozar, bazılarını düşürür."""

    def __init__(self, listen, target, delay, jitter, loss):
        super().__init__(daemon=True)
        self.front = self.open(listen)
        self.target, self.delay, self.jitter, self.loss = target, delay, jitter, loss
        self.links, self.queue, self.count, self.sent, self.dropped, self.bytes = {}, [], 0, 0, 0, 0
        self.running = True

    @staticmethod
    def open(port):
        s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        s.setsockopt(socket.SOL_SOCKET, socket.SO_RCVBUF, 1 << 20)
        s.ioctl(socket.SIO_UDP_CONNRESET, False) if hasattr(socket, "SIO_UDP_CONNRESET") else None
        s.bind(("127.0.0.1", port))
        s.setblocking(False)
        return s

    def push(self, sock, data, to):
        if random.random() < self.loss:
            self.dropped += 1
            return
        self.count += 1
        due = time.perf_counter() + max(0.0, random.gauss(self.delay, self.jitter / 2))
        heapq.heappush(self.queue, (due, self.count, sock, data, to))

    def run(self):
        while self.running:
            wait = max(0.0, min(0.002, self.queue[0][0] - time.perf_counter())) if self.queue else 0.002
            for s in select.select([self.front, *self.links.values()], [], [], wait)[0]:
                for _ in range(200):
                    try:
                        data, addr = s.recvfrom(4096)
                    except (BlockingIOError, ConnectionResetError):
                        break
                    if s is self.front:
                        back = self.links.get(addr) or self.links.setdefault(addr, self.open(0))
                        self.push(back, data, self.target)
                    else:
                        self.push(self.front, data, next(a for a, b in self.links.items() if b is s))
            now = time.perf_counter()
            while self.queue and self.queue[0][0] <= now:
                _, _, sock, data, to = heapq.heappop(self.queue)
                self.sent += 1
                self.bytes += len(data)
                try:
                    sock.sendto(data, to)
                except OSError:
                    pass


GAME = None  # --oyun ile verilen, dışa aktarılmış oyun (.exe ya da Estergon.app/Contents/MacOS/Estergon)


def start(log, *args):
    # Ekran çıktısı okunur: yayın sürümü kayıt dosyasını ancak kapanırken yazar.
    command = [GAME, "--headless"] if GAME else [str(GODOT), "--headless", "--path", str(ROOT)]
    if GAME and MAC: command = ["script", "-q", "/dev/null", *command]  # Yayın sürümü dosyaya giden çıktıyı biriktirir; uçbirim sanınca hemen yazar.
    folder = pathlib.Path(GAME).parent if GAME else ROOT
    return subprocess.Popen([*command, "--", *args], stdin=subprocess.DEVNULL, stdout=open(log, "w", encoding="utf-8"), stderr=subprocess.STDOUT, cwd=folder)


def text(log):
    return pathlib.Path(log).read_text(encoding="utf-8", errors="replace") if pathlib.Path(log).exists() else ""


def main():
    p = argparse.ArgumentParser()
    p.add_argument("senaryo", choices=["oda", "takim", "karakter", "yetenekoda", "yetenektoygaroda", "yeteneknesne", "yetenekbarlas", "yetenekkarmaoda", "yetenekgozcu", "bombaoda", "kalabalik", "bekleyen", "yerdeki", "desen", "kopma", "donma", "sacma", "kod"])
    p.add_argument("--gecikme", type=float, default=60)
    p.add_argument("--oynama", type=float, default=20)
    p.add_argument("--kayip", type=float, default=3)
    p.add_argument("--kisi", type=int, default=4)
    p.add_argument("--takim", type=int, default=4, help="kalabalik: bir takımdaki asker sayısı")
    p.add_argument("--tur", choices=["kapmaca", "deathmatch"], default="kapmaca", help="kalabalik: oyun türü")
    p.add_argument("--kapi", type=int, default=7800)
    p.add_argument("--sure", type=float, default=240, help="takılan oyunu kapatma süresi; denemelerin kendi süreleri oyun karesiyle sayılır, yüklü bilgisayarda uzar")
    p.add_argument("--oyun", help="proje yerine dışa aktarılmış oyunla dene")
    p.add_argument("--internet", action="store_true", help="yerel ağ yerine gerçek Epic odası ve oda kodu")
    p.add_argument("--yeteneksiz", action="store_true", help="öbür senaryolarda yetenekleri kapatır")
    p.add_argument("--yanlis", action="store_true", help="kod senaryosunda yanlış kodu da dene")
    a = p.parse_args()
    if a.internet and a.senaryo not in ("oda", "kod"): p.error("--internet yalnız oda ve kod senaryolarında var")
    if a.senaryo == "kod": a.internet = True
    epic = [*(["--internet"] if a.internet else []), *(["--yeteneksiz"] if a.yeteneksiz else [])]
    global GAME
    GAME = a.oyun and str(pathlib.Path(a.oyun).resolve())
    folder = ROOT / "Cikti"
    folder.mkdir(exist_ok=True)
    logs = [folder / f"ag_{a.senaryo}_{a.kapi}_kurucu.log"]
    games = [start(logs[0], f"--test={a.senaryo}", "--rol=kurucu", "--ad=Kurucu", f"--kisi={a.kisi}", f"--takim={a.takim}", f"--tur={a.tur}", *epic)]
    began, relay = time.time(), None
    try:
        if a.senaryo == "kod":  # Konuk önceden hazır bekler, kodu kurucunun kaydından okur.
            logs.append(folder / f"ag_kod_{a.kapi}_konuk1.log")
            games.append(start(logs[-1], "--test=kod", "--rol=konuk", f"--kayit={logs[0]}", *(["--yanlis"] if a.yanlis else [])))
        while a.senaryo != "kod" and not (m := re.search(r"VERI oda (\S+)", text(logs[0]))):
            if time.time() - began > 40 or games[0].poll() is not None:
                print(text(logs[0])[-1500:])
                sys.exit("oda açılamadı")
            time.sleep(0.1)
        if not a.internet:
            port = int(m[1].split(":")[1]) if ":" in m[1] else 7777
            relay = Relay(a.kapi, ("127.0.0.1", port), a.gecikme / 1000, a.oynama / 1000, a.kayip / 100)
            relay.start()
        count = {"oda": 1, "takim": 1, "karakter": 1, "yetenekoda": 1, "yetenektoygaroda": 1, "yeteneknesne": 1, "yetenekbarlas": 1, "yetenekkarmaoda": 1, "yetenekgozcu": 2, "bombaoda": 1, "yerdeki": 1, "desen": 1, "kopma": 1, "donma": 1, "sacma": 1, "kod": 0, "bekleyen": 3}.get(a.senaryo, a.kisi - 1)
        for i in range(count):
            logs.append(folder / f"ag_{a.senaryo}_{a.kapi}_konuk{i + 1}.log")
            games.append(start(logs[-1], f"--test={a.senaryo}", "--rol=konuk", f"--ad={'Konuk1' if a.senaryo == 'oda' else 'AyniUzunAdlar1'}", f"--sira={i + 1}", f"--adres={m[1] if a.internet else f'127.0.0.1:{a.kapi}'}", f"--kisi={a.kisi}", *epic))
        while any(g.poll() is None for g in games) and time.time() - began < a.sure:
            time.sleep(0.2)
    finally:
        for g in games:
            if g.poll() is None:
                print(f"süre doldu, {g.pid} kapatılıyor")
                if MAC: g.kill()
                else: subprocess.run(["taskkill", "/T", "/F", "/PID", str(g.pid)], capture_output=True)
        if relay: relay.running = False

    checked = games[1:] if a.senaryo == "kopma" else games  # Çöken kurucu bilerek hatalı kapanır.
    ok = all(g.poll() == 0 for g in checked)
    for log in logs:
        print(f"--- {log.stem}")
        print("\n".join(l[:230] for l in text(log).splitlines() if re.match(r"\[|  \S|SONUÇ|ERROR|SCRIPT", l) and "leaked" not in l and "still in use" not in l and "   at" not in l)[:6000])
    results = {re.search(r"VERI sonuc (.+)", text(l))[1].strip() for l in logs if "VERI sonuc" in text(l)}
    if a.senaryo == "kalabalik":
        missing = [l.stem for l in logs if "VERI sonuc" not in text(l)]
        same = len(results) == 1 and not missing
        ok &= same
        if missing: print("[HATA] maçı bitiremeyen oyun var, skor tablosu yok:", ", ".join(missing))
        if results: print("[+] skor tabloları aynı:" if len(results) == 1 else "[HATA] skor tabloları farklı:", *results, sep="\n  ")
    seconds = time.time() - began
    print(f"bağlantı: gerçek Epic odası; {seconds:.0f} sn" if a.internet else f"bağlantı: {a.gecikme:.0f}±{a.oynama:.0f} ms tek yön, %{a.kayip:g} kayıp; {relay.sent} paket, {relay.dropped} düştü, {relay.bytes / seconds / 1024:.0f} KB/sn; {seconds:.0f} sn")
    print("AĞ TESTİ:", "TAMAM" if ok else "HATA")
    sys.exit(0 if ok else 1)


main()
