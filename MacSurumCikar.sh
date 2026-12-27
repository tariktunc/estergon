#!/bin/bash
# Estergon: macOS paketini Mac'te hazırlar (MacSurumCikar.cmd'nin eşi). Sonuç: Dagitim/Estergon-macOS.zip
# Zip'i açıp yeniden sıkıştırma: sonradan eklenen dosya imzayı bozar.
# Godot başka yerdeyse: ESTERGON_GODOT=/yol/Godot ./MacSurumCikar.sh
set -euo pipefail
cd "$(dirname "$0")"
GODOT="${ESTERGON_GODOT:-../Araclar/Godot_4.8/Godot_mono.app/Contents/MacOS/Godot}"
ZIP="Dagitim/Estergon-macOS.zip"
EK="Dagitim/mac-ek"
for f in "$GODOT" ../Araclar/Godot_4.8/sablonlar/macos.zip epic.cfg Lisanslar.txt Varliklar/asker/hareket.ehr \
         addons/epic-online-services-godot/bin/macos/libeosg.macos.template_release.framework/libeosg.macos.template_release; do
  [ -e "$f" ] || { echo "HATA: Bulunamadı: $f"; exit 1; }
done
mkdir -p "$EK"
touch Dagitim/.gdignore  # Godot, Dagitim klasörünü projenin parçası sanmasın.
cp epic.cfg Lisanslar.txt "$EK/"  # Buradaki her dosya uygulamanın içine girer ve imzalanır.
echo "[1/2] Oyun dosyaları hazırlanıyor..."
"$GODOT" --headless --path . --import
echo "[2/2] Mac paketi hazırlanıyor, birkaç dakika sürebilir..."
rm -f "$ZIP"
"$GODOT" --headless --path . --export-release macOS "$ZIP"
[ -f "$ZIP" ] || { echo "HATA: Godot bitti ama zip oluşmadı."; exit 1; }
echo "Hazır: $PWD/$ZIP"
