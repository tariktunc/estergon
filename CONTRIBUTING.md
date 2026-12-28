# Estergon'a katkı

Hata bildirebilir, öneri yazabilir, kod, model ya da ses gönderebilirsin.

## Hata bildirme

[Yeni kayıt aç](https://github.com/tariktunc/estergon/issues/new): ne yaparken ne oldu, hangi sürüm, hangi bilgisayar. Oyunun hata kaydını nasıl ekleyeceğin [README'de](README.md#sorun-bildirme) yazar. Kayıtları herkes görür; kişisel bilgi yazma.

## Değişiklik önerme

1. Büyük bir değişiklikse önce [kayıt aç](https://github.com/tariktunc/estergon/issues/new) ve ne yapmak istediğini yaz; boşa çalışma.
2. GitHub'da **Fork**'a bas, kendi kopyanı indir: `git clone https://github.com/KULLANICI-ADIN/estergon.git`
3. Oyunu [kaynaktan derle](README.md#kaynaktan-derleme).
4. Dal aç: `git switch -c kisa-bir-ad`
5. Değiştir, derle, testleri koş (aşağıda), oyunu açıp dene.
6. Commit'le, `git push -u origin kisa-bir-ad` ile kendi kopyana gönder, GitHub'da `main` dalına **pull request** aç. Ne değişti, neden ve neyle denedin, yaz. Görünen bir şey değiştiyse ekran resmi ekle.

Bir pull request tek bir işi yapsın. Neyin alınacağına oyunun sahibi karar verir.

Oyunun kodu [MIT lisanslıdır](LICENSE). Kod gönderdiğinde onun da aynı lisansla yayımlanmasını kabul edersin; yalnız kendi yazdığın ya da göndermeye hakkın olan kodu gönder. Modeller, dokular ve sesler bu lisansa girmez, onların lisansı `Lisanslar.txt` dosyasındadır.

## Kod düzeni

| Yer | Ne |
|---|---|
| `Kod/` | Oyunun bütün C# kodu ve testleri (`*Tests.cs`). `Main.cs` giriş; `Match.cs` maç; `Net.cs` bağlantı; `Soldier.cs` asker; `PlayerController.cs` oyuncu; `BotController.cs` bot; `Weapon.cs` silahlar; `SkillTable.cs` ve `Skill*.cs` yetenekler; `Menu*.cs` menü; `Hud*.cs` maç ekranı |
| `Sahneler/` | Tek sahne; gerisini kod kurar |
| `Varliklar/` | Oyunun kullandığı hazır modeller, dokular, sesler ve haritalar |
| `Kaynak/` | `Varliklar/` ile siteyi üreten betikler. Oyunu derlemek için gerekmez |
| `Test/` | Birden çok oyun kopyası açan ağ testi ve ölçüm betikleri |
| `addons/` | Epic eklentisi ve Mac paketinin imza eklentisi |
| `Yayin/`, `docs/` | Sürüm hazırlama ve oyunun sitesi |

- Kod adları İngilizce, açıklamalar ve oyundaki yazılar Türkçedir.
- Oyuncunun gördüğü her yeni yazının öz Türkçesi `Kod/Words.cs`'e eklenir; eksikse `dil` testi hata verir.
- Silah ve karakter sıraları ağda sayı olarak gider: yenisi listenin sonuna eklenir, araya girmez.

## Testler

Her değişiklikten sonra en az şu ikisi:

```
dotnet build
godot --headless --path . -- --test=kurallar
```

Sonda `SONUÇ: TAMAM` yazmalı. Yazıya dokunduysan `dil`, bölgelere dokunduysan `kapmaca`, yeteneklere dokunduysan `yetenek`, botlara dokunduysan `botlar`, ağa dokunduysan `Test/ag_testi.py`. Komutlar [README'de](README.md#testler), bütün testlerin listesi `Kod/Tests.cs` dosyasının başındadır. Windows'ta mı Mac'te mi denediğini yaz.

## Model, doku, ses ve yazı tipi eklerken

- Kaynağı (yapan, adres) ve lisansı aynı pull request'te `Lisanslar.txt`'e yaz. Kendin yaptıysan onu yaz.
- Lisans, dosyanın herkese açık bir depoda durmasına ve oyunla dağıtılmasına izin vermeli. En kolayı CC0 ve CC BY.
- Şunlar alınmaz: başka oyunlardan çıkarılmış dosyalar; "NoAI", "ticari olmayan" (NC) ya da "yalnız Unreal Engine" (UE-Only) işaretli olanlar; lisansı yazmayan ya da belirsiz olanlar.
- Gerçek marka, logo ve gerçek silah adı kullanma; modelin üstündeki yazılar da buna girer. Silahların adını biz veririz (BOZKURT, PARS gibi).
- İndirdiğin ham dosyaları ekleme, yalnız oyunun kullandığı son hâlini ekle.

## Depoya girmeyecekler

- `epic.cfg` ve içindeki bilgiler, `Varliklar/asker/hareket.ehr`, `addons/epic-online-services-godot/bin`. `.gitignore` bunları tutar; `git add -f` kullanma.
- Kişisel bilgi, e-posta adresi, kendi bilgisayarının klasör yolları.
- `docs/surum.json`: oyunlar güncellemeyi buradan öğrenir, değişmesi bütün oyuncuları etkiler. `docs/` içindeki `.html` sayfalarını da elle düzeltme, `Kaynak/site/` içindeki şablonları düzelt. Sürüm numarasını ve sürümü oyunun sahibi çıkarır.
