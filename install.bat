@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

rem Установка: Program Files + автозапуск через Планировщик с наивысшими правами.
rem Нужны права администратора: без них PrtSc не работает поверх окон, запущенных от администратора.

net session >nul 2>&1
if errorlevel 1 (
    echo Нужны права администратора, Windows сейчас спросит разрешение...
    powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b 0
)

if not exist "SimpleScreenshot.exe" (
    echo Не найден SimpleScreenshot.exe рядом со скриптом. Сначала запустите build.bat.
    pause
    exit /b 1
)

set "DEST=%ProgramFiles%\SimpleScreenshot"

echo Останавливаю Simple Screenshot...
taskkill /IM SimpleScreenshot.exe /F >nul 2>&1
timeout /t 1 /nobreak >nul

if not exist "%DEST%" mkdir "%DEST%"
copy /Y "SimpleScreenshot.exe" "%DEST%\SimpleScreenshot.exe" >nul
if errorlevel 1 (
    echo Не удалось скопировать exe в "%DEST%".
    pause
    exit /b 1
)
echo Скопировано в "%DEST%".

rem Старый автозапуск через реестр больше не нужен: с ним стартовала бы вторая копия.
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v SimpleScreenshot /f >nul 2>&1

rem Старая копия в корне диска C: туда может писать любая программа, а запускать её с правами администратора небезопасно.
if exist "C:\SimpleScreenshot.exe" (
    del /F /Q "C:\SimpleScreenshot.exe"
    if exist "C:\SimpleScreenshot.exe" (echo Не удалось удалить C:\SimpleScreenshot.exe) else (echo Удалён старый C:\SimpleScreenshot.exe)
)

echo Запускаю Simple Screenshot...
start "" "%DEST%\SimpleScreenshot.exe"

rem Программа сама создаёт задачу автозапуска при старте — проверяем через несколько секунд.
timeout /t 5 /nobreak >nul
schtasks /Query /TN SimpleScreenshot >nul 2>&1
if errorlevel 1 (
    echo Задача автозапуска не появилась. Откройте настройки и включите «Запускать при входе».
) else (
    echo Задача автозапуска SimpleScreenshot создана.
)

echo Готово.
pause
