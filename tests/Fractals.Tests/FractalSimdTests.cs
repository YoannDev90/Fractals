using System.Reflection;
using Xunit;

namespace Fractals.Tests;

public class FractalSimdTests
{
    [Fact]
    public void NewtonSimdRow_MatchesScalarColors()
    {
        var method = typeof(FractalView).GetMethod(
            "ComputeNewtonRowSimd",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        const int width = 37;
        int[] maxIterations = { 1, 3, 10, 100, 300 };
        double[] rows = { -1.5, -0.2, 0.0, 0.37, 1.1 };
        var xCoords = new double[width];
        for (int px = 0; px < width; px++)
            xCoords[px] = -2.0 + 4.0 * px / (width - 1);

        foreach (int maxIter in maxIterations)
        {
            foreach (double y0 in rows)
            {
                var actual = new uint[width];
                method!.Invoke(null, new object[] { actual, 0, xCoords, width, y0, maxIter });

                for (int px = 0; px < width; px++)
                {
                    int iter = FractalCalculator.Calculate(
                        FractalType.Newton, xCoords[px], y0, maxIter, 0, 0,
                        out double lastX, out double lastY);
                    uint expected = FractalColorizer.GetNewtonArgb(iter, maxIter, lastX, lastY);

                    Assert.Equal(expected, actual[px]);
                }
            }
        }
    }
}
