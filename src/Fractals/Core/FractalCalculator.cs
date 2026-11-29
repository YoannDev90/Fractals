using System;

namespace Fractals
{
    /// <summary>
    /// Mathematical calculations for the supported fractals
    /// </summary>
    public static class FractalCalculator
    {
        /// <summary>
        /// Computes the fractal for the selected type
        /// </summary>
        public static int Calculate(FractalType type, double x0, double y0, int maxIter,
            double juliaReal, double juliaImag, out double lastX, out double lastY)
        {
            return type switch
            {
                FractalType.Mandelbrot => CalculateMandelbrot(x0, y0, maxIter, out lastX, out lastY),
                FractalType.Julia => CalculateJulia(x0, y0, maxIter, juliaReal, juliaImag, out lastX, out lastY),
                FractalType.BurningShip => CalculateBurningShip(x0, y0, maxIter, out lastX, out lastY),
                FractalType.Tricorn => CalculateTricorn(x0, y0, maxIter, out lastX, out lastY),
                FractalType.Newton => CalculateNewton(x0, y0, maxIter, out lastX, out lastY),
                _ => CalculateMandelbrot(x0, y0, maxIter, out lastX, out lastY)
            };
        }

        /// <summary>
        /// Mandelbrot: z = z² + c
        /// </summary>
        private static int CalculateMandelbrot(double x0, double y0, int maxIter, out double lastX, out double lastY)
        {
            // Points inside the main cardioid or the period-2 bulb never escape,
            // so skip the iteration loop entirely for them.
            double dx = x0 - 0.25;
            double ySquared = y0 * y0;
            double q = dx * dx + ySquared;
            if (q * (q + dx) <= 0.25 * ySquared)
            {
                lastX = 0;
                lastY = 0;
                return maxIter;
            }

            double xPlusOne = x0 + 1.0;
            if (xPlusOne * xPlusOne + ySquared <= 0.0625)
            {
                lastX = 0;
                lastY = 0;
                return maxIter;
            }

            double x = 0, y = 0;
            int iter = 0;
            while (iter < maxIter)
            {
                double x2 = x * x;
                double y2 = y * y;
                if (x2 + y2 > 4.0)
                    break;

                double xtemp = x2 - y2 + x0;
                y = 2.0 * x * y + y0;
                x = xtemp;
                iter++;
            }
            lastX = x;
            lastY = y;
            return iter;
        }

        /// <summary>
        /// Julia set: z = z² + c (with constant c)
        /// </summary>
        private static int CalculateJulia(double x0, double y0, int maxIter,
            double juliaReal, double juliaImag, out double lastX, out double lastY)
        {
            double x = x0, y = y0;
            int iter = 0;
            while (iter < maxIter)
            {
                double x2 = x * x;
                double y2 = y * y;
                if (x2 + y2 > 4.0)
                    break;

                double xtemp = x2 - y2 + juliaReal;
                y = 2.0 * x * y + juliaImag;
                x = xtemp;
                iter++;
            }
            lastX = x;
            lastY = y;
            return iter;
        }

        /// <summary>
        /// Burning Ship: z = (|Re(z)| + i|Im(z)|)² + c
        /// </summary>
        private static int CalculateBurningShip(double x0, double y0, int maxIter, out double lastX, out double lastY)
        {
            double x = 0, y = 0;
            int iter = 0;
            while (iter < maxIter)
            {
                double x2 = x * x;
                double y2 = y * y;
                if (x2 + y2 > 4.0)
                    break;

                double xtemp = x2 - y2 + x0;
                y = 2.0 * Math.Abs(x) * Math.Abs(y) + y0;
                x = xtemp;
                iter++;
            }
            lastX = x;
            lastY = y;
            return iter;
        }

        /// <summary>
        /// Tricorn (Mandelbar): z = conj(z)² + c
        /// </summary>
        private static int CalculateTricorn(double x0, double y0, int maxIter, out double lastX, out double lastY)
        {
            double x = 0, y = 0;
            int iter = 0;
            while (iter < maxIter)
            {
                double x2 = x * x;
                double y2 = y * y;
                if (x2 + y2 > 4.0)
                    break;

                double xtemp = x2 - y2 + x0;
                y = -2.0 * x * y + y0; // Conjugate
                x = xtemp;
                iter++;
            }
            lastX = x;
            lastY = y;
            return iter;
        }

        /// <summary>
        /// Newton Fractal: z = z - (z³ - 1) / (3z²)
        /// </summary>
        private static int CalculateNewton(double x0, double y0, int maxIter, out double lastX, out double lastY)
        {
            const double convergenceTolerance = 1e-10;
            // denom is |3z²|²; this threshold corresponds to |3z²| < 1e-12.
            const double singularDenominator = 1e-24;

            double x = x0, y = y0;
            int iter = 0;

            while (iter < maxIter)
            {
                // z squared
                double x2 = x * x - y * y;
                double y2 = 2 * x * y;

                // z cubed - 1
                double x3 = x2 * x - y2 * y - 1;
                double y3 = x2 * y + y2 * x;

                // 3z squared
                double denomX = 3 * x2;
                double denomY = 3 * y2;

                double denom = denomX * denomX + denomY * denomY;
                if (denom < singularDenominator) break;

                // (z cubed - 1) / (3z squared)
                double divX = (x3 * denomX + y3 * denomY) / denom;
                double divY = (y3 * denomX - x3 * denomY) / denom;

                x -= divX;
                y -= divY;

                if (Math.Abs(divX) < convergenceTolerance && Math.Abs(divY) < convergenceTolerance)
                    break;

                iter++;
            }
            lastX = x;
            lastY = y;
            return iter;
        }
    }
}
