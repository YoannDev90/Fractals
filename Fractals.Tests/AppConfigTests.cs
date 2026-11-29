using Fractals;
using System.IO;
using Xunit;

namespace Fractals.Tests;

public class AppConfigTests
{
    [Fact]
    public void Config_LoadsPresetsAndValidRanges()
    {
        var config = AppConfig.Instance;

        Assert.NotEmpty(config.QualityPresets);
        Assert.NotEmpty(config.IterationPresets);
        Assert.InRange(config.DefaultQuality, 0, config.QualityPresets.Count - 1);
        Assert.InRange(config.DefaultIterations, 0, config.IterationPresets.Count - 1);
        Assert.InRange(config.ColorSaturation, 0.0, 1.0);
        Assert.InRange(config.ColorValue, 0.0, 1.0);
        Assert.True(config.MaxHistoryStates > 0);
        Assert.True(config.RefreshEveryNLines > 0);
        Assert.False(string.IsNullOrWhiteSpace(config.FontFamily));
        Assert.True(config.FontSize > 0);
    }

    [Fact]
    public void Config_LoadsGpuRenderingSettings()
    {
        var config = AppConfig.Instance;

        Assert.Contains(config.RenderingBackend, new[] { "auto", "cpu", "gpu" });
        Assert.True(config.GpuMinScale > 0);
        Assert.True(config.GpuDeviceIndex >= -1);
        Assert.NotNull(config.GpuDeviceName);
    }

    [Fact]
    public void Config_ParsesGpuDeviceSelection()
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, """
            [rendering]
            backend = "gpu"
            gpu_device = 2
            gpu_device_name = "gfx1030"
            """);

        try
        {
            var config = AppConfig.Load(path);

            Assert.Equal("gpu", config.RenderingBackend);
            Assert.Equal(2, config.GpuDeviceIndex);
            Assert.Equal("gfx1030", config.GpuDeviceName);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
