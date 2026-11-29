using Fractals;
using Xunit;

namespace Fractals.Tests;

public class FractalCalculatorTests
{
    private const int MaxIter = 200;

    [Fact]
    public void Mandelbrot_Origin_IsInside()
    {
        int iter = FractalCalculator.Calculate(FractalType.Mandelbrot, 0, 0, MaxIter, 0, 0, out _, out _);
        Assert.Equal(MaxIter, iter);
    }

    [Theory]
    [InlineData(2.0, 2.0)]
    [InlineData(3.0, 0.0)]
    [InlineData(0.0, 3.0)]
    public void Mandelbrot_FarPoints_Escape(double x, double y)
    {
        int iter = FractalCalculator.Calculate(FractalType.Mandelbrot, x, y, MaxIter, 0, 0, out _, out _);
        Assert.InRange(iter, 0, 1);
    }

    [Fact]
    public void Mandelbrot_Period2Bulb_IsInside()
    {
        int iter = FractalCalculator.Calculate(FractalType.Mandelbrot, -1.0, 0.0, MaxIter, 0, 0, out _, out _);
        Assert.Equal(MaxIter, iter);
    }

    [Fact]
    public void Mandelbrot_EscapedPoint_LastValueIsOutsideRadiusTwo()
    {
        int iter = FractalCalculator.Calculate(
            FractalType.Mandelbrot, 0.5, 0.5, MaxIter, 0, 0,
            out double lastX, out double lastY);

        Assert.InRange(iter, 1, MaxIter - 1);
        Assert.True(lastX * lastX + lastY * lastY > 4.0);
    }

    [Fact]
    public void Julia_ZeroConstant_OriginIsInside()
    {
        int iter = FractalCalculator.Calculate(FractalType.Julia, 0, 0, MaxIter, 0, 0, out _, out _);
        Assert.Equal(MaxIter, iter);
    }

    [Fact]
    public void Julia_ZeroConstant_PointTwoEscapes()
    {
        int iter = FractalCalculator.Calculate(FractalType.Julia, 2.0, 0.0, MaxIter, 0, 0, out _, out _);
        Assert.InRange(iter, 0, 2);
    }

    [Theory]
    [InlineData(FractalType.BurningShip)]
    [InlineData(FractalType.Tricorn)]
    public void OtherFractals_ReturnValidIterationAndFiniteState(FractalType type)
    {
        int iter = FractalCalculator.Calculate(type, 0.25, 0.25, MaxIter, 0, 0, out double lastX, out double lastY);

        Assert.InRange(iter, 0, MaxIter);
        Assert.False(double.IsNaN(lastX));
        Assert.False(double.IsNaN(lastY));
        Assert.False(double.IsInfinity(lastX));
        Assert.False(double.IsInfinity(lastY));
    }

    [Theory]
    [InlineData(1.0, 0.0)]
    [InlineData(-0.5, 0.8660254037844386)]
    [InlineData(-0.5, -0.8660254037844386)]
    public void Newton_ConvergesNearCubeRoots(double x, double y)
    {
        int iter = FractalCalculator.Calculate(
            FractalType.Newton, x, y, MaxIter, 0, 0,
            out double lastX, out double lastY);

        Assert.InRange(iter, 0, 10);
        Assert.False(double.IsNaN(lastX));
        Assert.False(double.IsNaN(lastY));
    }

    [Fact]
    public void Newton_SingularOrigin_DoesNotThrowOrProduceNonFiniteState()
    {
        int iter = FractalCalculator.Calculate(
            FractalType.Newton, 0, 0, MaxIter, 0, 0,
            out double lastX, out double lastY);

        Assert.InRange(iter, 0, MaxIter);
        Assert.False(double.IsNaN(lastX));
        Assert.False(double.IsNaN(lastY));
    }

    [Fact]
    public void CalculationIsDeterministic()
    {
        int a = FractalCalculator.Calculate(
            FractalType.Mandelbrot, 0.3, 0.5, MaxIter, 0, 0,
            out double ax, out double ay);
        int b = FractalCalculator.Calculate(
            FractalType.Mandelbrot, 0.3, 0.5, MaxIter, 0, 0,
            out double bx, out double by);

        Assert.Equal(a, b);
        Assert.Equal(ax, bx);
        Assert.Equal(ay, by);
    }
}
