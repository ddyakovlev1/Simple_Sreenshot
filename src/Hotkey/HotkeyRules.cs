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
