using Avalonia.Media;
using System;

namespace Fractals
{
    /// <summary>
    /// Color management for fractal rendering
    /// </summary>
    public static class FractalColorizer
    {
        private const int PaletteSize = 3600;
        private const double Ln2 = 0.6931471805599453;
        public const int PaletteLength = PaletteSize;
        public const double PaletteScale = PaletteSize / 360.0;

        private static double _saturation = 0.8;
        private static double _value = 1.0;
        private static double _hueMultiplier = 3.0;
        private static uint[] _palette = BuildPalette(0.8, 1.0);

        public static double HueMultiplier => _hueMultiplier;

        /// <summary>
        /// Copy of the current palette, used by GPU rendering.
        /// </summary>
        public static uint[] GetPalette() => (uint[])_palette.Clone();

        /// <summary>
        /// Configures the color palette (saturation, value, hue cycles).
        /// </summary>
        public static void Configure(double saturation, double value, double hueMultiplier)
        {
            _saturation = saturation;
            _value = value;
            _hueMultiplier = hueMultiplier;
            _palette = BuildPalette(saturation, value);
        }

        private static uint[] BuildPalette(double saturation, double value)
        {
            var palette = new uint[PaletteSize];
            for (int i = 0; i < PaletteSize; i++)
            {
                double hue = i * (360.0 / PaletteSize);
                palette[i] = HsvToArgb(hue, saturation, value);
            }
            return palette;
        }

        /// <summary>
        /// Computes the ARGB color (0xAARRGGBB) of a pixel.
        /// </summary>
        public static uint GetArgb(int iter, int maxIter, double lastX, double lastY)
            => GetArgb(iter, maxIter, lastX, lastY, 360.0 * _hueMultiplier / maxIter);

        /// <summary>
        /// Computes the ARGB color using a precomputed hue scale (degrees per iteration).
        /// </summary>
        public static uint GetArgb(int iter, int maxIter, double lastX, double lastY, double hueScale)
        {
            if (iter >= maxIter)
                return 0xFF000000;

            double r2 = lastX * lastX + lastY * lastY;
            double smooth = iter + 1 - Math.Log2(0.5 * Math.Log(r2));
            if (double.IsNaN(smooth) || double.IsInfinity(smooth))
                smooth = iter;

            double hue = smooth * hueScale % 360.0;
            if (hue < 0)
                hue += 360.0;

            int index = (int)(hue * PaletteScale);
            if (index < 0)
                index = 0;
            if (index >= PaletteSize)
                index = PaletteSize - 1;

            return _palette[index];
        }

        /// <summary>
        /// Newton-specific color: hue follows the reached root
        /// (z³ = 1) and brightness follows the convergence speed.
        /// </summary>
        public static uint GetNewtonArgb(int iter, int maxIter, double lastX, double lastY)
        {
            if (iter >= maxIter)
                return 0xFF000000;

            double angle = Math.Atan2(lastY, lastX);
            int root = (int)Math.Floor((angle + Math.PI) / (2.0 * Math.PI) * 3.0) % 3;
            if (root < 0)
                root += 3;

            double t = Math.Clamp(iter / (double)maxIter, 0.0, 1.0);
            double hue = (root * 120.0 + t * 60.0) % 360.0;
            double value = 0.55 + 0.45 * (1.0 - t);

            return HsvToArgb(hue, 0.75, value);
        }

        /// <summary>
        /// Computes a pixel color (compatibility helper).
        /// </summary>
        public static Color GetColor(int iter, int maxIter, double lastX, double lastY)
        {
            if (iter >= maxIter)
                return Colors.Black;

            double zn = Math.Sqrt(lastX * lastX + lastY * lastY);
            double smooth = iter + 1 - Math.Log(Math.Log(zn)) / Ln2;
            if (double.IsNaN(smooth) || double.IsInfinity(smooth))
                smooth = iter;

            double hue = 360.0 * (smooth / maxIter * _hueMultiplier) % 360.0;

            return HsvToColor(hue, _saturation, _value);
        }

        private static uint HsvToArgb(double h, double s, double v)
        {
            h %= 360;
            if (h < 0) h += 360;
            int hi = (int)(h / 60) % 6;
            double f = h / 60 - Math.Floor(h / 60);
            v *= 255;
            byte p = (byte)(v * (1 - s));
            byte q = (byte)(v * (1 - f * s));
            byte t = (byte)(v * (1 - (1 - f) * s));
            byte vb = (byte)v;

            return hi switch
            {
                0 => Pack(vb, t, p),
                1 => Pack(q, vb, p),
                2 => Pack(p, vb, t),
                3 => Pack(p, q, vb),
                4 => Pack(t, p, vb),
                _ => Pack(vb, p, q)
            };
        }

        private static uint Pack(byte r, byte g, byte b)
            => 0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b;

        /// <summary>
        /// Converts an HSV color to RGB
        /// </summary>
        private static Color HsvToColor(double h, double s, double v)
        {
            h %= 360;
            if (h < 0) h += 360;
            int hi = (int)(h / 60) % 6;
            double f = h / 60 - Math.Floor(h / 60);
            v *= 255;
            byte p = (byte)(v * (1 - s));
            byte q = (byte)(v * (1 - f * s));
            byte t = (byte)(v * (1 - (1 - f) * s));
            byte vb = (byte)v;

            return hi switch
            {
                0 => Color.FromArgb(255, vb, t, p),
                1 => Color.FromArgb(255, q, vb, p),
                2 => Color.FromArgb(255, p, vb, t),
                3 => Color.FromArgb(255, p, q, vb),
                4 => Color.FromArgb(255, t, p, vb),
                _ => Color.FromArgb(255, vb, p, q)
            };
        }
    }
}
