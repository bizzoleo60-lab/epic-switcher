@echo off
title Epic Switcher - creazione EXE
cd /d "%~dp0"

if /i not "%~1"=="update" goto build
echo Aggiornamento di Epic Switcher in corso...
echo Attendo la chiusura dell'app...
:wait
tasklist /fi "imagename eq EpicSwitcher.exe" 2>nul | find /i "EpicSwitcher.exe" >nul
if not errorlevel 1 (
  timeout /t 1 /nobreak >nul
  goto wait
)

:build
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Compilatore .NET non trovato. Serve .NET Framework 4.x ^(incluso in Windows 10/11^).
  pause
  exit /b 1
)
echo Creo EpicSwitcher.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /out:"EpicSwitcher.exe" /win32icon:"icon.ico" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll "EpicSwitcher.cs"
if errorlevel 1 (
  echo.
  echo Qualcosa e' andato storto: copia il testo qui sopra e mandalo a Claude.
  pause
  exit /b 1
)
echo Creo il collegamento sul desktop...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Desktop')+'\Epic Switcher.lnk'); $s.TargetPath='%~dp0EpicSwitcher.exe'; $s.WorkingDirectory='%~dp0'; $s.IconLocation='%~dp0EpicSwitcher.exe,0'; $s.Save()" >nul 2>&1
rem aggiorna la cache delle icone di Windows
ie4uinit.exe -show >nul 2>&1
echo.
echo Fatto! Avvio Epic Switcher...
start "" "EpicSwitcher.exe"
if /i "%~1"=="update" exit /b 0
timeout /t 3 >nul
