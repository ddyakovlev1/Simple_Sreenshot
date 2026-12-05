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
