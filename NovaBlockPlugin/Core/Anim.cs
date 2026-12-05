using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace NovaBlockPlugin.Core
{
    public static class Anim
    {
        private static readonly Stopwatch Watch = Stopwatch.StartNew();
        private static Timer _timer;

        public static event Action Tick;

        public static double Time
        {
            get { return Watch.Elapsed.TotalSeconds; }
        }

        public static void Start()
        {
            if (_timer != null)
            {
                return;
            }
            _timer = new Timer();
            _timer.Interval = 16;
            _timer.Tick += (s, e) =>
            {
                if (Tick != null)
                {
                    Tick();
                }
            };
            _timer.Start();
        }

        public static double Pulse(double speed = 1.0, double min = 0.0, double max = 1.0)
        {
            double v = (Math.Sin(Time * speed) + 1.0) / 2.0;
            return min + (max - min) * v;
        }

        public static double Spin(double degreesPerSecond)
        {
            return (Time * degreesPerSecond) % 360.0;
        }

        public static float Ease(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Math.Max(0f, Math.Min(1f, t));
        }
    }
}
