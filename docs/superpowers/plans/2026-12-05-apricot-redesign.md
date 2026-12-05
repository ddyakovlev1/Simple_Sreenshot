# SimpleScreenshot — Apricot и надёжный PrtSc: план реализации

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Перевести окно настроек, меню трея и оверлей SimpleScreenshot на дизайн-систему Apricot и сделать PrtSc надёжным в любой момент и на любой раскладке.

**Architecture:** WinForms-.NET Framework 4.8 без внешних зависимостей. Интерфейс собирается из собственных Apricot-контролов (токены, тема, Lucide, свитчи, кнопки, карточки), скопированных и адаптированных из IPTray. PrtSc обслуживает отдельный `HotkeyService` на своём STA-потоке: low-level хук, watchdog, polling-резерв и `RegisterHotKey`; UI только принимает событие и показывает оверлей.

**Tech Stack:** C# 5-совместимый синтаксис, WinForms, GDI+, .NET Framework 4.8, сборка `csc.exe`; GitHub Actions продолжает собирать через `dotnet build`.

**Spec:** `docs/superpowers/specs/2026-12-05-apricot-redesign-design.md`

## Global Constraints

- Только тёмная тема Apricot; hex-значения — только в `src/UI/Tokens.cs`.
- Иконки `src/app.ico` и `src/tray.ico` не менять; exe сохраняет текущую иконку.
- Никаких NuGet-пакетов и внешних DLL; всё в одном exe.
- Текст интерфейса — русский, действия — глаголами.
- Шрифт `Segoe UI Variable Text`, запасной `Segoe UI`; Lucide, линия 1.75, размеры 16/20/24.
- Синтаксис C# 5: без интерполяции строк, `?.`, `nameof`, expression-bodied members и `out var` — локальная сборка идёт in-box `csc.exe`.
- Поведение снимка не меняется: PNG, имя «Скриншот …», Shift — весь экран, Esc/ПКМ — отмена.
- Alt+PrtSc и Win+PrtSc не перехватываются.
- Все изменения — в репозитории `C:\Users\Danil\Documents\OpenCode\SimpleScreenshot`; установленный exe — `C:\SimpleScreenshot.exe`.

## Review Focus

- PrtSc при открытом меню трея: меню должно закрыться, оверлей — появиться поверх, снимок — сохраниться.
- Хук, снятый Windows: PrtSc всё равно должен сработать через polling/`RegisterHotKey`, а хук — переустановиться.
- Alt+PrtSc, Win+PrtSc и Numpad `*` (тот же scan code `0x37`) не должны открывать оверлей.
- PrtSc при открытых настройках или системном диалоге выбора папки: оверлей появляется, приложение не зависает, Esc отменяет.
- Смена раскладки RU/EN и масштаба/монитора: PrtSc ловится, оверлей покрывает весь виртуальный экран, подпись размера читается.

---

### Task 1: Каркас тестов и правила распознавания PrtSc

**Files:**
- Create: `src/Hotkey/HotkeyRules.cs`
- Create: `tests/TestRunner.cs`
- Create: `tests/Tests.cs`
- Create: `test.bat`
- Modify: `.gitignore`

**Interfaces:**
- Consumes: ничего.
- Produces:
  - `SimpleScreenshot.Hotkey.HotkeyRules.IsPrintScreen(int vkCode, int scanCode, bool extended) -> bool`
  - `SimpleScreenshot.Hotkey.HotkeyRules.ShouldPassThrough(bool altDown, bool winDown) -> bool`
  - `SimpleScreenshot.Hotkey.HotkeyRules.VkSnapshot = 0x2C`
  - `SimpleScreenshot.Tests.TestRunner.Main() -> int`

- [ ] **Step 1: Написать падающие тесты правил**

`tests/Tests.cs`:

```csharp
using System;
using SimpleScreenshot.Hotkey;

namespace SimpleScreenshot.Tests
{
    public static class HotkeyRulesTests
    {
        [Test] public static void PrintScreenByVirtualKey()
        {
            Assert.True(HotkeyRules.IsPrintScreen(0x2C, 0x37, true));
        }

        [Test] public static void PrintScreenByExtendedScanCode()
        {
            Assert.True(HotkeyRules.IsPrintScreen(0, 0x37, true));
            Assert.True(HotkeyRules.IsPrintScreen(0, 0x54, true));
        }

        [Test] public static void NumpadMultiplyIsNotPrintScreen()
        {
            Assert.True(!HotkeyRules.IsPrintScreen(0x6A, 0x37, false));
            Assert.True(!HotkeyRules.IsPrintScreen(0, 0x37, false));
        }

        [Test] public static void AltAndWinPassThrough()
        {
            Assert.True(HotkeyRules.ShouldPassThrough(true, false));
            Assert.True(HotkeyRules.ShouldPassThrough(false, true));
            Assert.True(!HotkeyRules.ShouldPassThrough(false, false));
        }
    }
}
```

