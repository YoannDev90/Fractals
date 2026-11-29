using Fractals;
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
    }
}
