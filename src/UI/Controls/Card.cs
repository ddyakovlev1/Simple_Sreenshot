using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SimpleScreenshot.UI.Controls
{
    public class Card : Panel
    {
        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Tokens.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float k = DeviceDpi / 96f;
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Tokens.Bg);
            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Tokens.RadiusLg * k))
            {
                using (SolidBrush brush = new SolidBrush(Tokens.Surface))
                    e.Graphics.FillPath(brush, path);
                Theme.DrawHairline(e.Graphics, path, 16);
            }
        }
    }
}
