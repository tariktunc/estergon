#!/bin/bash
# Gerçek kare hızı ölçümü; PENCERE AÇAR (1920x1080), 5 dakikadan kısa sürer, bilgisayar boşken koşulmalı.
#   bash Kaynak/olcum/olc.sh <godot> <sonuç klasörü> [kalite 0|1|2]      KURU=1 verilirse pencere açılmaz, yalnız akış denenir
# isinma.csv: ısınma açıkken, olcum.csv: kapalıyken ilk atış, bomba ve ölüm; olcum.csv ayrıca bütün seçenekler. Sürücü derlediğini saklar:
# ilk açılış soğuktur, bu yüzden ısınmalı olan önce koşar; karşılaştırmada asıl "surface/draw/specialization" sayılarına bakılır.
set -u
GODOT="$1"; OUT="$2"; LEVEL="${3:-2}"
HERE="$(cd "$(dirname "$0")/../.." && pwd -W 2>/dev/null || pwd)"
mkdir -p "$OUT"; OUT="$(cd "$OUT" && (pwd -W 2>/dev/null || pwd))"
if [ "${KURU:-0}" = 1 ]; then SCREEN="--headless"; DRY="--kuru=1"; else SCREEN="--resolution 1920x1080"; DRY=""; fi
timeout 60 "$GODOT" $SCREEN --path "$HERE" -- --test=kare --bolum=ilk --akici=isinma --kalite=$LEVEL --csv="$OUT/isinma.csv" $DRY > "$OUT/isinma.txt" 2>&1
timeout 300 "$GODOT" $SCREEN --path "$HERE" -- --test=kare --kalite=$LEVEL --csv="$OUT/olcum.csv" $DRY > "$OUT/olcum.txt" 2>&1
grep -h "SONUÇ\|süre\|yazıldı" "$OUT/isinma.txt" "$OUT/olcum.txt"
