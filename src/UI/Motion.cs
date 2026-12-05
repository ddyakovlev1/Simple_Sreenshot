using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SimpleScreenshot.UI
{
    // A small 16 ms tween used by custom controls for hover and press states.
    public sealed class AnimatedFloat : IDisposable
    {
        private readonly Control _owner;
        private readonly Timer _timer = new Timer();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private float _from;
        private float _to;
        private float _value;
        private double _start;
        private int _duration;

        public AnimatedFloat(Control owner, float initial)
        {
            _owner = owner;
            _value = initial;
            _to = initial;
            _timer.Interval = 16;
            _timer.Tick += delegate { Tick(); };
        }

        public float Value
        {
            get { return _value; }
        }

        public void Set(float value)
        {
            _timer.Stop();
            _from = value;
            _to = value;
            _value = value;
            _owner.Invalidate();
        }

        public void To(float target, int duration)
        {
            if (Math.Abs(_to - target) < 0.0001f && _timer.Enabled)
                return;
            _from = _value;
            _to = target;
            _duration = Math.Max(1, duration);
            _start = _clock.Elapsed.TotalMilliseconds;
            if (!Motion.AnimationsEnabled)
            {
                _timer.Stop();
                _value = target;
                _owner.Invalidate();
                return;
            }
            _timer.Start();
        }

        private void Tick()
        {
            double t = (_clock.Elapsed.TotalMilliseconds - _start) / _duration;
            if (t >= 1.0)
            {
                _value = _to;
                _timer.Stop();
            }
            else
            {
                _value = _from + (_to - _from) * (float)Motion.EaseOut(t);
            }
            _owner.Invalidate();
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();
        }
    }

    public static class Motion
    {
        private const uint SPI_GETCLIENTAREAANIMATION = 0x1042;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint action, uint param, ref bool value, uint flags);

        public static bool AnimationsEnabled
        {
            get
            {
                try
                {
                    bool enabled = true;
                    if (SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, ref enabled, 0))
                        return enabled;
                }
                catch
                {
                }
                return true;
            }
        }

        public static double EaseOut(double t)
        {
            return CubicBezier(0.5, 1.0, 0.89, 1.0, Clamp(t));
        }

        public static double EaseInOut(double t)
        {
            return CubicBezier(0.65, 0.0, 0.35, 1.0, Clamp(t));
        }

        public static double EaseSwitch(double t)
        {
            return CubicBezier(0.3, 0.7, 0.4, 1.0, Clamp(t));
        }

        private static double Clamp(double t)
        {
            if (t < 0.0) return 0.0;
            if (t > 1.0) return 1.0;
            return t;
        }

        // CSS cubic-bezier(x1, y1, x2, y2, x): solve t for x, then return y(t).
        private static double CubicBezier(double x1, double y1, double x2, double y2, double x)
        {
            if (x <= 0.0) return 0.0;
            if (x >= 1.0) return 1.0;

            double t = x;
            for (int i = 0; i < 8; i++)
            {
                double currentX = Bezier(t, 0.0, x1, x2, 1.0);
                double error = currentX - x;
                if (Math.Abs(error) < 0.00001)
                    break;
                double derivative = BezierDerivative(t, 0.0, x1, x2, 1.0);
                if (Math.Abs(derivative) < 0.00001)
                    break;
                t -= error / derivative;
                if (t < 0.0) t = 0.0;
                if (t > 1.0) t = 1.0;
            }

            double low = 0.0;
            double high = 1.0;
            if (Math.Abs(Bezier(t, 0.0, x1, x2, 1.0) - x) > 0.0001)
            {
                for (int i = 0; i < 20; i++)
                {
                    double mid = (low + high) / 2.0;
                    if (Bezier(mid, 0.0, x1, x2, 1.0) < x)
                        low = mid;
                    else
                        high = mid;
                }
                t = (low + high) / 2.0;
            }

            return Bezier(t, 0.0, y1, y2, 1.0);
        }

        private static double Bezier(double t, double p0, double p1, double p2, double p3)
        {
            double u = 1.0 - t;
            return u * u * u * p0 + 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t * p3;
        }

        private static double BezierDerivative(double t, double p0, double p1, double p2, double p3)
        {
            double u = 1.0 - t;
            return 3.0 * u * u * (p1 - p0) + 6.0 * u * t * (p2 - p1) + 3.0 * t * t * (p3 - p2);
        }
    }
}
