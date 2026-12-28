# Estergon

2045 yılında geçen, Türkçe bir birinci şahıs nişancı oyunu. Tek başına botlara karşı ya da oda koduyla arkadaşlarınla, 16 kişiye kadar oynanır. Ücretsizdir, hesap açmak gerekmez.

**[Oyunu indir](https://tariktunc.github.io/estergon/)** · [Bütün sürümler](https://github.com/tariktunc/estergon/releases)

## Kurulum

64 bit Windows 10 ya da 11 ve Vulkan destekleyen bir ekran kartı gerekir. Windows sürümünü Mac'te hazırlıyoruz; son sürümleri Windows'ta kendimiz açmadık, sorun görürsen bize yaz.

1. [Oyunun sayfasından](https://tariktunc.github.io/estergon/) `Estergon-Kurulum.exe` dosyasını indir.
2. Aç, **Kur**'a bas. Yönetici izni istemez.
3. Oyunu masaüstündeki ya da Başlat menüsündeki **Estergon**'dan aç.

Oyun her açılışta yeni sürüme bakar ve yalnız değişen dosyaları indirir. Kaldırmak için Başlat menüsündeki **Estergon'u kaldır**'a bas; ayarların ve kayıtların da silinir.

**Windows uyarı verebilir.** Oyunun ücretli dijital imzası yok; bu yüzden ilk açılışta "Windows bilgisayarınızı korudu" yazısı çıkabilir. Bu yazı dosyanın ne zararlı ne de temiz olduğunu söyler. Önce dosyanın SHA-256 değerini sayfadakiyle karşılaştır:

```
Get-FileHash "$HOME\Downloads\Estergon-Kurulum.exe"
```

Aynıysa ve bize güveniyorsan **Ek bilgi**, sonra **Yine de çalıştır** de. Farklıysa ya da dosya başka yerden geldiyse açma.

**macOS sürümü tek bir Mac'te denendi** (Apple M2, macOS 27.2.1). Intel işlemcili bir Mac'te denenmedi. Ayrıntısı [aşağıda](#macos).

## Oyun

Üç harita var, üçünün de üstü açık, A ile B adında iki bölgesi var:

- **BOZKIR:** bozkırın ortasında bir güneş enerjisi yerleşkesi
- **MARMARA:** deniz kıyısında beyaz bir mahalle
- **TOROS:** dağ geçidinde bir hızlı tren garı, iki uzun yolu var

Üç oyun türü var:

- **Yurt Kapmaca** (bölge kapmaca): A ve B bölgelerini takımınla al, elinde tut. Tuttuğunuz her bölge 2 saniyede 1, her öldürme de 1 puan getirir; 200 puana ilk ulaşan kazanır.
- **Alay Savaşı** (takım savaşı): İki takım; her öldürme takıma 1 puan.
- **Er Meydanı** (Deathmatch): Takım yok, herkes tek başına.

Boş yerleri botlar doldurur: kolay, orta ya da çetin.

## Tuşlar

| Tuş | İş |
|---|---|
| W A S D | Yürü |
| Shift / Boşluk | Sessiz ilerle / zıpla |
| Ctrl / C | Eğil / kay |
| Sol tık / sağ tık / V | Ateş / nişan / şarjör |
| 1 / 2 / 3 | Ana silah / tabanca / bıçak |
| 4 / G | Bomba, yeniden basınca sıradaki / seçili bombayı at |
| Q / tekerlek | Önceki silah / sıradaki silah |
| E / R / T | Karakterinin yetenekleri; T, sen oynadıkça dolar |
| B / F | Silah ve bıçak seç / yerden silah al |
| M / Tab | Büyük harita / skor tablosu |
| L | Takım değiştir |
| Esc | Menü ve ayarlar |

## Karakterler ve yetenekler

2039 kışında büyük bir fırtına şehrin elektriğini yedi gece kesti, kapanan bir tünelde yirmi altı kişi kaldı. Onları kurtaran ekip her yıl talimde buluşur. Karakterini üst menüdeki **YİĞİT** (karakter) ekranında seçersin; aynı karakteri birkaç kişi seçebilir. Uzun hikâyeleri o ekrandaki **HİKÂYESİ** düğmesindedir.

| Karakter | Kim | E | R | T |
|---|---|---|---|---|
| ÇERİ | Karanlıkta çay taşıyan çocuk, şimdi ekibin en çok çağrılanı | SARGI: kendini ve yakındaki arkadaşını iyileştirir | DÜDÜK: çevrendekilerle hızlanırsın | SEMAVER: yanında duran iyileşir |
| TOLGA | Karanlığa bakmayı bir elektrik direğinin tepesinde öğrendi | DÖRT GÖZ: duvar ardında koşan ya da ateş eden rakibi gösterir | ÇINGIRAK: gürültüyle yaklaşan rakibi gösterir | TAN VAKTİ: üç dalga, koşan ya da ateş eden rakibi gösterir |
| YAMAN | Düğün davulcusuydu; tünelin kapısını kulağıyla buldu | YANKI: olmadığın yerden ses gelir | KULAK: gürültünün yerini görürsün | GÜMBÜRTÜ: çevrendeki rakip yavaşlar, yetenek kullanamaz |
| TUNGA | Otuz yıllık itfaiyeci; ağır kapıyı omzuyla tuttu | OMUZ ZIRHI: kısa süre ek zırh | KÖPÜK: içine giren rakip koşamaz | KALE: sana büyük, yakın arkadaşlarına küçük kalkan |
| BARLAS | Metal kesmek için yapıldı, şakaları yarım saniye geç anlar | IŞIN KESKİSİ: hızlanır, kalkansız rakibi tek vuruşta düşürürsün | SAVURMA: önden gelen mermi zayıflar | TAM GÜÇ: ışın uzar, önden gelen mermi zayıflar |
| TOYGAR | Tünelden sırtta çıktı, o gün bugündür yerinde durmaz | SEKİŞ: yürüdüğün yöne fırlarsın | SESSİZ AYAK: koşarken duyulmazsın | KANAT: en çok üç kez fırlarsın |
| ALPAGUT | Eskimez, yalnız parça değiştirir | ONARIM: bir kor yakar, iyileşirsin | KIZIŞMA: bir kor yakar, hızlanır ve sert vurursun | HARLAMA: kızışırsın, rakip düşürdükçe iyileşirsin |

- E ve R kullanılınca bir süre dinlenir. ALPAGUT'ta ikisi de rakip düşürdükçe gelen korla çalışır.
- T sen oynadıkça dolar ve uzaktan duyulur. Ölünce dolan kısım durur.
- Herkesin canı 100'dür. Hız, dayanıklılık ve vuruş karaktere göre biraz değişir.
- Shift ile sessiz ilerleyeni ya da duranı TOLGA ile YAMAN göremez; ateş edersen görürler. Yarasını sararken vurulan iyileşemez.
- Botlar karakterini rastgele alır, yeteneklerini kullanır.

## Silahlar

| Ana silah | Türü | Şarjör | Nerede iyi |
|---|---|---|---|
| MEHMETÇİK | Yerli tüfek | 20 | Sert mermi, uzakta da güçlü |
| BOZKURT | Karabina | 30 | Her uzaklıkta dengeli |
| PARS | Hafif makineli | 32 | Hızlı, yakında güçlü |
| DOĞAN | Keskin nişancı | 5 | Uzakta tek atış yeter |
| KARTAL | Tüfek | 20 | Yavaş, uzakta sert vurur |
| ARSLAN | Pompalı | 6 | Burun buruna tek atış |
| ŞAHİ | Makineli tüfek | 100 | Ağır, bol atışlı |
| BAYKUŞ | Tüfek | 20 | Susturuculu, az mermi |
| VAŞAK | Tüfek | 30 | Yarı dürbünlü, orta mesafe |
| ÇAKAL | Tüfek | 35 | Hafif, bol mermi |
| ŞAHİN | Tüfek | 30 | Karabina, hızlı atar |
| TURNA | Tüfek | 25 | Çok hızlı, kısa atış ister |
| LAÇİN | Tüfek | 30 | Dürbünlü, uzakta dengeli |
| ÇEVİK | Hafif makineli | 35 | Uzakta gücünü korur |
| TAZI | Yerli hafif makineli | 30 | Yakında çok sert |
| ARI | Hafif makineli | 28 | En hafif, çok hızlı atar |
| KARAKULAK | Yerli hafif makineli | 30 | Orta mesafeye de yeter |
| GÖLGE | Hafif makineli | 25 | Susturuculu, hafif |
| TUFAN | Yerli keskin nişancı | 10 | En ağır, gövdede hep tek |
| ŞİMŞEK | Keskin nişancı | 10 | Hafif nişancı, gövdede iki |
| YILDIRIM | Keskin nişancı | 8 | Ağır nişancı, tek atış |
| AKINCI | Keskin nişancı | 10 | Yarı otomatik, çok ağır |
| SİPAHİ | Keskin nişancı | 20 | Yarı otomatik, bol mermi |
| TOKMAK | Yerli pompalı | 5 | Şarjörlü, seri atar |
| BALTA | Yerli pompalı | 5 | Hafif, yakında çok sert |
| KOÇBAŞI | Pompalı | 8 | Dar saçar, uzağa gider |
| GÜRZ | Pompalı | 7 | Seri atar, iki atış ister |
| TOPUZ | Pompalı | 2 | Çifte: iki fişek, burun buruna |
| BALYEMEZ | Makineli tüfek | 100 | Çok ağır, uzağa da sert |

| Tabanca | Türü | Şarjör | Özelliği |
|---|---|---|---|
| ATMACA | Tabanca | 15 | Dengeli |
| KUZGUN | Tabanca | 13 | Uzakta da gücünü korur |
| BALABAN | Tabanca | 7 | Ağır, yakında kafadan tek mermi |
| DEMİR | Tabanca | 12 | Otomatik, şarjörü çabuk biter |
| ŞAHBAZ | Yerli tabanca | 18 | Bol mermi, çabuk çekilir |
| ALTIPATLAR | Tabanca | 6 | Altı fişek, yavaş ve çok sert |
| ÇAVUŞ | Tabanca | 13 | Yakında üç mermi yeter |

Silahlara beş desenden biri giydirilir: TURKUAZ, AY YILDIZ, KİLİM, NEON, KARBON. Desen yalnız görünüştür.

Herkesin yanında bir tabanca, bıçak ve birer el, flaş, yanıcı ve sis bombası olur. Bıçağın dört görünüşü vardır: KLASİK, KELEBEK, PALA ve ÇAKI. İstersen bıçağın yerine TOKAT seçersin: Osmanlı tokadı önden de tek vuruşta öldürür.

## Arkadaşınla oynama

1. **OTAĞ KUR**'a (oda kur) bas, haritayı ve türü seç, **İNTERNETTEN OYNA** de.
2. Ekrandaki 6 karakterlik kodu arkadaşına yolla. O da **OTAĞA KATIL** (odaya katıl) ekranına yazıp **KATIL**'a basar.
3. Herkes gelince **BAŞLAT**'a bas.

Aynı evdeyseniz internet gerekmez: **AYNI EV / AYNI AĞ** seçeneğiyle oda kur, arkadaşın kod yerine ekrandaki adresi yazsın.

Ayrı bir sunucu yoktur; maçı odayı kuranın bilgisayarı yönetir. İnternetten oynarken Epic Online Services kullanılır, giriş anonimdir. Herkesin sürümü aynı olmalıdır.

Oyundaki yazılar öz Türkçedir (otağ: oda, alay: takım, yurt: bölge, pusat: silah). Günlük Türkçe için **AYARLAR → DİL → TÜRKÇE**.

## Sorun bildirme

1. Oyunu yeniden aç. **AYARLAR** ekranında **AKSAKLIK KAYDI** (hata kaydı) satırında **GÖSTER**'e bas.
2. [Yeni kayıt aç](https://github.com/tariktunc/estergon/issues/new), ne yaparken ne olduğunu yaz.
3. Açılan klasörde seçili gelen `estergon-kayit.txt` dosyasını ekle. İçinde adın, adresin ya da oda kodun yazmaz; işlemcinin ve ekran kartının adı yazar. GitHub'daki kayıtları herkes görür.

Oyun eksik ya da bozuk görünüyorsa önce **AYARLAR → DOSYALARI DOĞRULA**'yı dene.

## Kaynaktan derleme

Oynamak için gerekmez; yukarıdaki indirme yeter. Gerekenler: [Godot 4.8](https://godotengine.org/download) (.NET sürümü) ve [.NET 10 SDK](https://dotnet.microsoft.com/download).

1. Depoyu indir: `git clone https://github.com/tariktunc/estergon.git`
2. [EOSG 3.1.0](https://github.com/3ddelano/epic-online-services-godot/releases/tag/3.1.0) sayfasından bilgisayarına uygun zip'i indir: Windows için adı `-windows-`, Mac için `-macos-` geçen. İçindeki `addons/epic-online-services-godot/bin` klasörünü depodaki aynı yere kopyala.
3. Depo klasöründe çalıştır (`godot` yerine indirdiğin Godot dosyasının yolunu yaz; ilk içe aktarma uzun sürer: bir Apple M2'de 20 dakika. Depo ve hazırlanan dosyalar yaklaşık 1,5 GB yer tutar):

```
dotnet build
godot --headless --path . --import
godot --path .
```

### Mac'te geliştirme

Apple işlemcili Mac içindir. Hiçbir şey sisteme kurulmaz; araçlar depo klasörünün **yanındaki** `Araclar/` klasöründe durur:

| Nereye | Ne |
|---|---|
| `Araclar/Godot_4.8/Godot_mono.app` | [Godot 4.8](https://godotengine.org/download/macos/), .NET sürümü. Yanına `_sc_` adlı boş bir dosya koyarsan Godot ayarlarını da o klasörde tutar |
| `Araclar/dotnet/` | [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), macOS Arm64 "Binaries" paketinin içindekiler |
| `Araclar/Godot_4.8/sablonlar/macos.zip` | Godot 4.8 .NET dışa aktarma şablonlarının içindeki `macos.zip`. Yalnız paket yapmak için |
| `addons/epic-online-services-godot/bin/macos` (depo klasörünün içinde) | EOSG 3.1.0'ın adı `-macos-` geçen zip'inden |

Araçları böyle koyduysan yukarıdaki komutların yerine iki betik var; Finder'da çift tıkla ya da Terminal'de çalıştır:

- **`Oyna.command`** oyunu kaynaktan açar. Değişen kodu derler, değişen dosyaları içe aktarır; kod derlenmezse hatayı yazar, eski kodu açmaz. İlk açılış içe aktarma yüzünden uzun sürer. Eklediklerin Godot'ya geçer: `./Oyna.command --headless -- --test=kurallar` testi koşar, `./Oyna.command --editor` düzenleyiciyi açar.
- **`MacSurumCikar.command`** `Dagitim/Estergon-macOS.zip` paketini yapar. Sonra paketi geçici bir klasöre açar, imzasını denetler ve içindeki oyunla `kurallar` testini koşar. Kod derlenmezse ya da bunlardan biri tutmazsa zip'i bırakmaz.

`epic.cfg` ve `Varliklar/asker/hareket.ehr` depoda yoktur ([aşağıdaki tablo](#depoda-olmayan-parçalar)). `Oyna.command` onlarsız da çalışır; biri yoksa `MacSurumCikar.command` durur.

**Yeni sürüm hazırlamak.** Yalnız oyunu yayımlayan için; katkı yapmak için gerekmez. Önce `MacSurumCikar.command`, sonra Windows güncelleme parçalarını, `surum.json`'u ve sürüm notunu yapan betik (Python 3.11 ya da yenisi):

```
python3.11 -X utf8 -I Yayin/hazirla.py
```

Bunun için `Araclar/Godot_4.8/sablonlar/` içinde `windows_release_x86_64.exe`, `addons/epic-online-services-godot/bin/` içinde Windows dosyaları da olmalı. Kurulum dosyası (`Estergon-Kurulum.exe`) Mac'te yapılamaz; sayfada son yapılan kalır, onunla kurulan oyun kendini günceller. Windows'a hazırlanan dosyalar Mac'te açılıp denenemez.

### Depoda olmayan parçalar

Oyunun birkaç parçası başkalarına ait ve yalnız oyunla birlikte dağıtılabiliyor; bu yüzden burada yoklar. İndirilen oyunda hepsi vardır.

| Eksik | Yokken ne olur | Nereden alınır |
|---|---|---|
| `Varliklar/asker/hareket.ehr` (kayıtlı asker hareketleri) | Askerler `hareket_acik.ehr` içindeki CC0 hareketlerle yürür, koşar ve ölür; oyun oynanır | [Human Soldier Animations FREE](https://kevdev.itch.io/human-soldier-animations-free) ve `Kaynak/asker/uret.py` |
| `addons/epic-online-services-godot/bin` (Epic ve Microsoft'un dosyaları) | Oda kurulamaz ve odaya katılınamaz, aynı evde bile; yalnız botlara karşı oynanır. Godot açılışta eklenti hataları yazar | Yukarıdaki 2. adım |
| `epic.cfg` | İnternetten oynama kapalıdır; aynı ağda oynanır | `epic.ornek.cfg` dosyasını `epic.cfg` adıyla kopyala, kendi [Epic geliştirici](https://dev.epicgames.com/portal) ürününün bilgilerini yaz. Bu dosyayı hiçbir depoya koyma |

`Varliklar/` içindeki öteki dosyalar hazırdır. Onları ham indirmelerden üreten betikler `Kaynak/` klasöründedir; ham dosyalar depoda yoktur, adresleri [Lisanslar.txt](Lisanslar.txt) içinde yazar.

### Testler

Derledikten sonra:

```
godot --headless --path . -- --test=kurallar
godot --headless --path . -- --test=kapmaca
godot --headless --path . -- --test=yetenek
godot --headless --path . -- --test=dil
godot --headless --path . -- --test=botlar --takim=4 --sure=120
python -X utf8 Test/ag_testi.py oda
```

Windows'ta `Oyna.cmd` oyunu kaynaktan açar ama kodu yalnız ilk açılışta derler; kodu değiştirince önce `dotnet build` çalıştır.

`Oyna.cmd`, `SurumCikar.cmd` ve `ag_testi.py` Godot'yu depo klasörünün yanındaki `Araclar/Godot_4.8/Godot_v4.8-stable_mono_win64/` klasöründe arar; `ag_testi.py` Mac'te `Araclar/Godot_4.8/Godot_mono.app`'i kullanır.

### Katkı yapmak

Değişiklik önermek, kodun düzeni ve model ya da ses eklemenin kuralları: [CONTRIBUTING.md](CONTRIBUTING.md).

## macOS

**Tek bir Mac'te denendi: Apple M2, macOS 27.2.1.** Orada botlara karşı maç ve aynı bilgisayarda iki kopyayla yerel ağ odası çalıştı. İnternet odası kuruldu ama başka bir bilgisayardan katılma denenmedi. Intel kısmı yalnız bu Mac'te, Rosetta ile ve penceresiz çalıştırıldı; gerçek bir Intel Mac'te denenmedi. Başka bir Mac'te denersen sonucu [bildir](https://github.com/tariktunc/estergon/issues/new).

macOS 14 ve yenisi; Apple işlemcili ve Intel Mac'ler (tek paket). Görüntü Apple işlemcide Metal ile, Intel'de MoltenVK (Vulkan) ile çizilir.

**Kurulum.** `Estergon-macOS.zip`'i aç, `Estergon`'u Uygulamalar'a taşı, bir kez açmayı dene. Uyarıdan sonra Sistem Ayarları → Gizlilik ve Güvenlik → **Yine de Aç**. Oyunda Apple geliştirici onayı (notarization) yoktur; macOS 15'ten beri sağ tık → Aç bu uyarıyı geçmez.

**Windows'tan farkları**
- Eğilme tuşu Ctrl değil **Option**'dır. Mac'te Ctrl ile sol tık, sağ tık sayılır.
- Pencere ekranı kaplayarak açılır. Retina ekranda üç boyutlu görüntü sınırlı çözünürlükte çizilip büyütülür, yazılar keskin kalır.
- İlk açılışta görüntü kalitesi Orta'dır.
- Ayarlar `~/Library/Application Support/Godot/app_userdata/Estergon` içindedir.

**Paketi hazırlamak.** Mac'te `MacSurumCikar.command` yapar ([Mac'te geliştirme](#macte-geliştirme)). Windows'ta Mac gerekmez:
1. Godot 4.8 mono dışa aktarma şablonlarından `macos.zip`'i `Araclar/Godot_4.8/sablonlar/` içine koy.
2. Epic Online Services Godot 3.1.0'ın macOS sürümünden `bin/macos` klasörünü `addons/epic-online-services-godot/bin/` içine koy.
3. `MacSurumCikar.cmd`'yi çalıştır. Sonuç: `Dagitim/Estergon-macOS.zip`.

Zip'i açıp yeniden sıkıştırma ve `.app`'in içine sonradan dosya koyma: çalıştırma izni ve imza bozulur, macOS "hasarlı" der. Eklenecek dosyalar `Dagitim/mac-ek/` klasörüne konur; dışa aktarma sırasında, imzadan önce pakete girer. Epic'in kitaplığındaki sertifikalı imzayı `addons/mac-paketi` dışa aktarırken sertifikasız olana çevirir; Godot sertifikalı olanı pakete bozuk yazıyor.

## Lisans ve künye

Oyunun kodu [MIT lisanslıdır](LICENSE): kopyalayabilir, değiştirebilir, dağıtabilir ve satabilirsin; telif ve lisans yazısını koruman yeter. Bu izin yalnız kodu kapsar. Modeller, dokular, sesler, yazı tipi ve eklentiler başkalarına aittir ve kendi lisanslarıyla gelir; kimden alındıkları ve neyin değiştirildiği [Lisanslar.txt](Lisanslar.txt) dosyasındadır. Bir parçayı kendi işinde kullanacaksan önce oradaki lisansına bak.

Bu oyunun hiçbir ticari oyunla, burada ya da `Lisanslar.txt` içinde adı geçen kişi ve şirketlerle bağı yoktur; onlar tarafından onaylanmış değildir.
