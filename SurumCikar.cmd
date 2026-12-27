@echo off
rem Estergon: dagitilacak oyunu hazirlar. Isin tamami Yayin\hazirla.py icindedir.
rem Sonuc: Dagitim\Estergon-Kurulum.exe (arkadasa gonderilecek dosya) ve Dagitim\yayin (guncelleme parcalari)
rem Zip de gerekirse: SurumCikar.cmd --zip
setlocal
cd /d "%~dp0"
where python >nul 2>nul || (
  echo Python bulunamadi. python.org adresinden kurup yeniden dene.
  pause
  exit /b 1
)
python -X utf8 -I Yayin\hazirla.py %*
if errorlevel 1 (
  pause
  exit /b 1
)
explorer "%CD%\Dagitim"
pause
exit /b 0
