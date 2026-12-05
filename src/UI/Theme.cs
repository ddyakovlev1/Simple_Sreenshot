using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace SimpleScreenshot.UI
{
    public enum FontWeight
    {
        Regular = 400,
        Medium = 500,
        Semibold = 600,
        Bold = 700
    }

    public static class Theme
    {
        private const string FontSemibold = "Segoe UI Variable Text Semibold";
        private const string FontSemiboldFallback = "Segoe UI Semibold";

        // Desktop Apricot uses CSS pixels. WinForms fonts are measured in points:
        // 1 px at 96 DPI = 0.75 pt.
        public static Font Px(float sizePx, FontWeight weight)
        {
            return CreateWeightedFont(Tokens.FontSans, sizePx, weight);
        }

        public static Font Px(float sizePx)
        {
            return Px(sizePx, FontWeight.Regular);
        }

        public static Font MonoPx(float sizePx, FontWeight weight)
        {
            FontStyle style = weight >= FontWeight.Semibold ? FontStyle.Bold : FontStyle.Regular;
            return CreateFont("Consolas", sizePx * 72f / 96f, style, "Courier New");
        }

        public static Font MonoPx(float sizePx)
        {
            return MonoPx(sizePx, FontWeight.Regular);
        }

        private static Font CreateWeightedFont(string family, float sizePx, FontWeight weight)
        {
            float points = sizePx * 72f / 96f;
            if (weight >= FontWeight.Bold)
                return CreateFont(family, points, FontStyle.Bold);

            if (weight >= FontWeight.Medium)
            {
                try
                {
                    using (new FontFamily(FontSemibold))
                        return new Font(FontSemibold, points, FontStyle.Regular, GraphicsUnit.Point);
                }
                catch
                {
                }
                try
                {
                    using (new FontFamily(FontSemiboldFallback))
                        return new Font(FontSemiboldFallback, points, FontStyle.Regular, GraphicsUnit.Point);
                }
                catch
                {
                }
                return CreateFont(family, points, FontStyle.Bold);
            }

            return CreateFont(family, points, FontStyle.Regular);
        }

        public static int S(int px, float scale)
        {
            return (int)Math.Round(px * scale);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Disabled(Color color, Color parent)
        {
            return Mix(color, parent, 0.55f);
        }

        // 0.5 px white ring from Apricot shadow-sm / shadow-md, approximated for GDI+.
        public static void DrawHairline(Graphics g, GraphicsPath path, int alpha)
        {
            using (Pen pen = new Pen(Color.FromArgb(alpha, 255, 255, 255), 1f))
            {
                pen.Alignment = PenAlignment.Inset;
                g.DrawPath(pen, path);
            }
        }

        public static void DrawFocusRing(Graphics g, GraphicsPath path, float width)
        {
            if (!KeyboardFocus)
                return;
            using (Pen pen = new Pen(Tokens.FocusRing, width))
            {
                pen.Alignment = PenAlignment.Inset;
                pen.LineJoin = LineJoin.Round;
                g.DrawPath(pen, path);
            }
        }

        public static bool KeyboardFocus { get; private set; }

        public static void NoteKeyboard()
        {
            KeyboardFocus = true;
        }

        public static void NoteMouse()
        {
            KeyboardFocus = false;
        }

        public static GraphicsPath RoundRect(RectangleF bounds, float radius)
        {
            float d = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            GraphicsPath path = new GraphicsPath();
            if (d <= 0f)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Font Font(float size, FontStyle style)
        {
            return CreateFont(Tokens.FontSans, size, style);
        }

        public static Font Mono(float size, FontStyle style)
        {
            return CreateFont("Consolas", size, style, "Courier New");
        }

        private static Font CreateFont(string family, float size, FontStyle style, string fallback = null)
        {
            try
            {
                using (new FontFamily(family))
                {
                    return new Font(family, size, style, GraphicsUnit.Point);
                }
            }
            catch
            {
                string alt = fallback ?? Tokens.FontSansFallback;
                return new Font(alt, size, style, GraphicsUnit.Point);
            }
        }

        public static TextRenderingHint TextHint
        {
            get { return TextRenderingHint.ClearTypeGridFit; }
        }

        private static Bitmap _appIconBitmap;
        private static Icon _appIcon;
        private static Bitmap _globeBitmap;
        private static Icon _globeIcon;

        public static Icon AppIcon()
        {
            if (_appIcon != null)
                return _appIcon;

            _appIconBitmap = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(_appIconBitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (GraphicsPath tile = RoundRect(new RectangleF(0, 0, 31, 31), 7))
                using (SolidBrush brush = new SolidBrush(Tokens.Surface2))
                    g.FillPath(brush, tile);
                Lucide.Draw(g, new RectangleF(7, 7, 18, 18), Tokens.Accent, LucideIcon.Globe);
            }
            _appIcon = Icon.FromHandle(_appIconBitmap.GetHicon());
            return _appIcon;
        }

        public static Icon GlobeIcon(int size)
        {
            if (_globeIcon != null)
                return _globeIcon;

            _globeBitmap = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(_globeBitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Lucide.Draw(g, new RectangleF(4, 4, 24, 24), Tokens.Accent, LucideIcon.Globe);
            }
            _globeIcon = Icon.FromHandle(_globeBitmap.GetHicon());
            return _globeIcon;
        }
    }
}
