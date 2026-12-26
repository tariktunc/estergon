@echo off
rem Estergon: macOS paketini Windows'tan hazirlar. Mac gerekmez.
rem Sonuc: Dagitim\Estergon-macOS.zip
rem Zip'i acip yeniden sikistirma: Windows calistirma iznini, sonradan eklenen dosya da imzayi bozar.
setlocal
set "GODOT=%~dp0..\Araclar\Godot_4.8\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe"
set "SABLON=%~dp0..\Araclar\Godot_4.8\sablonlar\macos.zip"
set "ZIP=Dagitim\Estergon-macOS.zip"
set "EK=Dagitim\mac-ek"
set "HATA="
cd /d "%~dp0"
for %%F in ("%GODOT%" "%SABLON%" epic.cfg Lisanslar.txt "addons\epic-online-services-godot\bin\macos\libeosg.macos.template_release.framework\libeosg.macos.template_release") do if not exist "%%~F" (
  set "HATA=Bulunamadi: %%~F"
  goto :hata
)
if not exist "%EK%" mkdir "%EK%"
rem Godot, Dagitim klasorunu projenin parcasi sanmasin.
if not exist "Dagitim\.gdignore" type nul > "Dagitim\.gdignore"
rem Buradaki her dosya Estergon.app/Contents/Resources icine girer ve imzalanir. varlik_*.pck varsa onlar da buraya konur.
for %%F in (epic.cfg Lisanslar.txt) do copy /y "%%F" "%EK%\" >nul || (
  set "HATA=Kopyalanamadi: %%F"
  goto :hata
)

echo [1/2] Oyun dosyalari hazirlaniyor...
"%GODOT%" --headless --path . --import || (
  set "HATA=Oyun dosyalari hazirlanamadi."
  goto :hata
)

echo.
echo [2/2] Mac paketi hazirlaniyor, birkac dakika surebilir...
if exist "%ZIP%" del "%ZIP%"
"%GODOT%" --headless --path . --export-release macOS "%ZIP%" || (
  set "HATA=Mac paketi hazirlanamadi."
  goto :hata
)
if not exist "%ZIP%" (
  set "HATA=Godot bitti ama zip olusmadi."
  goto :hata
)

echo.
echo Hazir: "%CD%\%ZIP%"
pause
exit /b 0

:hata
echo.
echo HATA: %HATA%
echo Yukaridaki ERROR satirlari nedenini soyler.
pause
exit /b 1
