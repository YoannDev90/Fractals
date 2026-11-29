using Fractals;
using Xunit;

namespace Fractals.Tests;

public class OpenCl12RendererTests
{
    private const int Width = 128;
    private const int Height = 128;
    private const int MaxIter = 200;
    private const double JuliaReal = -0.7;
    private const double JuliaImag = 0.27015;

    [Fact]
    public void GetDevices_ReturnsStableIndices()
    {
        using var renderer = new OpenCl12Renderer(includeCpu: true);
        var devices = renderer.GetDevices();

        for (int i = 0; i < devices.Count; i++)
        {
            Assert.Equal(i, devices[i].Index);
            Assert.False(string.IsNullOrWhiteSpace(devices[i].Name));
        }
    }

    [Fact]
    public void TryRender_MatchesCpu_WhenOpenClIsAvailable()
    {
        using var renderer = new OpenCl12Renderer(includeCpu: true);
        var devices = renderer.GetDevices();
        if (devices.Count == 0)
            return;

        renderer.Configure(devices[0].Index, devices[0].Name);
        var palette = FractalColorizer.GetPalette();
        double scale = 3.0 / Math.Min(Width, Height);
        const double offsetX = -1.5;
        const double offsetY = -1.5;

        foreach (var type in new[]
                 {
                     FractalType.Mandelbrot,
                     FractalType.Julia,
                     FractalType.BurningShip,
                     FractalType.Tricorn
                 })
        {
            bool ok = renderer.TryRender(
                Width, Height, type, MaxIter, scale, offsetX, offsetY,
                JuliaReal, JuliaImag, FractalColorizer.HueMultiplier, palette,
                out var pixels, out var error);

            Assert.True(ok, error);
            Assert.NotNull(pixels);
            Assert.Equal(Width * Height, pixels!.Length);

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
                    uint gpu = pixels[py * Width + px];

                    if (gpu == cpu)
                        exact++;
                    if ((gpu == 0xFF000000u) != (cpu == 0xFF000000u))
                        blackDiff++;
                }
            }

            int total = Width * Height;
            Assert.True(exact > total * 0.90, $"Only {exact}/{total} pixels match for {type}.");
            Assert.True(blackDiff < total * 0.02, $"{blackDiff} interior/exterior differences for {type}.");
        }
    }
}
