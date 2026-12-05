using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SimpleScreenshot.UI.Controls
{
    public class IconButton : Control
    {
        private readonly AnimatedFloat _hover;
        private readonly AnimatedFloat _press;
        private string _toolTip;
        private readonly ToolTip _tip = new ToolTip();

        public LucideIcon Icon { get; set; }
        public bool Primary { get; set; }

        public string ToolTip
        {
            get { return _toolTip; }
            set
            {
                _toolTip = value;
                _tip.SetToolTip(this, value ?? "");
            }
        }

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Size = new Size(36, 36);
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = Tokens.Bg;
            _hover = new AnimatedFloat(this, 0f);
            _press = new AnimatedFloat(this, 0f);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover.To(1f, Tokens.DurationHover);
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover.To(0f, Tokens.DurationHover);
            _press.To(0f, Tokens.DurationHover);
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Theme.NoteMouse();
            _press.To(1f, Tokens.DurationHover);
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _press.To(0f, Tokens.DurationHover);
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
                OnClick(EventArgs.Empty);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
            {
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
            RectangleF circle = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color normal = Primary ? Tokens.AccentFill : Tokens.Surface2;
            Color hover = Primary ? Tokens.AccentFillHover : Tokens.Surface3;
            Color fill = Theme.Mix(normal, hover, _hover.Value);
            Color ink = Primary ? Tokens.OnAccent : (_hover.Value > 0.5f ? Tokens.Ink : Tokens.Ink2);
            if (!Primary)
                ink = Theme.Mix(Tokens.Ink2, Tokens.Ink, _hover.Value);
            if (!Enabled)
            {
                fill = Theme.Disabled(fill, parent);
                ink = Theme.Disabled(ink, parent);
            }

            using (SolidBrush brush = new SolidBrush(fill))
                g.FillEllipse(brush, circle);
            using (GraphicsPath hair = new GraphicsPath())
            {
                hair.AddEllipse(circle);
                Theme.DrawHairline(g, hair, 24);
            }

            float icon = 20f * k;
            float offset = (Width - icon) / 2f;
            Lucide.Draw(g, new RectangleF(offset, offset, icon, icon), ink, Icon, Primary ? 2f : 1.75f);

            if (Focused && Enabled)
            {
                using (GraphicsPath ring = new GraphicsPath())
                {
                    ring.AddEllipse(new RectangleF(1.5f * k, 1.5f * k, Width - 3f * k, Height - 3f * k));
                    Theme.DrawFocusRing(g, ring, 2.5f * k);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hover.Dispose();
                _press.Dispose();
                _tip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
