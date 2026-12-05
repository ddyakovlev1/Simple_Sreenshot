// Apricot — токены для десктопных приложений на C# (WinForms). Сгенерированы из tokens.json.
// Размеры заданы в пикселях при 96 DPI: умножайте на коэффициент DPI (k = DpiX / 96).
using System.Drawing;

namespace SimpleScreenshot.UI
{
    public static class Tokens
    {
        // Цвета (только тёмная тема)
        public static readonly Color Bg = Color.FromArgb(0x0f, 0x0f, 0x10);   // bg
        public static readonly Color Surface = Color.FromArgb(0x1c, 0x1c, 0x1e);   // surface
        public static readonly Color Surface2 = Color.FromArgb(0x2c, 0x2c, 0x2e);   // surface-2
        public static readonly Color Surface3 = Color.FromArgb(0x3a, 0x3a, 0x3c);   // surface-3
        public static readonly Color Line = Color.FromArgb(0x38, 0x38, 0x3a);   // line
        public static readonly Color ControlBorder = Color.FromArgb(0x8a, 0x8a, 0x8e);   // control-border
        public static readonly Color TrackOff = Color.FromArgb(0x48, 0x48, 0x4c);   // track-off
        public static readonly Color Knob = Color.FromArgb(0xff, 0xff, 0xff);   // knob
        public static readonly Color Ink = Color.FromArgb(0xf5, 0xf5, 0xf7);   // ink
        public static readonly Color Ink2 = Color.FromArgb(0xa1, 0xa1, 0xa6);   // ink-2
        public static readonly Color Ink3 = Color.FromArgb(0x8a, 0x8a, 0x8e);   // ink-3
        public static readonly Color Accent = Color.FromArgb(0xff, 0x7a, 0x1a);   // accent
        public static readonly Color AccentHover = Color.FromArgb(0xff, 0x8c, 0x3a);   // accent-hover
        public static readonly Color AccentFill = Color.FromArgb(0xc4, 0x50, 0x0a);   // accent-fill
        public static readonly Color AccentFillHover = Color.FromArgb(0xa8, 0x42, 0x0a);   // accent-fill-hover
        public static readonly Color OnAccent = Color.FromArgb(0xff, 0xff, 0xff);   // on-accent
        public static readonly Color AccentText = Color.FromArgb(0xff, 0x9a, 0x4d);   // accent-text
        public static readonly Color AccentSoft = Color.FromArgb(0x3a, 0x24, 0x14);   // accent-soft
        public static readonly Color FocusRing = Color.FromArgb(140, 255, 122, 26);   // focus-ring
        public static readonly Color Danger = Color.FromArgb(0xff, 0x6b, 0x61);   // danger
        public static readonly Color Success = Color.FromArgb(0x3d, 0xd1, 0x6a);   // success
        public static readonly Color Warning = Color.FromArgb(0xff, 0xcc, 0x33);   // warning

        // Отступы и скругления, px
        public const int Space1 = 4;
        public const int Space2 = 8;
        public const int Space3 = 12;
        public const int Space4 = 16;
        public const int Space6 = 24;
        public const int Space8 = 32;
        public const int SpaceIconGap = 10;
        public const int RadiusSm = 6;
        public const int RadiusMd = 10;
        public const int RadiusLg = 14;
        public const int RadiusXl = 20;
        public const int RadiusFull = 999;

        // Длительности анимаций, мс
        public const int DurationHover = 140;
        public const int DurationCheck = 150;
        public const int DurationTrack = 200;
        public const int DurationSwitch = 220;
        public const int DurationAppear = 320;
        public const int DurationFlip = 380;
        public const int DurationSpin = 750;

        // Иконки Lucide: толщина линии на сетке 24×24 (умножать на размер / 24)
        public const float IconStroke = 1.75f;

        // Шрифт: Segoe UI Variable Text (Windows 11), иначе Segoe UI
        public const string FontSans = "Segoe UI Variable Text";
        public const string FontSansFallback = "Segoe UI";
    }
}
