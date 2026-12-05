using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SimpleScreenshot.UI
{
    /// <summary>Тёмное контекстное меню у значка в трее.</summary>
    internal sealed class TrayMenuForm : Form
    {
        private const int ItemHeight = 30;
        private const int SeparatorHeight = 9;
        private const int Pad = 4;
        private const int TextLeft = 36;
        private const int RightPad = 12;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private readonly IReadOnlyList<MenuItemModel> _items;
        private readonly List<Rectangle> _bounds = new List<Rectangle>();
        private readonly Font _font;
        private readonly float _scale;
        private readonly AnimatedFloat _hoverAnim;
        private int _hover = -1;
        private int _selected = -1;

        public event Action<MenuAction> Command;

        public TrayMenuForm(IReadOnlyList<MenuItemModel> items)
        {
            _items = items;
            using (Graphics graphics = CreateGraphics())
                _scale = graphics.DpiX / 96f;
            _font = Theme.Px(13f);
            _hoverAnim = new AnimatedFloat(this, 0f);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Tokens.Surface;
            ForeColor = Tokens.Ink;
            Font = _font;
            DoubleBuffered = true;
            KeyPreview = true;
            TabStop = true;

            LayoutItems();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                cp.ExStyle |= 0x00000080;    // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int round = 1;
                DwmSetWindowAttribute(Handle, 33, ref round, 4);
                int noBorder = unchecked((int)0xFFFFFFFE);
                DwmSetWindowAttribute(Handle, 34, ref noBorder, 4);
            }
            catch (Exception)
            {
            }
        }

        private int S(int px)
        {
            return Theme.S(px, _scale);
        }

        private void LayoutItems()
        {
            int width = S(220);
            int height = S(Pad * 2);
            int textLeft = S(TextLeft);
            int rightPad = S(RightPad);
            foreach (MenuItemModel item in _items)
            {
                int itemHeight = item.Separator ? S(SeparatorHeight) : S(ItemHeight);
                Rectangle rect = new Rectangle(S(Pad), height, 0, itemHeight);
                if (!item.Separator)
                {
                    int textWidth = TextRenderer.MeasureText(item.Text ?? "", _font).Width;
                    width = Math.Max(width, textLeft + textWidth + rightPad);
                }
                _bounds.Add(rect);
                height += itemHeight;
            }

            ClientSize = new Size(width, height);
            for (int i = 0; i < _bounds.Count; i++)
            {
                Rectangle r = _bounds[i];
                _bounds[i] = new Rectangle(r.X, r.Y, width - S(Pad * 2), r.Height);
            }
        }

        public void ShowAt(Point screenPoint)
        {
            Rectangle area = Screen.FromPoint(screenPoint).WorkingArea;
            int x = screenPoint.X - Width + 12;
            int y = screenPoint.Y - Height - 12;
            if (x < area.Left + 4) x = area.Left + 4;
            if (y < area.Top + 4) y = screenPoint.Y + 12;
            if (x + Width > area.Right - 4) x = area.Right - Width - 4;
            if (y + Height > area.Bottom - 4) y = area.Bottom - Height - 4;

            Location = new Point(x, y);
            Theme.NoteMouse();
            _hoverAnim.Set(0f);
            _selected = -1;
            Show();
            Activate();
            Focus();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Tokens.Bg);

            using (GraphicsPath surface = Theme.RoundRect(
                new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), S(Tokens.RadiusMd)))
            {
                using (SolidBrush brush = new SolidBrush(Tokens.Surface))
                    g.FillPath(brush, surface);
                Theme.DrawHairline(g, surface, 18);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                MenuItemModel item = _items[i];
                Rectangle r = _bounds[i];

                if (item.Separator)
                {
                    using (Pen line = new Pen(Tokens.Line))
                        g.DrawLine(line, S(Pad + 8), r.Y + r.Height / 2,
                            Width - S(Pad + 8), r.Y + r.Height / 2);
                    continue;
                }

                float highlight = i == _selected ? 1f : 0f;
                if (i == _hover)
                    highlight = _hoverAnim.Value;
                if (highlight > 0.001f)
                {
                    Color fill = Theme.Mix(Tokens.Surface, Tokens.Surface2, highlight);
                    using (GraphicsPath path = Theme.RoundRect(
                        new RectangleF(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), S(Tokens.RadiusSm)))
                    using (SolidBrush brush = new SolidBrush(fill))
                        g.FillPath(brush, path);
                }

                TextRenderer.DrawText(g, item.Text ?? "", _font,
                    new Rectangle(r.X + S(TextLeft), r.Y, r.Width - S(TextLeft), r.Height),
                    Tokens.Ink,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
                    TextFormatFlags.NoPrefix);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTest(e.Location);
            Theme.NoteMouse();
            if (hit != _hover)
            {
                _hover = hit;
                if (hit >= 0) _selected = hit;
                _hoverAnim.Set(0f);
                if (hit >= 0)
                    _hoverAnim.To(1f, Tokens.DurationHover);
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = -1;
            _selected = -1;
            _hoverAnim.To(0f, Tokens.DurationHover);
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Theme.NoteMouse();
            int hit = HitTest(e.Location);
            if (e.Button == MouseButtons.Left && hit >= 0 && !_items[hit].Separator)
                InvokeItem(hit);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Theme.NoteKeyboard();
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Enter)
            {
                if (_selected >= 0)
                    InvokeItem(_selected);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
            {
                int direction = e.KeyCode == Keys.Down ? 1 : -1;
                int index = _selected;
                for (int i = 0; i < _items.Count; i++)
                {
                    index += direction;
                    if (index < 0) index = _items.Count - 1;
                    if (index >= _items.Count) index = 0;
                    if (!_items[index].Separator)
                    {
                        _selected = index;
                        Invalidate();
                        break;
                    }
                }
                e.Handled = true;
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Close();
        }

        private int HitTest(Point point)
        {
            for (int i = 0; i < _bounds.Count; i++)
                if (_bounds[i].Contains(point))
                    return i;
            return -1;
        }

        private void InvokeItem(int index)
        {
            MenuAction action = _items[index].Action;
            Close();
            Action<MenuAction> handler = Command;
            if (handler != null)
                handler(action);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath path = Theme.RoundRect(
                new RectangleF(0, 0, Width - 1, Height - 1), S(Tokens.RadiusMd)))
                Region = new Region(path);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _font.Dispose();
                _hoverAnim.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
