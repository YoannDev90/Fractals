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

    [Fact]
    public void Config_ParsesUiLanguage()
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, """
            [ui]
            ui_language = "FR"
            """);

        try
        {
            var config = AppConfig.Load(path);

            Assert.Equal("fr", config.UiLanguage);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Config_SavesRuntimeSettingsAndPreservesComments()
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, """
            [general]
            # commentaire à conserver
            default_quality = 1
            default_iterations = 1

            [fractale]
            default_type = "Mandelbrot"
            initial_center_x = -0.5
            initial_center_y = 0.0
            initial_scale = 3.0

            [rendering]
            backend = "auto"
            gpu_device = -1
            gpu_device_name = ""
            """);

        try
        {
            var config = AppConfig.Load(path);
            config.RenderingBackend = "gpu";
            config.GpuDeviceIndex = 2;
            config.GpuDeviceName = "gfx1030";
            config.UiLanguage = "fr";

            bool saved = config.SaveRuntimeSettings(
                3, 4, FractalType.Julia, -0.8, 0.156, 0.01, path);

            Assert.True(saved);
            Assert.Contains("# commentaire à conserver", File.ReadAllText(path));

            var reloaded = AppConfig.Load(path);
            Assert.Equal(3, reloaded.DefaultQuality);
            Assert.Equal(4, reloaded.DefaultIterations);
            Assert.Equal("Julia", reloaded.DefaultFractal);
            Assert.Equal(-0.8, reloaded.InitialCenterX, 12);
            Assert.Equal(0.156, reloaded.InitialCenterY, 12);
            Assert.Equal(0.01, reloaded.InitialScale, 12);
            Assert.Equal("gpu", reloaded.RenderingBackend);
            Assert.Equal(2, reloaded.GpuDeviceIndex);
            Assert.Equal("gfx1030", reloaded.GpuDeviceName);
            Assert.Equal("fr", reloaded.UiLanguage);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
    }
}
