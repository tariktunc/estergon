# Estergon

Çöl kasabası Ötüken'de geçen, Türk temalı bir FPS. Estergon, Tuna kıyısındaki Osmanlı kalesinin ve ünlü türkünün adıdır. Tek başına botlara karşı ya da arkadaşlarınla 16 kişiye kadar oynanır. Hesap açmak gerekmez.

**[Oyunu indir](https://tariktunc.github.io/estergon/)** · [Bütün sürümler](https://github.com/tariktunc/estergon/releases)

## Oyun

- **Yurt Kapmaca:** A, B ve C bölgelerini takımınla al ve elinde tut; 200 puana ilk ulaşan kazanır.
- **Alay Savaşı:** İki takım; her vuruş takımına bir puan.
- **Er Meydanı:** Takım yok, herkes tek başına.
- Üç silah: Bozkurt (karabina), Pars (hafif makineli), Doğan (keskin nişancı).
- Aynı ev ağında oda adresiyle, internetten 6 karakterlik oda koduyla oynanır. Ayrı bir sunucu yoktur; odayı kuranın bilgisayarı maçı yönetir.
- Yazılar öz Türkçedir (otağ: oda, alay: takım, pusat: silah). Günlük Türkçe için **AYARLAR → DİL**.

| Tuş | İş |
|---|---|
| WASD / Shift / Boşluk / Ctrl veya C | Yürü / koş / zıpla / eğil |
| Sol tık / sağ tık / R | Ateş / nişan / şarjör |
| 1 / 2 / 3 | Silah seç |
| Tab / Esc | Skor tablosu / menü |

## Kaynaktan derleme

Oynamak için gerekmez; yukarıdaki indirme yeter. Gerekenler: [Godot 4.8](https://godotengine.org/download) (.NET sürümü) ve [.NET 10 SDK](https://dotnet.microsoft.com/download).

1. Depoyu indir: `git clone https://github.com/tariktunc/estergon.git`
2. [EOSG 3.1.0](https://github.com/3ddelano/epic-online-services-godot/releases/tag/3.1.0) sayfasından adı `-windows-` geçen zip'i indir. İçindeki `addons/epic-online-services-godot/bin` klasörünü depodaki aynı yere kopyala.
3. Depo klasöründe çalıştır (`godot` yerine indirdiğin Godot dosyasının yolunu yaz; ilk içe aktarma birkaç dakika sürer):

```
dotnet build
godot --headless --path . --import
godot --path .
```

### Depoda olmayan parçalar

Oyunun birkaç parçası başkalarına ait ve yalnız oyunla birlikte dağıtılabiliyor; bu yüzden burada yoklar. İndirilen oyunda hepsi vardır.

| Eksik | Yokken ne olur | Nereden alınır |
|---|---|---|
| `Varliklar/otuken` içindeki bina parçaları, dokular ve pişmiş ışık | Şehir aynı planla ama düz sıva kutular hâlinde çizilir; oyun oynanır | Fab'deki ücretsiz "Historic Pakistan Street" koleksiyonu (Quixel Megascans), kendi [Fab](https://www.fab.com) hesabınla. Şehri kurma adımları: [Kaynak/otuken/OKU.md](Kaynak/otuken/OKU.md) |
| `addons/epic-online-services-godot/bin` (Epic ve Microsoft'un dosyaları) | Oda kurulamaz ve odaya katılınamaz, aynı evde bile; yalnız botlara karşı oynanır. Godot açılışta eklenti hataları yazar | Yukarıdaki 2. adım |
| `epic.cfg` | İnternetten oynama kapalıdır; aynı ağda oynanır | `epic.ornek.cfg` dosyasını `epic.cfg` adıyla kopyala, kendi [Epic geliştirici](https://dev.epicgames.com/portal) ürününün bilgilerini yaz. Bu dosyayı hiçbir depoya koyma |

`Varliklar/` içindeki öteki dosyalar hazırdır. Onları ham indirmelerden üreten betikler `Kaynak/` klasöründedir; ham dosyalar depoda yoktur, adresleri [Lisanslar.txt](Lisanslar.txt) içinde yazar.

### Testler

Derledikten sonra:

```
godot --headless --path . -- --test=kurallar
godot --headless --path . -- --test=kapmaca
godot --headless --path . -- --test=dil
godot --headless --path . -- --test=botlar --takim=4 --sure=120
python -X utf8 Test/ag_testi.py oda
```

`Oyna.cmd`, `SurumCikar.cmd` ve `ag_testi.py` Godot'yu depo klasörünün yanındaki `Araclar/Godot_4.8/Godot_v4.8-stable_mono_win64/` klasöründe arar.

## macOS

macOS 14 ve yenisi; Apple işlemcili ve Intel Mac'ler (tek paket). Görüntü Apple işlemcide Metal ile, Intel'de MoltenVK (Vulkan) ile çizilir.

**Kurulum.** `Estergon-macOS.zip`'i aç, `Estergon`'yi Uygulamalar'a taşı, bir kez açmayı dene. Uyarıdan sonra Sistem Ayarları → Gizlilik ve Güvenlik → **Yine de Aç**. Oyunda Apple geliştirici onayı (notarization) yoktur; macOS 15'ten beri sağ tık → Aç bu uyarıyı geçmez.

**Windows'tan farkları**
- Eğilme tuşu Ctrl değil **Option**'dır (C her ikisinde de çalışır). Mac'te Ctrl ile sol tık, sağ tık sayılır.
- Pencere ekranı kaplayarak açılır. Retina ekranda üç boyutlu görüntü sınırlı çözünürlükte çizilip büyütülür, yazılar keskin kalır.
- İlk açılışta görüntü kalitesi Orta'dır.
- Ayarlar `~/Library/Application Support/Godot/app_userdata/Estergon` içindedir.

**Paketi hazırlamak (Windows'ta, Mac gerekmez)**
1. Godot 4.8 mono dışa aktarma şablonlarından `macos.zip`'i `Araclar/Godot_4.8/sablonlar/` içine koy.
2. Epic Online Services Godot 3.1.0'ın macOS sürümünden `bin/macos` klasörünü `addons/epic-online-services-godot/bin/` içine koy.
3. `MacSurumCikar.cmd`'yi çalıştır. Sonuç: `Dagitim/Estergon-macOS.zip`.

Zip'i açıp yeniden sıkıştırma ve `.app`'in içine sonradan dosya koyma: çalıştırma izni ve imza bozulur, macOS "hasarlı" der. Eklenecek dosyalar `Dagitim/mac-ek/` klasörüne konur; dışa aktarma sırasında, imzadan önce pakete girer.

**Deneme.** `.github/workflows/mac-dene.yml`, yayımlanan zip'i GitHub'ın Mac makinelerinde açar; imzayı, mimarileri ve testleri denetler, ekran görüntüsünü saklar.

## Lisans ve künye

Kodun bütün hakları saklıdır; okuyabilir ve kendi bilgisayarında derleyebilirsin, başka kullanım için izin iste ([LICENSE](LICENSE)). Modeller, dokular, menü görselleri, yazı tipi ve eklentiler başkalarına aittir ve kendi lisanslarıyla gelir; kimden alındıkları ve neyin değiştirildiği [Lisanslar.txt](Lisanslar.txt) dosyasındadır. Bir parçayı kendi işinde kullanacaksan önce oradaki lisansına bak.

Bu oyunun hiçbir ticari oyunla, burada ya da `Lisanslar.txt` içinde adı geçen kişi ve şirketlerle bağı yoktur; onlar tarafından onaylanmış değildir.
