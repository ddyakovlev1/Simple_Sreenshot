using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SimpleScreenshot.UI.Controls
{
    // A status dot followed by one line of text, used in footers.
    public class StatusLine : Control
    {
        public string Line = "";
        public Color Tone = Tokens.Ink3;
        public Color TextColor = Tokens.Ink2;

        public StatusLine()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 20;
            Font = Theme.Px(13f, FontWeight.Regular);
            BackColor = Tokens.Bg;
            ForeColor = Tokens.Ink2;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = DeviceDpi / 96f;
            g.Clear(Parent != null ? Parent.BackColor : Tokens.Bg);

            if (string.IsNullOrEmpty(Line))
                return;

            float dot = 8f * k;
            using (SolidBrush brush = new SolidBrush(Tone))
                g.FillEllipse(brush, 0f, (Height - dot) / 2f, dot, dot);

            int textLeft = (int)global::System.Math.Round(12f * k);
            TextRenderer.DrawText(g, Line, Font,
                new Rectangle(textLeft, 0, Width - textLeft, Height), TextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