`tests/TestRunner.cs` — взять из `C:\Users\Danil\Documents\OpenCode\IPTray\tests\TestRunner.cs`, заменить namespace на `SimpleScreenshot.Tests`. Атрибут `TestAttribute` и `Assert.Equal/True/Throws` сохранить.

`test.bat`:

```bat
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
```

- [ ] **Step 2: Запустить тесты и убедиться, что падают**

Run: `test.bat`
Expected: ошибка компиляции — `HotkeyRules` не существует.

- [ ] **Step 3: Реализовать `HotkeyRules`**

```csharp
namespace SimpleScreenshot.Hotkey
{
    internal static class HotkeyRules
    {
        public const int VkSnapshot = 0x2C;

        public static bool IsPrintScreen(int vkCode, int scanCode, bool extended)
        {
            if (vkCode == VkSnapshot) return true;
            return extended && (scanCode == 0x37 || scanCode == 0x54);
        }

        public static bool ShouldPassThrough(bool altDown, bool winDown)
        {
            return altDown || winDown;
        }
    }
}
```

- [ ] **Step 4: Запустить тесты и убедиться, что проходят**

Run: `test.bat`
Expected: `4 passed, 0 failed`, exit code 0.

- [ ] **Step 5: Добавить артефакты в `.gitignore` и закоммитить**

Дописать в `.gitignore`: `sources.rsp`, `SimpleScreenshot.exe`, `tests/*.exe`.

```bash
git add .gitignore src/Hotkey/HotkeyRules.cs tests/TestRunner.cs tests/Tests.cs test.bat
git commit -m "test: add hotkey rules and test harness"
```

---

### Task 2: Фундамент Apricot — токены, тема, движение, Lucide

**Files:**
- Create: `src/UI/Tokens.cs`
- Create: `src/UI/Theme.cs`
- Create: `src/UI/Motion.cs`
- Create: `src/UI/Lucide.cs`
- Modify: `tests/Tests.cs`

**Interfaces:**
- Consumes: ничего.
- Produces:
  - `SimpleScreenshot.UI.Tokens` — константы Apricot (`Bg`, `Surface`, `Surface2`, `Accent`, `RadiusLg`, `DurationHover`, `FontSans`, …).
  - `SimpleScreenshot.UI.Theme.Px(float px, FontWeight weight) -> Font`
  - `SimpleScreenshot.UI.Theme.MonoPx(float px, FontWeight weight) -> Font`
  - `SimpleScreenshot.UI.Theme.S(int px, float scale) -> int`
  - `SimpleScreenshot.UI.Theme.Mix(Color a, Color b, float t) -> Color`
  - `SimpleScreenshot.UI.Theme.RoundRect(RectangleF bounds, float radius) -> GraphicsPath`
  - `SimpleScreenshot.UI.Theme.DrawHairline(Graphics g, GraphicsPath path, int alpha)`
  - `SimpleScreenshot.UI.Theme.DrawFocusRing(Graphics g, GraphicsPath path, float width)`
  - `SimpleScreenshot.UI.Motion.EaseOut(double t) -> double`, `EaseSwitch`, `EaseInOut`, `AnimationsEnabled`
  - `SimpleScreenshot.UI.AnimatedFloat(Control owner, float initial)`, `.Value`, `.Set(float)`, `.To(float, int)`
  - `SimpleScreenshot.UI.Lucide.Draw(Graphics g, RectangleF bounds, Color color, LucideIcon icon, float stroke = 0)`
  - `LucideIcon`: `Camera`, `X`, `Check`, `Settings`, `FolderOpen`, `Volume2`, `Power`.

- [ ] **Step 1: Добавить падающие тесты темы и Lucide**

Дополнить `tests/Tests.cs`:

