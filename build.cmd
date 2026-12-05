@echo off
chcp 65001 >nul
echo === TimeSafe : fabrication (a lancer sur Windows) ===
dotnet run --project tests\TimeSafe.Tests -c Release
if errorlevel 1 goto err
dotnet publish src\TimeSafe.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
if errorlevel 1 goto err
"%ProgramFiles(x86)%\NSIS\makensis.exe" /DPUBLISH_DIR=..\publish installer\TimeSafe.nsi
if errorlevel 1 goto err
echo.
echo TERMINE. Fichier : installer\TimeSafe-Setup.exe  (NON VALIDE : a tester en machine virtuelle)
pause
exit /b 0
:err
echo.
echo ERREUR. Faites une capture d'ecran de cette fenetre et envoyez-la.
pause
exit /b 1
