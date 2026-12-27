#!/bin/bash
# Estergon başlatıcı (macOS): değişen kodu derler, değişen dosyaları içe aktarır, sonra oyunu açar.
# Eklenen her şey Godot'ya geçer: ./Oyna.command --headless -- --test=kurallar
cd "$(dirname "$0")" || exit 1
ARACLAR="$PWD/../Araclar"
GODOT="$ARACLAR/Godot_4.8/Godot_mono.app/Contents/MacOS/Godot"
export DOTNET_ROOT="$ARACLAR/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false
KOD_IZI=".godot/mac-kod.iz"
VARLIK_IZI=".godot/mac-varlik.iz"

hata() {
  echo
  echo "HATA: $1"
  [ -t 0 ] && read -r -n 1 -s -p "Kapatmak için bir tuşa bas."
  echo
  exit 1
}

# Dosyaların adı, boyu ve tarihi. Yalnız tarihe bakan derleyici, yerine eski tarihlisi konan dosyayı görmez.
# Godot'nun bakmadığı klasörler (.gdignore) dışarıda kalır.
iz() {
  find . \( -name '.?*' -o -path ./Kaynak -o -path ./Dagitim -o -path ./Cikti -o -path ./Test -o -path ./Yayin -o -path ./docs \) -prune \
    -o -type f "$@" -print0 | xargs -0 stat -f '%N %z %Fm' | LC_ALL=C sort | shasum
}
kod_izi() { iz \( -name '*.cs' -o -name '*.csproj' \); }
varlik_izi() { iz ! -name '*.cs' ! -name '*.csproj'; }

[ -x "$GODOT" ] || hata "Godot bulunamadı: $GODOT
Nereye konacağı README.md içinde, \"Mac'te geliştirme\" başlığında yazar."
[ -x "$DOTNET_ROOT/dotnet" ] || hata ".NET SDK bulunamadı: $DOTNET_ROOT/dotnet
Nereye konacağı README.md içinde, \"Mac'te geliştirme\" başlığında yazar."

[ -d .godot/imported ] || echo "İlk açılış hazırlanıyor, birkaç dakika sürebilir..."
KOD="$(kod_izi)"
TAM=
if [ "$KOD" != "$(cat "$KOD_IZI" 2>/dev/null)" ]; then
  echo "Kod derleniyor..."
  TAM=--no-incremental
fi
dotnet build Estergon.csproj -v q "-clp:ErrorsOnly;NoSummary" $TAM ||
  hata "Kod derlenemedi, oyun açılmadı. Nedeni yukarıdaki \"error\" satırlarında yazar."
mkdir -p .godot && echo "$KOD" > "$KOD_IZI"

if [ ! -d .godot/imported ] || [ "$(varlik_izi)" != "$(cat "$VARLIK_IZI" 2>/dev/null)" ]; then
  echo "Oyun dosyaları içe aktarılıyor..."
  "$GODOT" --headless --path . --import || hata "Oyun dosyaları içe aktarılamadı. Nedeni yukarıdaki ERROR satırlarında yazar."
  varlik_izi > "$VARLIK_IZI" # İçe aktarma .import ve .uid dosyalarını da yazar; iz ondan sonra alınır.
fi

echo "Oyun açılıyor. Bu pencereyi kapatırsan oyun da kapanır."
exec "$GODOT" --path . "$@"