```csharp
using System.Drawing;
using SimpleScreenshot.UI;

public static class ThemeTests
{
    [Test] public static void MixEndpoints()
    {
        Assert.Equal(Tokens.Surface, Theme.Mix(Tokens.Surface, Tokens.Accent, 0f));
        Assert.Equal(Tokens.Accent, Theme.Mix(Tokens.Surface, Tokens.Accent, 1f));
    }

    [Test] public static void ScaleRounds()
    {
        Assert.Equal(5, Theme.S(4, 1.25f));
        Assert.Equal(4, Theme.S(4, 1f));
    }

    [Test] public static void EasingEndpoints()
    {
        Assert.Equal(0.0, Motion.EaseOut(0.0));
        Assert.Equal(1.0, Motion.EaseOut(1.0));
    }

    [Test] public static void LucideDrawsPixels()
    {
        using (Bitmap bmp = new Bitmap(24, 24))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            Lucide.Draw(g, new RectangleF(0, 0, 24, 24), Tokens.Ink, LucideIcon.Camera);
            bool found = false;
            for (int x = 0; x < 24 && !found; x++)
                for (int y = 0; y < 24; y++)
                    if (bmp.GetPixel(x, y).A > 0) { found = true; break; }
            Assert.True(found);
        }
    }
}
```

- [ ] **Step 2: Запустить тесты и убедиться, что падают**

Run: `test.bat`
Expected: ошибка компиляции — нет `Tokens`, `Theme`, `Motion`, `Lucide`.

- [ ] **Step 3: Добавить файлы**

- `Tokens.cs` — скопировать `_refs\apricot-design\tokens\Tokens.cs`, namespace `SimpleScreenshot.UI`.
- `Theme.cs` и `Motion.cs` — скопировать из `IPTray\src\UI\Theme.cs` и `Motion.cs`, namespace `SimpleScreenshot.UI`; убрать зависимость от `IPTray`.
- `Lucide.cs` — скопировать из `IPTray\src\UI\Lucide.cs`, namespace `SimpleScreenshot.UI`; добавить enum-кейсы `Camera`, `Settings`, `FolderOpen`, `Volume2`, `Power` и SVG-пути Lucide:
  - `Camera`: `M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3z` + circle `12,13,3`.
  - `FolderOpen`: `m6 14 1.45-2.9A2 2 0 0 1 9.24 10H20a2 2 0 0 1 1.94 2.5l-1.55 6a2 2 0 0 1-1.94 1.5H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h3.93a2 2 0 0 1 1.66.9l.82 1.2a2 2 0 0 0 1.66.9H18a2 2 0 0 1 2 2v2`.
  - `Volume2`: `M11 4.702a.705.705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.705.705 0 0 0 11 19.298z` + `M16 9a5 5 0 0 1 0 6` + `M19.364 18.364a9 9 0 0 0 0-12.728`.
  - `Power`: `M12 2v10` + `M18.4 6.6a9 9 0 1 1-12.77.04`.

- [ ] **Step 4: Запустить тесты**

Run: `test.bat`
Expected: `8 passed, 0 failed`.

- [ ] **Step 5: Коммит**

```bash
git add src/UI tests/Tests.cs
git commit -m "feat: add Apricot tokens, theme, motion and Lucide icons"
```

---

### Task 3: Контролы Apricot — свитч, кнопка, иконочная кнопка, карточка

**Files:**
- Create: `src/UI/Controls/Switch.cs`
- Create: `src/UI/Controls/ApricotButton.cs`
- Create: `src/UI/Controls/IconButton.cs`
- Create: `src/UI/Controls/Card.cs`
- Modify: `tests/Tests.cs`

**Interfaces:**
- Consumes: `Tokens`, `Theme`, `Motion`, `Lucide`, `LucideIcon`.
- Produces:
  - `Switch.IsOn -> bool`, `Switch.SetOn(bool on, bool animate = true)`, `event EventHandler Toggled`
  - `ApricotButton.Primary -> bool`, `.Plain -> bool`, `.Icon -> LucideIcon?`, `.TextInset -> int`
  - `IconButton.Icon -> LucideIcon`, `.ToolTip -> string`, `.Primary -> bool`
  - `Card` — панель с фоном `Surface`, скруглением `RadiusLg` и hairline.

- [ ] **Step 1: Добавить падающие UI-тесты**

Дополнить `tests/Tests.cs`:

