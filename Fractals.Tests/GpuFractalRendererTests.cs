using Fractals;
using Xunit;

namespace Fractals.Tests;

public class GpuFractalRendererTests
{
    private const int Width = 128;
    private const int Height = 128;
    private const int MaxIter = 200;
    private const double JuliaReal = -0.7;
    private const double JuliaImag = 0.27015;

    [Theory]
    [InlineData(FractalType.Mandelbrot)]
    [InlineData(FractalType.Julia)]
    [InlineData(FractalType.BurningShip)]
    [InlineData(FractalType.Tricorn)]
    public void CpuAccelerator_MatchesCpuInterior(FractalType type)
    {
        using var renderer = new GpuFractalRenderer(forceCpuAccelerator: true);
        Assert.True(renderer.IsAvailable);

        var palette = FractalColorizer.GetPalette();
        double scale = 3.0 / Math.Min(Width, Height);
        const double offsetX = -1.5;
        const double offsetY = -1.5;

        bool ok = renderer.TryRender(
            Width, Height, type, MaxIter, scale, offsetX, offsetY,
            JuliaReal, JuliaImag, FractalColorizer.HueMultiplier, palette,
            out var gpu, out var error);

        Assert.True(ok, error);
        Assert.NotNull(gpu);
        Assert.Equal(Width * Height, gpu!.Length);

        int exact = 0;
        int blackDiff = 0;
        for (int py = 0; py < Height; py++)
        {
            double y0 = offsetY + py * scale;
            for (int px = 0; px < Width; px++)
            {
                double x0 = offsetX + px * scale;
                int iter = FractalCalculator.Calculate(
                    type, x0, y0, MaxIter, JuliaReal, JuliaImag,
                    out double lastX, out double lastY);
                uint cpu = FractalColorizer.GetArgb(iter, MaxIter, lastX, lastY);
                uint gpuPixel = gpu[py * Width + px];

                if (gpuPixel == cpu)
                    exact++;
                if ((gpuPixel == 0xFF000000u) != (cpu == 0xFF000000u))
                    blackDiff++;
            }
        }

        int total = Width * Height;
        Assert.True(exact > total * 0.90, $"Seulement {exact}/{total} pixels identiques pour {type}.");
        Assert.True(blackDiff < total * 0.02, $"{blackDiff} pixels intérieur/extérieur différents pour {type}.");
    }

    [Fact]
    public void Newton_FallsBackToCpu()
    {
        using var renderer = new GpuFractalRenderer(forceCpuAccelerator: true);
        var palette = FractalColorizer.GetPalette();

        bool ok = renderer.TryRender(
            Width, Height, FractalType.Newton, MaxIter, 3.0 / Width, -1.5, -1.5,
            JuliaReal, JuliaImag, FractalColorizer.HueMultiplier, palette,
            out var pixels, out var error);

        Assert.False(ok);
        Assert.Null(pixels);
        Assert.Contains("Newton", error!);
    }

    [Fact]
    public void InvalidParameters_ReturnFalse()
    {
        using var renderer = new GpuFractalRenderer(forceCpuAccelerator: true);
        var palette = FractalColorizer.GetPalette();

        bool ok = renderer.TryRender(
            0, Height, FractalType.Mandelbrot, MaxIter, 0.01, -1.5, -1.5,
            JuliaReal, JuliaImag, FractalColorizer.HueMultiplier, palette,
            out var pixels, out var error);

        Assert.False(ok);
        Assert.Null(pixels);
        Assert.NotNull(error);
    }

    [Fact]
    public void GetDevices_ReturnsStableIndices()
    {
        using var renderer = new GpuFractalRenderer(forceCpuAccelerator: true);
        var devices = renderer.GetDevices();

        Assert.NotNull(devices);
        for (int i = 0; i < devices.Count; i++)
        {
            Assert.Equal(i, devices[i].Index);
            Assert.False(string.IsNullOrWhiteSpace(devices[i].Name));
            Assert.False(string.IsNullOrWhiteSpace(devices[i].Backend));
        }

        Assert.False(string.IsNullOrWhiteSpace(renderer.DescribeDevices()));
    }

    [Fact]
    public void Configure_InvalidSelection_FallsBackToCpuAccelerator()
    {
        using var renderer = new GpuFractalRenderer(forceCpuAccelerator: true);
        renderer.Configure(999, "missing-device", forceReset: true);

        Assert.True(renderer.IsAvailable);
        Assert.NotNull(renderer.DeviceName);

        var palette = FractalColorizer.GetPalette();
        bool ok = renderer.TryRender(
            Width, Height, FractalType.Mandelbrot, MaxIter, 3.0 / Width, -1.5, -1.5,
            JuliaReal, JuliaImag, FractalColorizer.HueMultiplier, palette,
            out var pixels, out var error);

        Assert.True(ok, error);
        Assert.NotNull(pixels);
    }
}
