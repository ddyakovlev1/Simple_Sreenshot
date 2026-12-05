using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SimpleScreenshot.UI
{
    public enum LucideIcon
    {
        Check,
        X,
        RefreshCw,
        Settings,
        Copy,
        Eye,
        EyeOff,
        Globe,
        Plus,
        ArrowUp,
        Camera,
        FolderOpen,
        Volume2,
        Power
    }

    // Lucide paths on a 24x24 grid. Path data is copied from lucide-static
    // (ISC) so the desktop controls use the same glyphs as the web system.
    public static class Lucide
    {
        public static void Draw(Graphics g, RectangleF bounds, Color color, LucideIcon icon)
        {
            Draw(g, bounds, color, icon, 0f);
        }

        public static void Draw(Graphics g, RectangleF bounds, Color color, LucideIcon icon, float stroke)
        {
            using (GraphicsPath path = Build(icon))
            using (Matrix matrix = new Matrix())
            {
                matrix.Translate(bounds.X, bounds.Y);
                matrix.Scale(bounds.Width / 24f, bounds.Height / 24f);
                path.Transform(matrix);

                SmoothingMode old = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float thickness = (stroke > 0f ? stroke : Tokens.IconStroke) * bounds.Width / 24f;
                using (Pen pen = new Pen(color, Math.Max(0.75f, thickness)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, path);
                }
                g.SmoothingMode = old;
            }
        }

        private static GraphicsPath Build(LucideIcon icon)
        {
            GraphicsPath p = new GraphicsPath();
            switch (icon)
            {
                case LucideIcon.Check:
                    Add(p, "M20 6 9 17l-5-5");
                    break;
                case LucideIcon.X:
                    Add(p, "M18 6 6 18M6 6l12 12");
                    break;
                case LucideIcon.Plus:
                    Add(p, "M5 12h14M12 5v14");
                    break;
                case LucideIcon.ArrowUp:
                    Add(p, "M12 19V5M5 12l7-7 7 7");
                    break;
                case LucideIcon.RefreshCw:
                    Add(p, "M21 12a9 9 0 1 1-9-9c2.52 0 4.93 1 6.74 2.74L21 8");
                    Add(p, "M21 3v5h-5");
                    break;
                case LucideIcon.Camera:
                    Add(p, "M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3z");
                    Circle(p, 12, 13, 3);
                    break;
                case LucideIcon.FolderOpen:
                    Add(p, "m6 14 1.45-2.9A2 2 0 0 1 9.24 10H20a2 2 0 0 1 1.94 2.5l-1.55 6a2 2 0 0 1-1.94 1.5H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h3.93a2 2 0 0 1 1.66.9l.82 1.2a2 2 0 0 0 1.66.9H18a2 2 0 0 1 2 2v2");
                    break;
                case LucideIcon.Volume2:
                    Add(p, "M11 4.702a.705.705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.705.705 0 0 0 11 19.298z");
                    Add(p, "M16 9a5 5 0 0 1 0 6");
                    Add(p, "M19.364 18.364a9 9 0 0 0 0-12.728");
                    break;
                case LucideIcon.Power:
                    Add(p, "M12 2v10");
                    Add(p, "M18.4 6.6a9 9 0 1 1-12.77.04");
                    break;
                case LucideIcon.Settings:
                    Add(p, "M9.671 4.136a2.34 2.34 0 0 1 4.659 0 2.34 2.34 0 0 0 3.319 1.915 2.34 2.34 0 0 1 2.33 4.033 2.34 2.34 0 0 0 0 3.831 2.34 2.34 0 0 1-2.33 4.033 2.34 2.34 0 0 0-3.319 1.915 2.34 2.34 0 0 1-4.659 0 2.34 2.34 0 0 0-3.32-1.915 2.34 2.34 0 0 1-2.33-4.033 2.34 2.34 0 0 0 0-3.831A2.34 2.34 0 0 1 6.35 6.051a2.34 2.34 0 0 0 3.319-1.915");
                    Circle(p, 12, 12, 3);
                    break;
                case LucideIcon.Copy:
                    using (GraphicsPath rect = Theme.RoundRect(new RectangleF(8, 8, 14, 14), 2))
                        p.AddPath(rect, false);
                    Add(p, "M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2");
                    break;
                case LucideIcon.Eye:
                    Add(p, "M2.062 12.348a1 1 0 0 1 0-.696 10.75 10.75 0 0 1 19.876 0 1 1 0 0 1 0 .696 10.75 10.75 0 0 1-19.876 0");
                    Circle(p, 12, 12, 3);
                    break;
                case LucideIcon.EyeOff:
                    Add(p, "M10.733 5.076a10.744 10.744 0 0 1 11.205 6.575 1 1 0 0 1 0 .696 10.8 10.8 0 0 1-1.444 2.49");
                    Add(p, "M14.084 14.158a3 3 0 0 1-4.242-4.242");
                    Add(p, "M17.479 17.499a10.75 10.75 0 0 1-15.417-5.151 1 1 0 0 1 0-.696 10.75 10.75 0 0 1 4.446-5.143");
                    Add(p, "m2 2 20 20");
                    break;
                case LucideIcon.Globe:
                    Circle(p, 12, 12, 10);
                    Add(p, "M12 2a14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0-20");
                    Add(p, "M2 12h20");
                    break;
            }
            return p;
        }

        private static void Circle(GraphicsPath path, float cx, float cy, float r)
        {
            path.StartFigure();
            path.AddEllipse(cx - r, cy - r, r * 2f, r * 2f);
        }

        private static void Add(GraphicsPath path, string data)
        {
            SvgPath.Append(path, data);
        }

        // Minimal SVG path parser: M, L, H, V, C, S, Q, T, A, Z (absolute and
        // relative). Lucide uses only this subset.
        private static class SvgPath
        {
            private static readonly Regex Token = new Regex(
                @"[a-zA-Z]|[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?",
                RegexOptions.CultureInvariant);

            public static void Append(GraphicsPath path, string data)
            {
                List<string> tokens = new List<string>();
                foreach (Match match in Token.Matches(data))
                    tokens.Add(match.Value);

                int i = 0;
                char command = '\0';
                PointF start = PointF.Empty;
                PointF current = PointF.Empty;
                PointF previousControl = PointF.Empty;
                char previousCommand = '\0';

                while (i < tokens.Count)
                {
                    if (char.IsLetter(tokens[i][0]))
                    {
                        command = tokens[i][0];
                        i++;
                    }
                    else if (command == '\0')
                    {
                        i++;
                        continue;
                    }

                    char op = command;
                    bool relative = char.IsLower(op);
                    char upper = char.ToUpperInvariant(op);

                    if (upper == 'Z' || upper == 'z')
                    {
                        path.CloseFigure();
                        current = start;
                        previousControl = current;
                        previousCommand = 'Z';
                        command = '\0';
                        continue;
                    }

                    if (i >= tokens.Count)
                        break;

                    if (upper == 'M' || upper == 'L')
                    {
                        float x = Number(tokens, ref i);
                        float y = Number(tokens, ref i);
                        if (relative)
                        {
                            x += current.X;
                            y += current.Y;
                        }
                        if (upper == 'M')
                        {
                            path.StartFigure();
                            start = new PointF(x, y);
                            current = start;
                        }
                        else
                        {
                            path.AddLine(current.X, current.Y, x, y);
                            current = new PointF(x, y);
                        }
                        previousControl = current;
                        previousCommand = upper;
                        if (upper == 'M')
                            command = relative ? 'l' : 'L';
                        continue;
                    }

                    if (upper == 'H')
                    {
                        float x = Number(tokens, ref i);
                        if (relative) x += current.X;
                        path.AddLine(current.X, current.Y, x, current.Y);
                        current = new PointF(x, current.Y);
                        previousControl = current;
                        previousCommand = upper;
                        continue;
                    }

                    if (upper == 'V')
                    {
                        float y = Number(tokens, ref i);
                        if (relative) y += current.Y;
                        path.AddLine(current.X, current.Y, current.X, y);
                        current = new PointF(current.X, y);
                        previousControl = current;
                        previousCommand = upper;
                        continue;
                    }

                    if (upper == 'C')
                    {
                        PointF c1 = Point(tokens, ref i, relative, current);
                        PointF c2 = Point(tokens, ref i, relative, current);
                        PointF end = Point(tokens, ref i, relative, current);
                        path.AddBezier(current, c1, c2, end);
                        previousControl = c2;
                        current = end;
                        previousCommand = 'C';
                        continue;
                    }

                    if (upper == 'S')
                    {
                        PointF c1 = previousCommand == 'C' || previousCommand == 'S'
                            ? new PointF(2f * current.X - previousControl.X, 2f * current.Y - previousControl.Y)
                            : current;
                        PointF c2 = Point(tokens, ref i, relative, current);
                        PointF end = Point(tokens, ref i, relative, current);
                        path.AddBezier(current, c1, c2, end);
                        previousControl = c2;
                        current = end;
                        previousCommand = 'S';
                        continue;
                    }

                    if (upper == 'Q')
                    {
                        PointF c = Point(tokens, ref i, relative, current);
                        PointF end = Point(tokens, ref i, relative, current);
                        path.AddBezier(current,
                            new PointF(current.X + (c.X - current.X) * 2f / 3f, current.Y + (c.Y - current.Y) * 2f / 3f),
                            new PointF(end.X + (c.X - end.X) * 2f / 3f, end.Y + (c.Y - end.Y) * 2f / 3f),
                            end);
                        previousControl = c;
                        current = end;
                        previousCommand = 'Q';
                        continue;
                    }

                    if (upper == 'T')
                    {
                        PointF c = previousCommand == 'Q' || previousCommand == 'T'
                            ? new PointF(2f * current.X - previousControl.X, 2f * current.Y - previousControl.Y)
                            : current;
                        PointF end = Point(tokens, ref i, relative, current);
                        path.AddBezier(current,
                            new PointF(current.X + (c.X - current.X) * 2f / 3f, current.Y + (c.Y - current.Y) * 2f / 3f),
                            new PointF(end.X + (c.X - end.X) * 2f / 3f, end.Y + (c.Y - end.Y) * 2f / 3f),
                            end);
                        previousControl = c;
                        current = end;
                        previousCommand = 'T';
                        continue;
                    }

                    if (upper == 'A')
                    {
                        float rx = Number(tokens, ref i);
                        float ry = Number(tokens, ref i);
                        float rotation = Number(tokens, ref i);
                        bool large = Number(tokens, ref i) != 0f;
                        bool sweep = Number(tokens, ref i) != 0f;
                        float x = Number(tokens, ref i);
                        float y = Number(tokens, ref i);
                        if (relative)
                        {
                            x += current.X;
                            y += current.Y;
                        }
                        AddArc(path, current, new PointF(x, y), rx, ry, rotation, large, sweep);
                        current = new PointF(x, y);
                        previousControl = current;
                        previousCommand = 'A';
                        continue;
                    }

                    // Unknown command: skip one number to avoid an infinite loop.
                    i++;
                }
            }

            private static float Number(List<string> tokens, ref int i)
            {
                if (i >= tokens.Count)
                {
                    i++;
                    return 0f;
                }
                float value;
                if (!float.TryParse(tokens[i], NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    value = 0f;
                i++;
                return value;
            }

            private static PointF Point(List<string> tokens, ref int i, bool relative, PointF current)
            {
                float x = Number(tokens, ref i);
                float y = Number(tokens, ref i);
                return relative ? new PointF(current.X + x, current.Y + y) : new PointF(x, y);
            }

            private static void AddArc(GraphicsPath path, PointF from, PointF to,
                float rx, float ry, float rotation, bool large, bool sweep)
            {
                rx = Math.Abs(rx);
                ry = Math.Abs(ry);
                if (rx < 0.0001f || ry < 0.0001f)
                {
                    path.AddLine(from, to);
                    return;
                }

                double phi = rotation * Math.PI / 180.0;
                double cos = Math.Cos(phi);
                double sin = Math.Sin(phi);
                double dx = (from.X - to.X) / 2.0;
                double dy = (from.Y - to.Y) / 2.0;
                double x1 = cos * dx + sin * dy;
                double y1 = -sin * dx + cos * dy;

                double radii = (x1 * x1) / (rx * rx) + (y1 * y1) / (ry * ry);
                if (radii > 1.0)
                {
                    double scale = Math.Sqrt(radii);
                    rx = (float)(rx * scale);
                    ry = (float)(ry * scale);
                }

                double numerator = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1;
                double denominator = rx * rx * y1 * y1 + ry * ry * x1 * x1;
                double factor = Math.Sqrt(Math.Max(0.0, numerator / Math.Max(0.0001, denominator)));
                if (large == sweep)
                    factor = -factor;

                double cxp = factor * rx * y1 / ry;
                double cyp = -factor * ry * x1 / rx;
                double cx = cos * cxp - sin * cyp + (from.X + to.X) / 2.0;
                double cy = sin * cxp + cos * cyp + (from.Y + to.Y) / 2.0;

                double startAngle = Math.Atan2((y1 - cyp) / ry, (x1 - cxp) / rx);
                double endAngle = Math.Atan2((-y1 - cyp) / ry, (-x1 - cxp) / rx);
                double delta = endAngle - startAngle;
                if (!sweep && delta > 0.0)
                    delta -= Math.PI * 2.0;
                else if (sweep && delta < 0.0)
                    delta += Math.PI * 2.0;

                path.AddArc(
                    (float)(cx - rx),
                    (float)(cy - ry),
                    (float)(rx * 2.0),
                    (float)(ry * 2.0),
                    (float)(startAngle * 180.0 / Math.PI),
                    (float)(delta * 180.0 / Math.PI));
            }
        }
    }
}