```csharp
using System.Windows.Forms;
using SimpleScreenshot.UI.Controls;

public static class ControlTests
{
    [Test] public static void SwitchTogglesAndRaisesEvent()
    {
        using (Form host = new Form())
        using (Switch sw = new Switch())
        {
            host.Controls.Add(sw);
            int raised = 0;
            sw.Toggled += delegate { raised++; };
            sw.Toggle();
            Assert.True(sw.IsOn);
            Assert.Equal(1, raised);
            sw.SetOn(false, false);
            Assert.True(!sw.IsOn);
        }
    }

    [Test] public static void ControlsPaintWithoutErrors()
    {
        using (Form host = new Form())
        {
            host.Size = new Size(500, 200);
            Switch sw = new Switch(); sw.SetBounds(10, 10, 44, 26);
            ApricotButton btn = new ApricotButton(); btn.Text = "Сделать снимок"; btn.Primary = true; btn.SetBounds(70, 10, 160, 34);
            IconButton icon = new IconButton(); icon.Icon = LucideIcon.X; icon.SetBounds(240, 10, 36, 36);
            Card card = new Card(); card.SetBounds(10, 60, 300, 100);
            host.Controls.Add(sw); host.Controls.Add(btn); host.Controls.Add(icon); host.Controls.Add(card);
            using (Bitmap bmp = new Bitmap(500, 200))
                host.DrawToBitmap(bmp, new Rectangle(0, 0, 500, 200));
        }
    }
}
```

- [ ] **Step 2: Запустить тесты и убедиться, что падают**

Run: `test.bat`
Expected: ошибка компиляции — контролов нет.

- [ ] **Step 3: Скопировать и адаптировать контролы**

Взять `IPTray\src\UI\Controls\{Switch,ApricotButton,IconButton,Card}.cs`, namespace `SimpleScreenshot.UI.Controls`, ссылки на `Theme`/`Tokens`/`Motion`/`Lucide` — из `SimpleScreenshot.UI`. Ничего не менять в поведении и геометрии: 44×26, кнопка 34 px, круглая 36 px, карточка `Surface` + `RadiusLg`.

- [ ] **Step 4: Запустить тесты**

Run: `test.bat`
Expected: `10 passed, 0 failed`.

- [ ] **Step 5: Коммит**

```bash
git add src/UI/Controls tests/Tests.cs
git commit -m "feat: add Apricot switch, buttons and card controls"
```

---

### Task 4: `HotkeyService` — хук, watchdog, polling, RegisterHotKey

**Files:**
- Create: `src/Hotkey/HotkeyService.cs`
- Modify: `src/NativeMethods.cs`
- Modify: `tests/Tests.cs`

**Interfaces:**
- Consumes: `HotkeyRules`, `NativeMethods`.
- Produces:
  - `HotkeyService()`; `HotkeyService(Func<int, bool> keyDown)` — тестовый конструктор.
  - `event Action CaptureRequested` — вызывается из служебного потока.
  - `void Dispose()`
  - `internal bool HookInstalledForTest { get; }`
  - `internal void DropHookForTest()`
  - `internal void PollOnceForTest()`
  - `internal void TriggerForTest()`

- [ ] **Step 1: Написать падающие тесты**

Дополнить `tests/Tests.cs`:

```csharp
using System.Threading;
using SimpleScreenshot.Hotkey;

public static class HotkeyServiceTests
{
    [Test] public static void PollingFallbackFiresOnce()
    {
        bool pressed = false;
        using (HotkeyService service = new HotkeyService(delegate(int vk) { return pressed; }))
        {
            int fired = 0;
            service.CaptureRequested += delegate { Interlocked.Increment(ref fired); };
            Thread.Sleep(100);
            service.DropHookForTest();
            pressed = true;
            service.PollOnceForTest();
            pressed = false;
            service.PollOnceForTest();
            Thread.Sleep(100);
            Assert.Equal(1, fired);
        }
    }

    [Test] public static void DebounceIgnoresRepeatedTrigger()
    {
        bool pressed = false;
        using (HotkeyService service = new HotkeyService(delegate(int vk) { return pressed; }))
        {
            int fired = 0;
            service.CaptureRequested += delegate { Interlocked.Increment(ref fired); };
            service.TriggerForTest();
            service.TriggerForTest();
            Thread.Sleep(100);
            Assert.Equal(1, fired);
        }
    }

    [Test] public static void StartsAndStops()
    {
        using (HotkeyService service = new HotkeyService())
        {
            Thread.Sleep(100);
            Assert.True(service.HookInstalledForTest);
        }
    }
}
```

- [ ] **Step 2: Запустить тесты и убедиться, что падают**

Run: `test.bat`
Expected: ошибка компиляции — нет `HotkeyService`.

- [ ] **Step 3: Реализовать `HotkeyService` и P/Invoke**

Добавить в `NativeMethods`:
`RegisterHotKey`, `UnregisterHotKey`, `WM_HOTKEY = 0x0312`, `MOD_NOREPEAT = 0x4000`, `WM_APP = 0x8000`, `WM_QUIT = 0x0012`, `PostThreadMessage`, `GetMessage`, `TranslateMessage`, `DispatchMessage`.
`KBDLLHOOKSTRUCT` уже есть.

