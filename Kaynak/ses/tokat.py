"""Osmanlı tokadının sesleri: hiçbir kayıt kullanılmaz, hepsi burada hesaplanır.

    python Kaynak/ses/tokat.py [dinleme klasörü]

Varliklar/ses içine yazar: tokat_salla (geniş avucun havayı yarması), tokat_vur (tene inen açık el) ve tokat_duvar (duvara inen el).
Klasör verilirse her sesin tek başına ve savuruşla birlikte (oyundaki gibi) dinlenebilir eşini de oraya koyar, ölçülerini yazdırır.
"""
import os
import sys
import wave

import numpy as np

RATE = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")) + "/"
OUT = "Varliklar/ses/"
LEAD = 0.085  # Vuruş, savuruştan bu kadar sonra duyulur (sn): el ekranda o anda yetişir (Kod/Slap.cs, Contact).

IMPORT = """[remap]

importer="wav"
type="AudioStreamWAV"

[deps]

source_file="res://{path}"

[params]

force/8_bit=false
force/mono=false
force/max_rate=false
force/max_rate_hz=44100
edit/trim=false
edit/normalize=false
edit/loop_mode=0
edit/loop_begin=0
edit/loop_end=-1
compress/mode=2
"""


def clock(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def band(x, low, high, soft=0.35):
    """Yalnız low-high arası (Hz) kalır; kenarlar soft oktavda yumuşakça iner."""
    f = np.fft.rfftfreq(len(x), 1 / RATE).clip(1)
    edge = lambda at: 1 / (1 + np.exp(-(np.log2(f) - np.log2(at)) / soft * 4))
    return np.fft.irfft(np.fft.rfft(x) * edge(low) * (1 - edge(high)), len(x))


def level(x):
    """En gür ses 1 olur."""
    return x / np.abs(x).max()


def fade(x, seconds):
    n = int(seconds * RATE)
    x = x.copy()
    x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2
    return x


def burst(dice, t, at, low, high, fall):
    """at anında bir çırpıda başlayan, fall (sn) içinde sönen gürültü."""
    since = t - at
    return level(band(dice.standard_normal(len(t)), low, high)) * np.where(since < 0, 0, np.exp(-since.clip(0) / fall)) * (1 - np.exp(-since.clip(0) / 0.00015))


def ring(t, at, pitch, fall, drop=0.0):
    """Vurunca sönen tek ses; drop kadar pesleşir."""
    since = (t - at).clip(0)
    return np.where(t < at, 0, np.exp(-since / fall)) * np.sin(2 * np.pi * pitch * (since + drop * fall * (np.exp(-since / fall) - 1)))


def swish(dice, seconds=0.30, top=0.085):
    """Açık elin geçişi: bıçağın ince ıslığı yerine geniş, boğuk bir esinti. En gür yeri elin yetiştiği andır."""
    t = clock(seconds)
    swell = np.where(t < top, (t / top) ** 2.2, np.exp(-((t - top).clip(0) / 0.062) ** 1.3))
    fast = np.where(t < top, t / top, np.exp(-(t - top) / 0.09))  # El hızlandıkça ses tizleşir.
    layers = [(160, 420, 0.42, 0.0), (380, 950, 1.0, 0.35), (900, 2100, 0.85, 0.8), (2000, 5200, 0.30, 1.6)]
    out = sum(level(band(dice.standard_normal(len(t)), low, high)) * share * fast ** power for low, high, share, power in layers)
    flutter = 1 + 0.35 * level(band(dice.standard_normal(len(t)), 18, 70))  # Parmakların arasından geçen hava
    return fade(level(out * swell * flutter) * 0.42, 0.05)


def room(dice, dry, seconds, gain, taps):
    """Kısa yankı: birkaç yakın duvar ve hızla sönen kuyruk. dry: yankılanan ses; dönen yalnız yankıdır."""
    t = clock(seconds)
    tail = band(dice.standard_normal(len(t)), 300, 5200) * np.exp(-t / 0.055) * (1 - np.exp(-t / 0.012))
    answer = tail / np.sqrt((tail ** 2).sum()) * gain
    for at, share in taps:
        answer[int(at * RATE)] += share
    size = len(dry) + len(answer)
    wet = np.fft.irfft(np.fft.rfft(dry, size) * np.fft.rfft(answer, size), size)[:len(dry)]
    return band(wet, 220, 5600)


def slap(dice, seconds=0.46):
    """Tene inen açık el. Önce avuç, bir iki milisaniye sonra parmaklar değer; araya sıkışan hava patlar, ten kısa ve kuru şaklar."""
    t = clock(LEAD + seconds)
    wide = dice.uniform(0.94, 1.07)
    out = burst(dice, t, LEAD, 1300, 10500, 0.0042) * 1.25
    out += burst(dice, t, LEAD, 800 * wide, 3000 * wide, 0.0125) * 1.15
    for _ in range(4):
        out += burst(dice, t, LEAD + dice.uniform(0.0008, 0.0046), 1200, 7500, 0.0022) * dice.uniform(0.35, 0.6)
    crack = out.copy()
    out += ring(t, LEAD, 1130 * wide, 0.0040) * 0.40 + ring(t, LEAD, 640 * wide, 0.0055) * 0.42  # Avucun içindeki hava
    out += ring(t, LEAD, 205 * wide, 0.015, 0.25) * 0.22 + burst(dice, t, LEAD, 90, 420, 0.016) * 0.14  # Gövdeye giden ağırlık
    out = np.tanh(out * 1.9)  # Dolgun ve gür: tepeler ezilir.
    out += room(dice, np.tanh(crack * 1.9), 0.36, 0.115, [(0.019, 0.075), (0.034, 0.060), (0.057, 0.040), (0.088, 0.024)])
    return fade(level(out) * 0.97, 0.10)


def clap(dice, seconds=0.24):
    """Duvara inen el: yankısız, yassı ve boğuk."""
    t = clock(LEAD + seconds)
    wide = dice.uniform(0.95, 1.06)
    out = burst(dice, t, LEAD, 260, 1150, 0.013) + burst(dice, t, LEAD, 1100, 3400, 0.0035) * 0.36
    out += ring(t, LEAD, 330 * wide, 0.012) * 0.5 + ring(t, LEAD, 128 * wide, 0.022, 0.2) * 0.34
    return fade(level(np.tanh(out * 1.4)) * 0.82, 0.08)


SOUNDS = {"tokat_salla": (swish, 3), "tokat_vur": (slap, 3), "tokat_duvar": (clap, 2)}


def save(path, x):
    with wave.open(path, "wb") as f:
        f.setparams((1, 2, RATE, len(x), "NONE", ""))
        f.writeframes((x.clip(-1, 1) * 32767).round().astype("<i2").tobytes())


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    made = {}
    for k, (name, (make, takes)) in enumerate(SOUNDS.items()):
        for i in range(takes):
            path = f"{OUT}{name}_{i + 1}.wav"
            made[f"{name}_{i + 1}"] = x = make(np.random.default_rng(100 * k + i + 7))
            save(ROOT + path, x)
            if not os.path.exists(ROOT + path + ".import"):
                with open(ROOT + path + ".import", "w", encoding="utf-8", newline="\n") as f:
                    f.write(IMPORT.format(path=path))
    if len(sys.argv) < 2:
        return
    os.makedirs(sys.argv[1], exist_ok=True)
    for name, x in made.items():
        save(f"{sys.argv[1]}/{name}.wav", x)
        if "salla" not in name:  # Oyuncunun duyduğu: savuruş ile vuruş birlikte
            whole = np.zeros(max(len(x), RATE // 2))
            whole[:len(x)] += x * 0.9
            air = made["tokat_salla_" + name[-1]]
            whole[:len(air)] += air * 0.35
            save(f"{sys.argv[1]}/oyunda_{name}.wav", level(whole) * 0.97)


if __name__ == "__main__":
    main()
