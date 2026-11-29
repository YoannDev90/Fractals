using Fractals;
using Xunit;

namespace Fractals.Tests;

public class FractalColorizerTests
{
    [Fact]
    public void InsidePoint_IsBlack()
    {
        uint color = FractalColorizer.GetArgb(100, 100, 0, 0);
        Assert.Equal(0xFF000000u, color);
    }

    [Fact]
    public void EscapedPoint_IsOpaque()
    {
        uint color = FractalColorizer.GetArgb(10, 100, 2.5, 0.0);
        Assert.Equal(0xFFu, color >> 24);
    }

    [Theory]
    [InlineData(double.NaN, 0.0)]
    [InlineData(0.0, double.NaN)]
    [InlineData(double.PositiveInfinity, 0.0)]
    [InlineData(0.0, double.NegativeInfinity)]
    public void NonFiniteSmoothValues_DoNotThrow(double lastX, double lastY)
    {
        uint color = FractalColorizer.GetArgb(10, 100, lastX, lastY);
        Assert.Equal(0xFFu, color >> 24);
    }

    [Fact]
    public void DifferentIterations_ProduceDifferentColors()
    {
        uint a = FractalColorizer.GetArgb(10, 100, 2.5, 0);
        uint b = FractalColorizer.GetArgb(40, 100, 2.5, 0);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void NewtonRoots_ProduceDistinctColors()
    {
        uint root1 = FractalColorizer.GetNewtonArgb(5, 100, 1.0, 0.0);
        uint root2 = FractalColorizer.GetNewtonArgb(5, 100, -0.5, 0.8660254037844386);
        uint root3 = FractalColorizer.GetNewtonArgb(5, 100, -0.5, -0.8660254037844386);

        Assert.NotEqual(root1, root2);
        Assert.NotEqual(root1, root3);
        Assert.NotEqual(root2, root3);
    }

    [Fact]
    public void NewtonInside_IsBlack()
    {
        Assert.Equal(0xFF000000u, FractalColorizer.GetNewtonArgb(100, 100, 0, 0));
    }

    [Fact]
    public void PaletteSnapshot_HasExpectedLength()
    {
        var palette = FractalColorizer.GetPalette();

        Assert.Equal(FractalColorizer.PaletteLength, palette.Length);
        Assert.True(FractalColorizer.HueMultiplier > 0);
        Assert.NotEqual(0u, palette[0]);
    }
}
