using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using SimpleScreenshot.UI;

namespace SimpleScreenshot
{
    /// <summary>
    /// Полноэкранное окно поверх всех мониторов: показывает застывший снимок экрана,
    /// даёт выделить область мышью.
    /// </summary>
    internal sealed class CaptureOverlay : Form
    {
        private readonly Bitmap _shot;      // снимок всех мониторов
        private readonly Bitmap _dimmed;    // тот же снимок, затемнённый
        private readonly Rectangle _virtual; // координаты всех мониторов вместе

        private bool _dragging;
        private Point _start;
        private Rectangle _selection = Rectangle.Empty;
        private bool _finished;

        /// <summary>Готовый кадр. null — пользователь отменил.</summary>
        public Bitmap Result { get; private set; }

        public CaptureOverlay(Bitmap shot, Rectangle virtualScreen)
        {
            _shot = shot;
            _virtual = virtualScreen;
            _dimmed = MakeDimmed(shot);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            DoubleBuffered = true;
            Cursor = Cursors.Cross;
            Bounds = virtualScreen;
            Text = "Simple Screenshot";
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80; // WS_EX_TOOLWINDOW — не показывать в Alt+Tab
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Ставим окно точно на все мониторы в реальных пикселях.
            NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST,
                _virtual.X, _virtual.Y, _virtual.Width, _virtual.Height, NativeMethods.SWP_SHOWWINDOW);
            Activate();
            NativeMethods.SetForegroundWindow(Handle);
        }

        protected override void WndProc(ref Message m)
        {
            // Окно растянуто на мониторы с разным масштабом: не даём Windows менять его размер.
            if (m.Msg == NativeMethods.WM_DPICHANGED)
            {
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        // ---------- Действия ----------

        /// <summary>Снимок всего экрана (монитора, на котором сейчас курсор).</summary>
        public void CaptureFullScreen()
        {
            if (_finished)
                return;

            Rectangle screen = Screen.FromPoint(Cursor.Position).Bounds;
            screen.Offset(-_virtual.X, -_virtual.Y);
            screen.Intersect(new Rectangle(Point.Empty, _shot.Size));
            Finish(screen);
        }

        public void Cancel()
        {
            if (_finished)
                return;
            _finished = true;
            Close();
        }

        private void Finish(Rectangle area)
        {
            if (_finished)
                return;
            _finished = true;

            if (area.Width > 0 && area.Height > 0)
                Result = _shot.Clone(area, _shot.PixelFormat);

            Close();
        }

        // ---------- Мышь и клавиши ----------

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _start = e.Location;
                SetSelection(new Rectangle(e.Location, Size.Empty));
            }
            else if (e.Button == MouseButtons.Right)
            {
                Cancel();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
                SetSelection(Normalize(_start, e.Location));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !_dragging)
                return;

            _dragging = false;
            Rectangle area = Normalize(_start, e.Location);

            // Случайный клик без протягивания — остаёмся в режиме выбора.
            if (area.Width < 3 || area.Height < 3)
            {
                SetSelection(Rectangle.Empty);
                return;
            }

            area.Intersect(new Rectangle(Point.Empty, _shot.Size));
            Finish(area);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            // Запасной путь: глобальный сервис тоже присылает Esc/Shift, если окно не получило фокус.
            if (e.KeyCode == Keys.Escape)
                Cancel();
            else if (e.KeyCode == Keys.ShiftKey && !_dragging)
                CaptureFullScreen();
        }

