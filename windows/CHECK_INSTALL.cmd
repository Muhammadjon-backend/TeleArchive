@echo off
setlocal EnableExtensions
set "APPDIR=%LOCALAPPDATA%\TeleArchiveDesktop\App"
set "EXPECTED=1.9.5"
set "APP=%APPDIR%\TeleArchiveNative-%EXPECTED%.exe"

echo TeleArchive Native installation check
echo.

if not exist "%APPDIR%\VERSION.txt" (
  echo FAILED: VERSION.txt was not found. Run INSTALL.cmd from the extracted v1.9.5 folder.
  pause
  exit /b 1
)

set /p INSTALLED=<"%APPDIR%\VERSION.txt"
echo Installed marker: %INSTALLED%
if not "%INSTALLED%"=="%EXPECTED%" (
  echo FAILED: the installed marker is not v%EXPECTED%.
  pause
  exit /b 1
)

if not exist "%APP%" (
  echo FAILED: %APP% was not found.
  pause
  exit /b 1
)

if not exist "%APPDIR%\icons\media_photo@2x.png" (
  echo FAILED: Telegram icon assets were not installed.
  pause
  exit /b 1
)

for /f "usebackq delims=" %%V in (`powershell -NoProfile -Command "[Reflection.AssemblyName]::GetAssemblyName('%APP%').Version.ToString()"`) do set "ASSEMBLY_VERSION=%%V"
echo Executable version: %ASSEMBLY_VERSION%
if not "%ASSEMBLY_VERSION%"=="1.9.5.0" (
  echo FAILED: the executable is not v1.9.5.0.
  pause
  exit /b 1
)

powershell -NoProfile -Command "$ErrorActionPreference='Stop'; $assembly=[Reflection.Assembly]::LoadFile($env:APP); if($assembly.GetManifestResourceNames() -notcontains 'TeleArchive.ApplicationIcon'){exit 1}; $shell=New-Object -ComObject WScript.Shell; foreach($folder in @([Environment]::GetFolderPath('Desktop'),[Environment]::GetFolderPath('Programs'))){$path=Join-Path $folder 'TeleArchive Desktop.lnk'; if(!(Test-Path -LiteralPath $path)){exit 1}; $shortcut=$shell.CreateShortcut($path); if($shortcut.TargetPath -ne $env:APP -or $shortcut.IconLocation -ne ($env:APP+',0')){exit 1}}"
if errorlevel 1 (
  echo FAILED: the application icon or shortcuts were not updated. Run INSTALL.cmd again.
  pause
  exit /b 1
)

if not exist "%APPDIR%\Concentus.dll" goto AUDIO_MISSING
if not exist "%APPDIR%\Concentus.Oggfile.dll" goto AUDIO_MISSING
if not exist "%APPDIR%\NAudio.dll" goto AUDIO_MISSING
if not exist "%APPDIR%\media-tools\ffmpeg.exe" goto AUDIO_MISSING

echo.
echo PASS: TeleArchive Native v%EXPECTED% is installed.
pause
exit /b 0

:AUDIO_MISSING
echo FAILED: audio libraries are missing. Run INSTALL.cmd from the complete ZIP.
pause
exit /b 1
