#!/bin/bash
# Estergon: macOS paketini bu Mac'te hazırlar ve dener. Windows'taki karşılığı MacSurumCikar.cmd.
# Sonuç: Dagitim/Estergon-macOS.zip; Yayin/hazirla.py bunu sürüme ekler, o yüzden önce bu çalışır.
# Godot başka yerdeyse: ESTERGON_GODOT=/yol/Godot ./MacSurumCikar.command
# Zip'i açıp yeniden sıkıştırma: çalıştırma izni ve imza bozulabilir.
cd "$(dirname "$0")" || exit 1
ARACLAR="$PWD/../Araclar"
GODOT="${ESTERGON_GODOT:-$ARACLAR/Godot_4.8/Godot_mono.app/Contents/MacOS/Godot}"
SABLON="$ARACLAR/Godot_4.8/sablonlar/macos.zip"
export DOTNET_ROOT="$ARACLAR/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false
EPIC="addons/epic-online-services-godot/bin/macos/libeosg.macos.template_release.framework/libeosg.macos.template_release"
ZIP="Dagitim/Estergon-macOS.zip"
EK="Dagitim/mac-ek"
SURE=300 # Denemenin en uzun süresi (saniye)
GECICI=
DENEME=

bekle() {
  [ -t 0 ] && read -r -n 1 -s -p "Kapatmak için bir tuşa bas."
  echo
}

hata() {
  echo
  echo "HATA: $1"
  echo "Paket hazırlanmadı."
  bekle
  exit 1
}

temizle() {
  [ -n "$DENEME" ] && kill "$DENEME" 2>/dev/null
  [ -n "$GECICI" ] && rm -rf "$GECICI"
}
trap temizle EXIT

for DOSYA in "$GODOT" "$DOTNET_ROOT/dotnet" "$SABLON" epic.cfg Lisanslar.txt Varliklar/asker/hareket.ehr "$EPIC"; do
  [ -f "$DOSYA" ] || hata "Bulunamadı: $DOSYA
Nereden alınacağı README.md içinde yazar."
done
mkdir -p "$EK" || hata "Klasör açılamadı: $EK"
# Godot, Dagitim klasörünü projenin parçası sanmasın.
[ -f Dagitim/.gdignore ] || : > Dagitim/.gdignore
# Buradaki her dosya Estergon.app/Contents/Resources içine girer ve imzalanır. varlik_*.pck varsa onlar da buraya konur.
for DOSYA in epic.cfg Lisanslar.txt; do
  cp -f "$DOSYA" "$EK/" || hata "Kopyalanamadı: $DOSYA"
done

echo "[1/3] Oyun dosyaları hazırlanıyor..."
"$GODOT" --headless --path . --import || hata "Oyun dosyaları hazırlanamadı. Nedeni yukarıdaki ERROR satırlarında yazar."

echo
echo "[2/3] Mac paketi hazırlanıyor, birkaç dakika sürebilir..."
rm -f "$ZIP"
# Paket geçici klasörde yapılır, Dagitim'e ancak denemeyi geçince konur: bozuk zip hazır sanılmasın.
GECICI="$(mktemp -d)" || hata "Geçici klasör açılamadı."
YENI="$GECICI/Estergon-macOS.zip"
"$GODOT" --headless --path . --export-release macOS "$YENI" 2>&1 | tee "$GECICI/godot.txt"
[ "${PIPESTATUS[0]}" -eq 0 ] || hata "Mac paketi hazırlanamadı. Nedeni yukarıdaki ERROR satırlarında yazar."
# Aşağıdaki iki hatada Godot yine de başarıyla biter; paket ya kodsuz ya da bozuk imzalı olurdu.
grep -Eq "Failed to build project|Export \.NET Project: " "$GECICI/godot.txt" && hata "Oyunun kodu derlenemedi, içinde kod olmayan paket silindi.
Nedeni yukarıdaki \"error\" satırlarında yazar. Görünmüyorsa Oyna.command dosyasını çalıştır, aynı hatayı orada gösterir."
grep -q "Epic kitapliginin imzasi" "$GECICI/godot.txt" && hata "Epic kitaplığının imzası çevrilemedi; macOS bu pakete \"hasarlı\" derdi."
[ -f "$YENI" ] || hata "Godot bitti ama zip oluşmadı."

echo
echo "[3/3] Paket açılıp deneniyor..."
ditto -x -k "$YENI" "$GECICI/acik" || hata "Zip açılamadı."
APP="$GECICI/acik/Estergon.app"
codesign --verify --deep --strict "$APP" || hata "Paketin imzası bozuk; macOS bu pakete \"hasarlı\" derdi."
# Oyuncunun Mac'inde .NET yoktur; oyun onsuz denenir.
env -u DOTNET_ROOT PATH=/usr/bin:/bin:/usr/sbin:/sbin \
  "$APP/Contents/MacOS/Estergon" --headless --log-file "$GECICI/gunluk.txt" -- --test=kurallar > "$GECICI/deneme.txt" 2>&1 &
DENEME=$!
for ((i = 0; i < SURE; i++)); do
  kill -0 "$DENEME" 2>/dev/null || break
  sleep 1
done
kill -0 "$DENEME" 2>/dev/null && hata "Paketten çıkan oyun denemeyi $((SURE / 60)) dakikada bitiremedi."
wait "$DENEME"
SONUC=$?
DENEME=
if [ "$SONUC" -ne 0 ] || ! grep -q "SONUÇ: TAMAM" "$GECICI/deneme.txt" ||
  grep -Eq "Failed loading|Cannot open file|No loader found" "$GECICI/deneme.txt"; then
  tail -n 40 "$GECICI/deneme.txt"
  hata "Paketten çıkan oyun kural denemesini geçemedi (çıkış kodu $SONUC)."
fi
mv -f "$YENI" "$ZIP" || hata "Zip yerine konamadı: $ZIP"

echo
echo "Hazır: $PWD/$ZIP"
echo "İmzası sağlam, paketten çıkan oyun kural denemesini geçti."
for AD in product_id sandbox_id deployment_id client_id client_secret; do
  grep -Eq "^$AD *= *\"?[A-Za-z0-9+/_=-]" epic.cfg && continue
  echo "DİKKAT: epic.cfg içindeki Epic bilgileri eksik. Bu paketle internetten oda kurulamaz."
  break
done
bekle
exit 0
