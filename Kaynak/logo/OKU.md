# Logolar

Estergon'un logosu ("Surda Sancak") ile Blakfy ve Blakfy Studio logolarının kaynakları. Bu klasör oyunla dağıtılmaz. Üç logo da oyunu yapanındır, serbest lisanslı değildir (`Lisanslar.txt`).

| Dosya | Ne |
| --- | --- |
| `../../icon.svg` | Estergon simgesi; `docs/favicon.svg` bunun kopyasıdır |
| `simge-16.svg` | Aynı simgenin yalnız 16 piksel için piksellere oturan sade çizimi |
| `yatay.svg`, `yatay-acik.svg` | Simge ve ESTERGON yazısı: koyu zemin, açık zemin. Harfler Barlow Condensed Bold'un çizgileridir |
| `tek-renk.svg` | Simgenin tek renk hali |
| `blakfy-beyaz.png` | blakfy.com'un logosu, sahibinin verdiği beyaz dosya; sitedekiyle aynı çizim |
| `blakfy-studio-beyaz.svg` | blakfystudio.com'un logosu, sitedeki dosyanın aynısı |

Blakfy ile Blakfy Studio iki ayrı markadır: çizimleri değiştirilmez, aynı ekranda yan yana gelmezler.

Değişiklikten sonra oyunun ve sitenin resimleri yeniden çizilir, ardından içe aktarılır:

    godot --headless --path . --script res://Kaynak/logo/uret.gd
    godot --headless --path . --import

Açılışta görünen logo ve resimlerin sırası `Kod/Opening.cs` içindeki listededir.
