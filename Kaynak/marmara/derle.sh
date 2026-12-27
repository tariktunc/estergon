#!/bin/bash
# Aracı derler: bash derle.sh
cd "$(dirname "$0")" && nice -n 19 dotnet build arac/Marmara.csproj -c Release -o cikti/exe -v q 2>&1 | grep -E "error" | sed 's/\[C:.*//; s/.*arac.//' | sort -u | head -30