`HotkeyService`:
- В конструкторе создать поток `IsBackground = true`, `SetApartmentState(ApartmentState.STA)`, запустить `Run()`.
- `Run()`: создать скрытую `Form` (0×0, `ShowInTaskbar = false`, `FormBorderStyle = None`, `StartPosition = Manual`, `Location = new Point(-32000, -32000)`), подписаться на `HandleCreated`; установить хук; создать `System.Windows.Forms.Timer` с интервалом 40 мс для polling и 10 000 мс для watchdog; вызвать `Application.Run(form)`.
- `EnsureHook()`: если `_hook == IntPtr.Zero` — `SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0)`.
- `HookProc`: `KBDLLHOOKSTRUCT data`; `extended = (data.flags & 1) != 0`; если `HotkeyRules.IsPrintScreen(...)`:
  - `if (HotkeyRules.ShouldPassThrough(NativeMethods.IsKeyDown(VK_MENU), NativeMethods.IsKeyDown(VK_LWIN) || NativeMethods.IsKeyDown(VK_RWIN))) return CallNextHookEx(...)`
  - при `WM_KEYDOWN`/`WM_SYSKEYDOWN` вызвать `Raise()` с дебаунсом 500 мс; вернуть `new IntPtr(1)` и для down, и для up.
- `Raise()`: `if (Environment.TickCount - _lastFire < 500 && _lastFire != 0) return; _lastFire = Environment.TickCount; Action handler = CaptureRequested; if (handler != null) handler();`
- Polling: `_keyDown(VK_SNAPSHOT)`; при переходе false→true вызвать `Raise()`; если `_hook == IntPtr.Zero` — `EnsureHook()`.
- Watchdog: каждые 10 с вызывать `EnsureHook()`; для надёжности переустанавливать хук раз в 15 с: `UnhookWindowsHookEx`, `_hook = IntPtr.Zero`, `EnsureHook()`. (В тестах `HookInstalledForTest` проверяет не ноль.)
- `RegisterHotKey` на handle формы, id 1, `MOD_NOREPEAT`, `VK_SNAPSHOT`; в `WndProc` формы обработать `WM_HOTKEY` → `Raise()`. Если регистрация не удалась — молча продолжить.
- `Dispose()`: `BeginInvoke` на форме: остановить таймеры, `UnregisterHotKey`, `UnhookWindowsHookEx`, `form.Close()`, `Application.ExitThread()`; `Join(2000)`.
- `TriggerForTest()` → `Raise()` (без дебаунса? сделать с дебаунсом; тест ждёт один вызов).
- `PollOnceForTest()` → выполнить один шаг polling на потоке сервиса, дождаться завершения.
- `DropHookForTest()` → снять хук на потоке сервиса.
- `HookInstalledForTest` → `_hook != IntPtr.Zero` (синхронизировать через `Invoke`).

- [ ] **Step 4: Запустить тесты**

Run: `test.bat`
Expected: `13 passed, 0 failed`. Если `StartsAndStops` падает из-за отсутствия интерактивного рабочего стола — зафиксировать это в отчёте и проверить вручную на машине.

- [ ] **Step 5: Коммит**

```bash
git add src/Hotkey/HotkeyService.cs src/NativeMethods.cs tests/Tests.cs
git commit -m "feat: add resilient global Print Screen service"
```

---

### Task 5: Новое окно настроек и `--settings`

**Files:**
- Modify: `src/SettingsForm.cs` (полная замена)
- Modify: `src/TrayApp.cs`
- Modify: `src/Program.cs`
- Create: `src/UI/Controls/StatusLine.cs` (если нужна строка ошибки)
- Modify: `tests/Tests.cs` (smoke-тест контролов окна, если возможно без реестра)

**Interfaces:**
- Consumes: `Tokens`, `Theme`, `Lucide`, `Switch`, `ApricotButton`, `IconButton`, `Card`, `AppSettings`, `AutoStart`, `Resources`.
- Produces:
  - `SettingsForm(Icon appIcon)`
  - `event Action CaptureRequested`
  - `void ShowAndActivate()`
  - `TrayApp(string[] args)`; `--settings` открывает окно при старте.

- [ ] **Step 1: Написать smoke-тест раскладки окна**

`SettingsForm` трогает реестр и `AutoStart`, поэтому вместо конструктора тестируем отдельные контролы и `Theme`; добавьте тест, что `IconButton` с `LucideIcon.X` и `ApricotButton` с `Camera` рисуются без ошибок (уже покрыто Task 3). Дополнительно проверьте `SettingsForm` вручную после сборки — шаг 5.

