@echo off
rem Tek dosyalik, kurulum gerektirmeyen RDPManager.exe uretir: publish\RDPManager.exe
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo [HATA] .NET SDK bulunamadi.
  echo .NET 8 SDK kurun: https://dotnet.microsoft.com/download/dotnet/8.0
  echo Kurduysaniz bilgisayari yeniden baslatip tekrar deneyin.
  pause
  exit /b 1
)

echo .NET surumleri:
dotnet --list-sdks
echo.
echo Derleniyor, lutfen bekleyin...
dotnet publish src\RdpManager\RdpManager.csproj -c Release -o publish > build-log.txt 2>&1
if errorlevel 1 (
  type build-log.txt
  echo.
  echo [HATA] Derleme basarisiz. Ayrintilar: %~dp0build-log.txt
  echo Sorun bildirirken bu dosyayi ekleyin.
  pause
  exit /b 1
)

echo.
echo Hazir: %~dp0publish\RDPManager.exe
pause
