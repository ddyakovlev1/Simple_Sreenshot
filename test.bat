@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 1
dir /s /b src\*.cs > sources.rsp
"%CSC%" /nologo /codepage:65001 /target:exe /main:SimpleScreenshot.Tests.TestRunner /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /out:tests\SimpleScreenshot.Tests.exe @sources.rsp tests\TestRunner.cs tests\Tests.cs
if errorlevel 1 exit /b 1
tests\SimpleScreenshot.Tests.exe
exit /b %errorlevel%
