using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SimpleScreenshot.UI.Controls
{
    public class Switch : Control
    {
        private bool _on;
        private float _knobT;
        private float _colorT;
        private float _fromKnob;
        private float _toKnob;
        private float _fromColor;
        private float _toColor;
        private double _startMs;
        private readonly Timer _timer = new Timer();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private bool _pressed;

        public event EventHandler Toggled;

        public Switch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Size = new Size(44, 26);
            TabStop = true;
            Cursor = Cursors.Hand;
            _timer.Interval = 16;
            _timer.Tick += delegate { Tick(); };
        }

        public bool IsOn
        {
            get { return _on; }
        }

        public void SetOn(bool on, bool animate = true)
        {
            if (_on == on)
            {
                Invalidate();
                return;
            }

            _on = on;
            float target = on ? 1f : 0f;
            if (!animate || !Motion.AnimationsEnabled)
            {
                _knobT = target;
                _colorT = target;
                _timer.Stop();
                Invalidate();
                return;
            }

            _fromKnob = _knobT;
            _toKnob = target;
            _fromColor = _colorT;
            _toColor = target;
            _startMs = _clock.Elapsed.TotalMilliseconds;
            _timer.Start();
        }

        public void Toggle()
        {
            SetOn(!_on, true);
            EventHandler handler = Toggled;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private void Tick()
        {
            double t = (_clock.Elapsed.TotalMilliseconds - _startMs) / Tokens.DurationSwitch;
            if (t >= 1.0)
            {
                _knobT = _toKnob;
                _colorT = _toColor;
                _timer.Stop();
            }
            else
            {
                double k = Motion.EaseSwitch(t);
                _knobT = _fromKnob + (_toKnob - _fromKnob) * (float)k;
                double ct = t * Tokens.DurationSwitch / Tokens.DurationTrack;
                if (ct > 1.0) ct = 1.0;
                double c = Motion.EaseOut(ct);
                _colorT = _fromColor + (_toColor - _fromColor) * (float)c;
            }
            Invalidate();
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
            }
            base.OnMouseDown(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
            {
                _pressed = false;
                if (Capture)
                    Capture = false;
            }
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool toggle = e.Button == MouseButtons.Left && _pressed &&
                          Enabled && ClientRectangle.Contains(e.Location);
            if (e.Button == MouseButtons.Left)
            {
                _pressed = false;
                if (Capture)
                    Capture = false;
            }
            base.OnMouseUp(e);
            if (toggle)
                Toggle();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture)
                _pressed = false;
            base.OnMouseCaptureChanged(e);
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
                Toggle();
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Tokens.Bg);

            float k = DeviceDpi / 96f;
            float w = Width;
            float h = Height;
            float radius = h / 2f;
            Color parent = Parent != null ? Parent.BackColor : Tokens.Bg;
            Color track = Blend(Tokens.TrackOff, Tokens.Accent, _colorT);
            if (!Enabled)
                track = Theme.Disabled(track, parent);

            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), radius))
            using (SolidBrush brush = new SolidBrush(track))
            {
                g.FillPath(brush, path);
            }

            float inset = 2f * k;
            float knob = h - inset * 2f;
            float x = inset + (w - inset * 2f - knob) * _knobT;
            Color knobColor = Enabled ? Tokens.Knob : Theme.Disabled(Tokens.Knob, parent);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(Enabled ? 105 : 55, 0, 0, 0)))
                g.FillEllipse(shadow, x, inset + 2f * k, knob, knob);
            using (SolidBrush knobBrush = new SolidBrush(knobColor))
                g.FillEllipse(knobBrush, x, inset, knob, knob);
            using (Pen ringPen = new Pen(Color.FromArgb(Enabled ? 26 : 14, 0, 0, 0), 1f))
                g.DrawEllipse(ringPen, x, inset, knob, knob);

            if (Focused && Enabled)
            {
                using (GraphicsPath ring = Theme.RoundRect(new RectangleF(1.5f * k, 1.5f * k, w - 3f * k, h - 3f * k), radius))
                    Theme.DrawFocusRing(g, ring, 2.5f * k);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
            }
            base.Dispose(disposing);
        }

        private static Color Blend(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }
}
