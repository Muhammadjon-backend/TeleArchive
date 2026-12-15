@echo off
setlocal EnableExtensions
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "WPF=%FX%\WPF"
set "APPDIR=%LOCALAPPDATA%\TeleArchiveDesktop\App"
set "VERSION=1.9.5"
set "OUT=%APPDIR%\TeleArchiveNative-%VERSION%.exe"

echo TeleArchive Native v%VERSION% installer
echo.

:WAIT_FOR_APP
tasklist /FI "IMAGENAME eq TeleArchiveNative-%VERSION%.exe" /NH 2>nul | findstr /I "TeleArchiveNative" >nul
if not errorlevel 1 (
  echo Close the currently running TeleArchive Native window to continue the update.
  timeout /t 2 /nobreak >nul
  goto WAIT_FOR_APP
)

if not exist "%WINDIR%\System32\winsqlite3.dll" (
  echo ERROR: Windows SQLite component was not found.
  echo TeleArchive Native requires Windows 10 or Windows 11.
  pause
  exit /b 1
)

if not exist "emoji\emoji-atlas.png" (
  echo ERROR: Color emoji assets were not found.
  echo Extract the complete ZIP before running INSTALL.cmd.
  pause
  exit /b 1
)

if not exist "icons\media_photo@2x.png" (
  echo ERROR: Telegram icon assets were not found.
  echo Extract the complete ZIP before running INSTALL.cmd.
  pause
  exit /b 1
)

if not exist "lib\Concentus.dll" (
  echo ERROR: Bundled audio libraries were not found. Extract the complete ZIP.
  pause
  exit /b 1
)
if not exist "lib\Concentus.Oggfile.dll" exit /b 1
if not exist "lib\NAudio.dll" exit /b 1

if not exist "media-tools\ffmpeg.exe" (
  echo ERROR: Bundled video decoder was not found. Extract the complete ZIP.
  pause
  exit /b 1
)

if not exist "%APPDIR%" mkdir "%APPDIR%"

if exist "TeleArchiveNative-%VERSION%.exe" (
  copy /y "TeleArchiveNative-%VERSION%.exe" "%OUT%" >nul
  if errorlevel 1 goto BUILD_FAILED
  goto VERIFY_BUILD
)

if exist "bin\TeleArchiveNative-%VERSION%.exe" (
  echo Installing prebuilt TeleArchive Native...
  copy /y "bin\TeleArchiveNative-%VERSION%.exe" "%OUT%" >nul
  if errorlevel 1 goto BUILD_FAILED
  goto VERIFY_BUILD
)

if not exist "%CSC%" (
  echo ERROR: The prebuilt program or .NET Framework compiler was not found.
  pause
  exit /b 1
)

echo Building TeleArchive Native...
set "FACADE_REFS="
for %%N in (System.Runtime System.IO System.Collections System.Threading.Tasks) do call :FIND_FACADE %%N
"%CSC%" /nologo /codepage:65001 %FACADE_REFS% /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:"assets\TeleArchive.ico" /resource:"assets\TeleArchive.ico",TeleArchive.ApplicationIcon /out:"%OUT%" ^
 /reference:"%WPF%\PresentationCore.dll" ^
 /reference:"%WPF%\PresentationFramework.dll" ^
 /reference:"%WPF%\WindowsBase.dll" ^
 /reference:"%FX%\System.Xaml.dll" ^
 /reference:"%FX%\System.Web.Extensions.dll" ^
 /reference:"lib\Concentus.dll" ^
 /reference:"lib\Concentus.Oggfile.dll" ^
 /reference:"lib\NAudio.dll" ^
 Program.cs ApplicationIcon.cs Models.cs SettingsStore.cs NativeSqlite.cs TelegramImporter.cs TelegramExportStream.cs ArchiveGroups.cs ArchiveRepository.cs LinkPreview.cs Controls.cs DesktopAppearance.cs MainWindow.cs AudioEngine.cs AudioDiagnostics.cs CalendarPreviewCache.cs PlaybackGeometry.cs VideoProxyCache.cs RoundVideoControl.cs PlaybackControls.cs

if errorlevel 1 (
  goto BUILD_FAILED
)

:VERIFY_BUILD
for /f "usebackq delims=" %%V in (`powershell -NoProfile -Command "[Reflection.AssemblyName]::GetAssemblyName('%OUT%').Version.ToString()"`) do set "BUILT_VERSION=%%V"
if not "%BUILT_VERSION%"=="1.9.5.0" (
  echo.
  echo BUILD VERIFICATION FAILED. Expected 1.9.5.0, found %BUILT_VERSION%.
  pause
  exit /b 1
)

copy /y "TeleArchiveNative.exe.config" "%OUT%.config" >nul
copy /y "lib\*.dll" "%APPDIR%\" >nul
if errorlevel 1 goto BUILD_FAILED
xcopy /e /i /y "lib" "%APPDIR%\licenses" >nul
xcopy /e /i /y "emoji" "%APPDIR%\emoji" >nul
xcopy /e /i /y "icons" "%APPDIR%\icons" >nul
xcopy /e /i /y "media-tools" "%APPDIR%\media-tools" >nul
if errorlevel 1 goto BUILD_FAILED
>"%APPDIR%\VERSION.txt" echo %VERSION%

powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference='Stop'; $shell=New-Object -ComObject WScript.Shell; $targets=@([Environment]::GetFolderPath('Desktop'),[Environment]::GetFolderPath('Programs')); foreach($folder in $targets){$shortcut=$shell.CreateShortcut((Join-Path $folder 'TeleArchive Desktop.lnk')); $shortcut.TargetPath=$env:OUT; $shortcut.WorkingDirectory=$env:APPDIR; $shortcut.IconLocation=$env:OUT+',0'; $shortcut.Description='TeleArchive Native v'+$env:VERSION; $shortcut.Save()}"
if errorlevel 1 goto BUILD_FAILED

echo.
echo TeleArchive Native v%VERSION% was installed successfully.
if /i not "%~1"=="/no-launch" start "" "%OUT%"
exit /b 0

:BUILD_FAILED
echo.
echo INSTALL FAILED. Please send a photo of this window.
pause
exit /b 1

:FIND_FACADE
if exist "%FX%\Facades\%1.dll" (
  set FACADE_REFS=%FACADE_REFS% /reference:"%FX%\Facades\%1.dll"
  exit /b
)
for /d %%D in ("%WINDIR%\Microsoft.NET\assembly\GAC_MSIL\%1\*") do if exist "%%D\%1.dll" set FACADE_REFS=%FACADE_REFS% /reference:"%%D\%1.dll"
exit /b