- [ ] **Step 2: Переписать `SettingsForm`**

- `FormBorderStyle.None`, `ShowInTaskbar = true`, `StartPosition = CenterScreen`, `BackColor = Tokens.Bg`, `Font = Theme.Px(15f)`, `DoubleBuffered = true`, `KeyPreview = true`.
- `ClientSize` — ширина 480×scale, высота по содержимому; `MinimumSize`; `AutoScaleMode = None`.
- `CreateParams`: `CS_DROPSHADOW`; `OnHandleCreated`: `DwmSetWindowAttribute(Handle, 33, 1)` — круглые углы; `Region` — `RoundRect` радиус `RadiusXl`.
- Шапка: `PictureBox`/`Control` с `Resources.AppIcon()`, заголовок 20/600, подпись 13 `ink-2`, `IconButton(X)` справа; перетаскивание по шапке (`MouseDown/Move/Up`, `Capture`).
- Карточка 1: два ряда высотой 56: текст 15 `ink`, справа `Switch` 44×26; разделитель `Line` 1 px; свитчи вызывают `AppSettings`/`AutoStart.Apply` сразу; ошибка — `StatusLine` `danger` под рядом.
- Карточка 2: заголовок «Папка для скриншотов», путь 13 mono `ink-2` (перенос/эллипсис), кнопка-текст «Изменить»; `FolderBrowserDialog`; при выборе `AppSettings.SaveFolder = ...` сразу.
- Низ: подсказка 12 `ink-2` «PrtSc · Shift — весь экран · Esc — отмена»; `ApricotButton` «Закрыть» (серая) и «Сделать снимок» (`Primary = true`, `Icon = Camera`); primary вызывает `CaptureRequested`, secondary — `Close()`.
- `Esc` закрывает; `Enter` не должен случайно делать снимок, если фокус на свитче (свитч сам обрабатывает Enter).
- Никаких `MessageBox` для ошибок папки/автозапуска — только `StatusLine`.

- [ ] **Step 3: Обновить `TrayApp` и `Program`**

- `Program.Main(string[] args)` → `Application.Run(new TrayApp(args))`.
- `TrayApp` хранит `_openSettingsOnStart`; после создания трея `if (_openSettingsOnStart) _invoker.BeginInvoke(new Action(OpenSettings));`.
- `OpenSettings` создаёт `SettingsForm(_appIcon)`, подписывается на `CaptureRequested` → `BeginCaptureFromUi()`; `FormClosed` → `_settings = null`.
- `BeginCaptureFromUi()`: если меню открыто — закрыть; если `_overlay == null` — `StartCapture()`.

- [ ] **Step 4: Собрать и проверить вручную**

Run: `build.bat` (создать в Task 8; временно можно `csc` вручную) или `test.bat` для компиляции.
Expected: сборка без ошибок. Запустить `SimpleScreenshot.exe --settings`, сделать скриншот окна, проверить: тёмный фон, карточки, свитчи, нет светлых контролов, кнопки на месте, Esc закрывает.

- [ ] **Step 5: Коммит**

```bash
git add src/SettingsForm.cs src/TrayApp.cs src/Program.cs src/UI/Controls/StatusLine.cs
git commit -m "feat: rebuild settings window in Apricot style"
```

---

### Task 6: Тёмное меню трея и связка с `HotkeyService`

**Files:**
- Create: `src/UI/MenuModel.cs`
- Create: `src/UI/TrayMenuForm.cs`
- Modify: `src/TrayApp.cs`
- Modify: `tests/Tests.cs`

**Interfaces:**
- Consumes: `Tokens`, `Theme`, `Lucide`, `Motion`, `HotkeyService`, `SettingsForm`.
- Produces:
  - `MenuAction { Capture, Settings, Exit }`
  - `MenuItemModel { string Text; bool Separator; MenuAction Action; }`
  - `MenuModel.Build() -> IReadOnlyList<MenuItemModel>`
  - `TrayMenuForm(IReadOnlyList<MenuItemModel> items)`, `event Action<MenuAction> Command`, `void ShowAt(Point screenPoint)`

- [ ] **Step 1: Написать тест модели меню**

