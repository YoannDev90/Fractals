using System.Collections.Generic;
using Fractals;
using Xunit;

namespace Fractals.Tests;

public class FractalPresetManagerTests
{
    [Fact]
    public void DefaultPresets_AreCreated()
    {
        var manager = new FractalPresetManager(1920, 1080);

        Assert.True(manager.QualityPresets.Count >= 5);
        Assert.True(manager.IterationPresets.Count >= 5);
        Assert.InRange(manager.CurrentQualityIndex, 0, manager.QualityPresets.Count - 1);
        Assert.InRange(manager.CurrentIterationIndex, 0, manager.IterationPresets.Count - 1);
    }

    [Fact]
    public void ScreenResolutionPreset_TracksScreenSize()
    {
        var manager = new FractalPresetManager(1920, 1080);
        manager.UpdateScreenResolution(2560, 1440);

        var screenPreset = manager.QualityPresets.Find(p => p.UseScreenResolution);

        Assert.NotNull(screenPreset);
        Assert.Equal(2560, screenPreset!.Width);
        Assert.Equal(1440, screenPreset.Height);
    }

    [Fact]
    public void SetIndexes_ValidatesBounds()
    {
        var manager = new FractalPresetManager(800, 600);

        Assert.True(manager.SetQualityIndex(0));
        Assert.True(manager.SetIterationIndex(manager.IterationPresets.Count - 1));
        Assert.False(manager.SetQualityIndex(-1));
        Assert.False(manager.SetQualityIndex(manager.QualityPresets.Count));
        Assert.False(manager.SetIterationIndex(-1));
        Assert.False(manager.SetIterationIndex(manager.IterationPresets.Count));
    }

    [Fact]
    public void CustomPresets_AreCopied()
    {
        var quality = new List<QualityPreset>
        {
            new("Q1", 100, 100),
            new("Q2", 200, 200)
        };
        var iterations = new List<IterationPreset>
        {
            new("I1", 50),
            new("I2", 60)
        };

        var manager = new FractalPresetManager(800, 600, quality, iterations);

        Assert.Equal(2, manager.QualityPresets.Count);
        Assert.Equal(2, manager.IterationPresets.Count);
        Assert.NotSame(quality[0], manager.QualityPresets[0]);
        Assert.Equal("Q2", manager.CurrentQuality.Name);
        Assert.Equal("I2", manager.CurrentIteration.Name);
    }
}
