@echo off
setlocal EnableExtensions
set "APP=%LOCALAPPDATA%\TeleArchiveDesktop\App\TeleArchiveNative-1.9.5.exe"
if not exist "%APP%" (
  echo Install TeleArchive Native 1.9.5 first.
  pause
  exit /b 1
)
echo Choose a voice message, music file or round video in the dialog.
echo A short part will play inside TeleArchive; the test also checks seeking.
start "" "%APP%" --check-audio
exit /b 0