```csharp
using SimpleScreenshot.UI;

public static class MenuModelTests
{
    [Test] public static void MenuHasExpectedItems()
    {
        var items = MenuModel.Build();
        Assert.Equal(5, items.Count);
        Assert.Equal("Сделать снимок", items[0].Text);
        Assert.Equal(MenuAction.Capture, items[0].Action);
        Assert.True(items[1].Separator);
        Assert.Equal("Настройки…", items[2].Text);
        Assert.Equal(MenuAction.Settings, items[2].Action);
        Assert.True(items[3].Separator);
        Assert.Equal("Выход", items[4].Text);
        Assert.Equal(MenuAction.Exit, items[4].Action);
    }
}
```

- [ ] **Step 2: Запустить тесты и убедиться, что падают**

Run: `test.bat`
Expected: ошибка компиляции — нет `MenuModel`.

- [ ] **Step 3: Добавить `MenuModel` и `TrayMenuForm`**

- `MenuModel` — 5 пунктов из теста.
- `TrayMenuForm` — скопировать `IPTray\src\UI\TrayMenuForm.cs`, namespace `SimpleScreenshot.UI`, убрать `MenuItemModel.Checked/Enabled` (оставить `Enabled = true`), заменить `MenuAction` на локальный enum, `MenuModel` — на локальный. Пункты 30 px, ширина по тексту + 36/12, фон `Surface`, hover `Surface2` 140 мс, `radius-md`, DWM rounded corners, `CS_DROPSHADOW`.
- `ShowAt`: позиция у курсора, не выходить за рабочую область, `Show()`, `Activate()`, `Focus()`.
- `OnDeactivate` — `Close()`; `OnKeyDown` Esc/Enter/Up/Down как в IPTray.

- [ ] **Step 4: Подключить в `TrayApp`**

- Убрать `ContextMenuStrip`; создать `TrayMenuForm` по `MenuModel.Build()` при показе.
- `_tray.MouseUp`: правая кнопка → `ShowTrayMenu()`; левая двойной клик → `OpenSettings()`.
- `ShowTrayMenu`: закрыть старый, `_menu = new TrayMenuForm(MenuModel.Build())`, `Command += OnMenuCommand`, `ShowAt(Cursor.Position)`.
- `OnMenuCommand`: `Capture` → `BeginCaptureFromUi()`; `Settings` → `OpenSettings()`; `Exit` → `ExitThread()`.
- Создать `HotkeyService`; `CaptureRequested += delegate { _invoker.BeginInvoke(new Action(BeginCaptureFromUi)); };`.
- `BeginCaptureFromUi`: закрыть `_menu`, если открыт; если `_overlay == null` — `StartCapture()`.
- `ExitThreadCore`: `Dispose` меню, `Dispose` hotkey service.
- В `TrayApp` добавить `internal bool MenuOpenForTest { get { return _menu != null; } }` — не обязательно, но полезно.

- [ ] **Step 5: Запустить тесты и проверить вручную**

Run: `test.bat`
Expected: `14 passed, 0 failed`.

Запустить `SimpleScreenshot.exe`, открыть меню трея правой кнопкой, нажать PrtSc: меню должно закрыться, появиться оверлей; Esc — отмена. Проверить пункты «Сделать снимок», «Настройки…», «Выход».

- [ ] **Step 6: Коммит**

```bash
git add src/UI/MenuModel.cs src/UI/TrayMenuForm.cs src/TrayApp.cs tests/Tests.cs
git commit -m "feat: add dark tray menu and wire Print Screen service"
```

---

### Task 7: Оверлей выделения в стиле Apricot

**Files:**
- Modify: `src/CaptureOverlay.cs`
- Modify: `src/NativeMethods.cs` (если нужны константы)

**Interfaces:**
- Consumes: `Tokens`, `Theme`, `Lucide`.
- Produces: без изменений публичного API `CaptureOverlay(Bitmap shot, Rectangle virtualScreen)`, `Result`, `CaptureFullScreen()`, `Cancel()`.

- [ ] **Step 1: Переписать отрисовку**

- `OnPaint`: затемнение — `Color.FromArgb(150, Tokens.Bg)` поверх `_shot`; выделение — `_shot` без затемнения; рамка `Tokens.Accent`, толщина `Math.Max(1.5f, 1.5f * DeviceDpi / 96f)`, `PixelOffsetMode` как сейчас.
- Плашка размера: `Tokens.Surface`, радиус `RadiusMd`, padding `Space2`; текст `Theme.MonoPx(13)`, `Tokens.Ink`; позиция над выделением, если не помещается — внутри; тень/hairline через `Theme.DrawHairline`.
- Подсказка: нижняя часть активного монитора (монитор под курсором), по центру; `Tokens.Surface` с alpha 230, радиус `RadiusFull`, padding `Space3/Space2`, текст 13 `Ink2`: «Тяните, чтобы выбрать · Shift — весь экран · Esc — отмена»; hairline.
- Сохранить `Cursor = Cursors.Cross`, `TopMost`, `WS_EX_TOOLWINDOW`, `WM_DPICHANGED` ignore.
- Не менять логику выбора, `Finish`, `Cancel`, звук и сохранение.

