@echo off
rem Fire Booster - von FGSeRaser (https://github.com/FGSeRaser)
rem Baut eine einzelne FireBooster.exe nach publish\ (kein .NET auf dem Ziel-PC noetig)

rem Laufendes Fire Booster beenden, sonst ist publish\FireBooster.exe gesperrt
tasklist /fi "imagename eq FireBooster.exe" | find /i "FireBooster.exe" >nul
if not errorlevel 1 (
  echo Fire Booster laeuft noch - wird beendet ...
  taskkill /im FireBooster.exe /f >nul
  timeout /t 2 /nobreak >nul
)

dotnet publish FireBooster.vbproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
if errorlevel 1 (
  echo.
  echo Build fehlgeschlagen.
  pause
  exit /b 1
)
echo.
echo Fertig: publish\FireBooster.exe
pause
