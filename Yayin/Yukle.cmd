@echo off
rem Kok Bori: SurumCikar.cmd ile hazirlanan surumu GitHub a yukler.
rem Secenek verilmezse yalniz ne yapacagini yazar, hicbir sey yuklemez.
cd /d "%~dp0.."
python -X utf8 -I Yayin\yukle.py %*
set "KOD=%errorlevel%"
pause
exit /b %KOD%
