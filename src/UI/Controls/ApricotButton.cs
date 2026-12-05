using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SimpleScreenshot.UI.Controls
{
    public class ApricotButton : Control
    {
        private readonly AnimatedFloat _hover;
        private readonly AnimatedFloat _press;
        private readonly Timer _spinTimer = new Timer();
        private readonly Stopwatch _spinClock = Stopwatch.StartNew();
        private bool _spinning;
        private bool _pressed;

        public bool Primary { get; set; }
        public bool Plain { get; set; }
        public LucideIcon? Icon { get; set; }
        public ContentAlignment TextAlign { get; set; }
        public int TextInset { get; set; }

        public bool Spinning
        {
            get { return _spinning; }
            set
            {
                if (_spinning == value)
                    return;
                _spinning = value;
                if (value)
                {
                    _spinClock.Restart();
                    _spinTimer.Start();
                }
                else
                {
                    _spinTimer.Stop();
                }
                Invalidate();
            }
        }

        public ApricotButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            // Click is raised explicitly from OnMouseUp so a press that starts
            // outside the button cannot trigger it.
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            Height = 34;
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = Theme.Px(15f, FontWeight.Medium);
            BackColor = Tokens.Bg;
            ForeColor = Tokens.Ink;
            TextAlign = ContentAlignment.MiddleCenter;
            TextInset = -1;
            _hover = new AnimatedFloat(this, 0f);
            _press = new AnimatedFloat(this, 0f);
            _spinTimer.Interval = 16;
            _spinTimer.Tick += delegate { Invalidate(); };
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover.To(1f, Tokens.DurationHover);
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover.To(0f, Tokens.DurationHover);
            if (!_pressed)
                _press.To(0f, Tokens.DurationHover);
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Theme.NoteMouse();
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _pressed = true;
                Capture = true;
                if (CanFocus)
                    Focus();
                _press.To(1f, Tokens.DurationHover);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool click = e.Button == MouseButtons.Left && _pressed &&
                         Enabled && ClientRectangle.Contains(e.Location);
            if (e.Button == MouseButtons.Left)
            {
                _pressed = false;
                if (Capture)
                    Capture = false;
                _press.To(0f, Tokens.DurationHover);
            }
            base.OnMouseUp(e);
            if (click)
                OnClick(EventArgs.Empty);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture)
            {
                _pressed = false;
                _press.To(0f, Tokens.DurationHover);
            }
            base.OnMouseCaptureChanged(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
            {
                _pressed = false;
                if (Capture)
                    Capture = false;
                _hover.Set(0f);
                _press.Set(0f);
            }
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Space || keyData == Keys.Enter)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Theme.NoteKeyboard();
            Invalidate();
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parent = Parent != null ? Parent.BackColor : Tokens.Bg;
            g.Clear(parent);

            if (_press.Value > 0.001f)
            {
                float scale = 1f - 0.03f * _press.Value;
                g.TranslateTransform(Width / 2f, Height / 2f);
                g.ScaleTransform(scale, scale);
                g.TranslateTransform(-Width / 2f, -Height / 2f);
            }

            float k = DeviceDpi / 96f;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = (Plain ? Tokens.RadiusSm : Tokens.RadiusMd) * k;
            Color fill;
            Color ink;

            if (Plain)
            {
                fill = Theme.Mix(parent, Tokens.AccentSoft, _hover.Value);
                ink = Enabled ? Tokens.AccentText : Theme.Disabled(Tokens.AccentText, parent);
                if (_hover.Value > 0.001f)
                {
                    using (GraphicsPath path = Theme.RoundRect(r, radius))
                    using (SolidBrush brush = new SolidBrush(fill))
                        g.FillPath(brush, path);
                }
            }
            else
            {
                Color normal = Primary ? Tokens.AccentFill : Tokens.Surface2;
                Color hover = Primary ? Tokens.AccentFillHover : Tokens.Surface3;
                fill = Theme.Mix(normal, hover, _hover.Value);
                ink = Primary ? Tokens.OnAccent : Tokens.Ink;
                if (!Enabled)
                {
                    fill = Theme.Disabled(fill, parent);
                    ink = Theme.Disabled(ink, parent);
                }

                using (GraphicsPath path = Theme.RoundRect(r, radius))
                using (SolidBrush brush = new SolidBrush(fill))
                    g.FillPath(brush, path);

                using (GraphicsPath path = Theme.RoundRect(r, radius))
                    Theme.DrawHairline(g, path, 24);
            }

            if (Focused && Enabled)
            {
                using (GraphicsPath ring = Theme.RoundRect(new RectangleF(1.5f * k, 1.5f * k, Width - 3f * k, Height - 3f * k), radius))
                    Theme.DrawFocusRing(g, ring, 2.5f * k);
            }

            float iconSize = 16f * k;
            float iconW = Icon.HasValue ? iconSize : 0f;
            float gap = Icon.HasValue ? Tokens.Space2 * k : 0f;
            float pad = (TextInset >= 0 ? TextInset : (Plain ? Tokens.Space2 : Tokens.Space4)) * k;
            TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
                                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

            if (!Icon.HasValue)
            {
                Rectangle textRect = new Rectangle(0, 0, Width, Height);
                TextFormatFlags horizontal;
                switch (TextAlign)
                {
                    case ContentAlignment.MiddleLeft:
                    case ContentAlignment.TopLeft:
                    case ContentAlignment.BottomLeft:
                        textRect.X = (int)Math.Round(r.X + pad);
                        textRect.Width = Width - textRect.X;
                        horizontal = TextFormatFlags.Left;
                        break;
                    case ContentAlignment.MiddleRight:
                    case ContentAlignment.TopRight:
                    case ContentAlignment.BottomRight:
                        textRect.Width = (int)Math.Round(r.Right - pad);
                        horizontal = TextFormatFlags.Right;
                        break;
                    default:
                        horizontal = TextFormatFlags.HorizontalCenter;
                        break;
                }
                TextRenderer.DrawText(g, Text ?? "", Font, textRect, ink, flags | horizontal);
            }
            else
            {
                Size textSize = TextRenderer.MeasureText(Text ?? "", Font, Size.Empty, flags);
                float total = iconW + gap + textSize.Width;
                float start;
                switch (TextAlign)
                {
                    case ContentAlignment.MiddleLeft:
                    case ContentAlignment.TopLeft:
                    case ContentAlignment.BottomLeft:
                        start = r.X + pad;
                        break;
                    case ContentAlignment.MiddleRight:
                    case ContentAlignment.TopRight:
                    case ContentAlignment.BottomRight:
                        start = r.Right - pad - total;
                        break;
                    default:
                        start = r.X + (r.Width - total) / 2f;
                        break;
                }

                RectangleF iconRect = new RectangleF(start, r.Y + (r.Height - iconSize) / 2f, iconSize, iconSize);
                if (_spinning)
                {
                    GraphicsState state = g.Save();
                    float cx = iconRect.X + iconRect.Width / 2f;
                    float cy = iconRect.Y + iconRect.Height / 2f;
                    double cycle = (_spinClock.Elapsed.TotalMilliseconds % Tokens.DurationSpin) / Tokens.DurationSpin;
                    float angle = (float)(Motion.EaseInOut(cycle) * 360.0);
                    g.TranslateTransform(cx, cy);
                    g.RotateTransform(angle);
                    g.TranslateTransform(-cx, -cy);
                    Lucide.Draw(g, iconRect, ink, Icon.Value, 1.75f);
                    g.Restore(state);
                }
                else
                {
                    Lucide.Draw(g, iconRect, ink, Icon.Value, 1.75f);
                }

                float textX = start + iconW + gap;
                Rectangle textRect = new Rectangle((int)Math.Round(textX), 0,
                    Math.Max(0, Width - (int)Math.Round(textX)), Height);
                TextRenderer.DrawText(g, Text ?? "", Font, textRect, ink, flags | TextFormatFlags.Left);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hover.Dispose();
                _press.Dispose();
                _spinTimer.Stop();
                _spinTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
