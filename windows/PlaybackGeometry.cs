using System;

namespace TeleArchiveNative
{
    internal static class PlaybackGeometry
    {
        public static double Unit(double value) { return Double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(1, value)); }
        public static double Linear(double x, double width) { return width <= 0 ? 0 : Unit(x / width); }
        // Twelve o'clock is zero; the rest of the circumference runs clockwise.
        public static double Circular(double x, double y, double width, double height)
        {
            double angle = Math.Atan2(x - width / 2, height / 2 - y);
            if (angle < 0) angle += Math.PI * 2;
            return Unit(angle / (Math.PI * 2));
        }
        public static TimeSpan AtFraction(TimeSpan duration, double fraction)
        {
            return TimeSpan.FromTicks((long)Math.Round(Math.Max(0, duration.Ticks) * Unit(fraction)));
        }
        public static double Fit(double viewportWidth, double viewportHeight, double pixelWidth, double pixelHeight)
        {
            if (pixelWidth <= 0 || pixelHeight <= 0) return 1;
            return Math.Max(0.0001, Math.Min(Math.Max(1, viewportWidth) / pixelWidth, Math.Max(1, viewportHeight) / pixelHeight));
        }
    }
}
