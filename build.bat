@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 1
dir /s /b src\*.cs > sources.rsp
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:src\app.ico /win32manifest:app.manifest /resource:src\tray.ico,tray.ico /resource:src\app.ico,app.ico /resource:src\shutter.wav,shutter.wav /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /out:SimpleScreenshot.exe @sources.rsp
exit /b %errorlevel%