- [ ] **Step 2: Собрать и проверить визуально**

Run: `test.bat` (компиляция), затем `SimpleScreenshot.exe`, PrtSc, выделить область мышью, сделать скриншот оверлея.
Expected: затемнение, оранжевая рамка, читаемая плашка размера, подсказка внизу; Shift делает полный снимок; Esc/ПКМ отменяют.

- [ ] **Step 3: Коммит**

```bash
git add src/CaptureOverlay.cs src/NativeMethods.cs
git commit -m "feat: restyle capture overlay in Apricot"
```

---

### Task 8: Сборка, установка, README и проверка

**Files:**
- Create: `build.bat`
- Modify: `README.md`
- Modify: `SimpleScreenshot.csproj` (только если нужно добавить новые файлы — SDK подхватывает сам)
- Modify: `.github/workflows/build.yml` (только если локальная сборка требует изменений; CI не ломать)

**Interfaces:**
- Consumes: всё приложение.
- Produces: `SimpleScreenshot.exe`, `build.bat`, обновлённый README.

- [ ] **Step 1: Добавить `build.bat`**

```bat
@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 1
dir /s /b src\*.cs > sources.rsp
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:src\app.ico /resource:src\tray.ico,tray.ico /resource:src\app.ico,app.ico /resource:src\shutter.wav,shutter.wav /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /out:SimpleScreenshot.exe @sources.rsp
exit /b %errorlevel%
```

- [ ] **Step 2: Обновить README**

- Раздел «Как пользоваться»: PrtSc работает в любой момент, включая открытое меню трея и настройки; Alt/Win+PrtSc не перехватываются.
- Раздел «Трей»: «Сделать снимок», «Настройки…», «Выход»; настройки сохраняются сразу.
- Раздел «Сборка»: `build.bat` для локальной сборки, `dotnet build` для CI.
- Упомянуть, что оформление — Apricot, иконка прежняя.

- [ ] **Step 3: Полная проверка**

Run:
1. `test.bat` → все тесты проходят.
2. `build.bat` → `SimpleScreenshot.exe` создан.
3. `git diff --stat -- src/app.ico src/tray.ico` → пусто (иконки не изменены).
4. Запуск `SimpleScreenshot.exe --settings` → скриншот окна; визуальная проверка.
5. PrtSc при открытом меню трея → меню закрылось, оверлей появился.
6. PrtSc после смены раскладки RU/EN → оверлей появился.
7. Alt+PrtSc и Win+PrtSc → оверлей не появился, системное поведение сохранилось.
8. Закрыть приложение, скопировать новый exe в `C:\SimpleScreenshot.exe`, запустить; PrtSc снова работает.
9. `Get-FileHash C:\SimpleScreenshot.exe -Algorithm SHA256` — зафиксировать хэш.

- [ ] **Step 4: Коммит**

```bash
git add build.bat README.md SimpleScreenshot.csproj .github/workflows/build.yml
git commit -m "build: add local build script and update docs"
```

---

## Self-Review

- **Spec coverage:** настройки (Task 5), меню (Task 6), оверлей (Task 7), PrtSc (Tasks 1, 4, 6), иконка без изменений (Global Constraints, Task 8), проверка и установка (Task 8). Все пункты спеки закрыты.
- **Step scan:** каждый шаг содержит либо тест с точными assertions, либо сигнатуру/файл, либо команду проверки. UI-шаги проверяются скриншотом и ручным сценарием, потому что WinForms-окно нельзя осмысленно проверить без интерактивного рабочего стола.
- **Type consistency:** `CaptureRequested` — `event Action`; `HookInstalledForTest` — `bool`; `TrayMenuForm.Command` — `event Action<MenuAction>`; `SettingsForm.CaptureRequested` — `event Action`; `MenuModel.Build()` — `IReadOnlyList<MenuItemModel>`.
- **Review Focus:** #1 — ручной сценарий Task 6; #2 — `PollingFallbackFiresOnce` Task 4; #3 — `NumpadMultiplyIsNotPrintScreen` и `AltAndWinPassThrough` Task 1; #4 — ручной сценарий Task 5/6; #5 — ручной сценарий Task 8.
- **Proportion:** план описывает интерфейсы и проверки, а не тела UI-методов; объём сопоставим со спекой.