        private static Rectangle Normalize(Point a, Point b)
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y),
                                      Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }

        // ---------- Отрисовка ----------

        private void SetSelection(Rectangle next)
        {
            Rectangle a = Expand(_selection);
            Rectangle b = Expand(next);
            _selection = next;

            if (a.IsEmpty && b.IsEmpty)
                return;
            Invalidate(a.IsEmpty ? b : b.IsEmpty ? a : Rectangle.Union(a, b));
        }

        // Область перерисовки: рамка плюс запас под подпись с размером.
        private static Rectangle Expand(Rectangle r)
        {
            if (r == Rectangle.Empty)
                return Rectangle.Empty;
            return Rectangle.FromLTRB(r.Left - 4, r.Top - 40, r.Right + 160, r.Bottom + 40);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Фон рисуем сами в OnPaint — так нет мерцания.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            Rectangle clip = e.ClipRectangle;
            g.DrawImage(_dimmed, clip, clip, GraphicsUnit.Pixel);

            if (_selection.Width > 0 && _selection.Height > 0)
            {
                g.DrawImage(_shot, _selection, _selection, GraphicsUnit.Pixel);

                g.PixelOffsetMode = PixelOffsetMode.Default;
                float k = DeviceDpi / 96f;
                using (var pen = new Pen(Tokens.Accent, Math.Max(1.5f, 1.5f * k)))
                    g.DrawRectangle(pen, _selection.X, _selection.Y, _selection.Width - 1, _selection.Height - 1);

                DrawSizeLabel(g);
            }

            DrawHint(g);
        }

        private void DrawSizeLabel(Graphics g)
        {
            string text = _selection.Width + " × " + _selection.Height;
            float k = DeviceDpi / 96f;
            using (Font font = Theme.MonoPx(13f))
            {
                Size textSize = TextRenderer.MeasureText(text, font, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int padX = Theme.S(Tokens.Space2, k);
                int padY = Theme.S(Tokens.Space1, k);
                int width = textSize.Width + padX * 2;
                int height = textSize.Height + padY * 2;

                int x = _selection.X;
                int y = _selection.Y - height - Theme.S(Tokens.Space2, k);
                if (y < 0)
                    y = _selection.Y + Theme.S(Tokens.Space2, k);
                if (x < 0)
                    x = 0;
                if (x + width > _shot.Width)
                    x = Math.Max(0, _shot.Width - width);

                Rectangle box = new Rectangle(x, y, width, height);
                using (GraphicsPath path = Theme.RoundRect(box, Theme.S(Tokens.RadiusMd, k)))
                {
                    using (SolidBrush brush = new SolidBrush(Tokens.Surface))
                        g.FillPath(brush, path);
                    Theme.DrawHairline(g, path, 28);
                }

                TextRenderer.DrawText(g, text, font, box, Tokens.Ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                    TextFormatFlags.SingleLine);
            }
        }

        private void DrawHint(Graphics g)
        {
            Rectangle screen = Screen.FromPoint(Cursor.Position).Bounds;
            screen.Offset(-_virtual.X, -_virtual.Y);
            Rectangle valid = new Rectangle(Point.Empty, _shot.Size);
            screen.Intersect(valid);
            if (screen.Width <= 0 || screen.Height <= 0)
                screen = valid;

            const string text = "Тяните, чтобы выбрать · Shift — весь экран · Esc — отмена";
            float k = DeviceDpi / 96f;
            using (Font font = Theme.Px(13f))
            {
                Size textSize = TextRenderer.MeasureText(text, font, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int padX = Theme.S(Tokens.Space4, k);
                int padY = Theme.S(Tokens.Space2, k);
                int width = textSize.Width + padX * 2;
                int height = textSize.Height + padY * 2;
                int maxWidth = screen.Width - Theme.S(Tokens.Space4, k) * 2;
                if (width > maxWidth)
                    width = Math.Max(1, maxWidth);

                int x = screen.Left + (screen.Width - width) / 2;
                int y = screen.Bottom - height - Theme.S(Tokens.Space4, k);
                Rectangle box = new Rectangle(x, y, width, height);

                using (GraphicsPath path = Theme.RoundRect(box, height / 2f))
                {
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(235, Tokens.Surface)))
                        g.FillPath(brush, path);
                    Theme.DrawHairline(g, path, 30);
                }

                TextRenderer.DrawText(g, text, font, box, Tokens.Ink2,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }

        private static Bitmap MakeDimmed(Bitmap source)
        {
            var result = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(result))
            using (var shade = new SolidBrush(Color.FromArgb(150, Tokens.Bg)))
            {
                g.DrawImage(source, new Rectangle(Point.Empty, source.Size));
                g.FillRectangle(shade, new Rectangle(Point.Empty, source.Size));
            }
            return result;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _dimmed.Dispose();
            base.Dispose(disposing);
        }
    }
}
