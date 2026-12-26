@echo off
rem Estergon baslatici: gerekirse once derler, sonra oyunu acar.
setlocal
set "GODOT=%~dp0..\Araclar\Godot_4.8\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64.exe"
if not exist "%GODOT%" (
  echo Godot bulunamadi: "%GODOT%"
  pause
  exit /b 1
)
cd /d "%~dp0"
if not exist ".godot\mono\temp\bin\Debug\KasabaCephesi.dll" (
  echo Ilk acilis hazirlaniyor...
  dotnet build KasabaCephesi.csproj -v q -nologo || (pause & exit /b 1)
  "%GODOT%" --headless --path . --import
)
start "" "%GODOT%" --path .
