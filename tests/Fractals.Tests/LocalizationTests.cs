using Xunit;

namespace Fractals.Tests
{
    public class LocalizationTests
    {
        [Theory]
        [InlineData("fr", "FRACTALE ACTIVE")]
        [InlineData("en", "ACTIVE FRACTAL")]
        public void SetLanguage_ChangesUiStrings(string code, string expected)
        {
            var localization = Localization.Instance;
            string previous = localization.RequestedLanguage;

            try
            {
                localization.SetLanguage(code);
                Assert.Equal(expected, localization["ActiveFractal"]);
            }
            finally
            {
                localization.SetLanguage(previous);
            }
        }

        [Theory]
        [InlineData("FR", "fr")]
        [InlineData("en", "en")]
        [InlineData("de", "auto")]
        [InlineData(null, "auto")]
        public void NormalizeLanguage_FallsBackToAuto(string? input, string expected)
        {
            Assert.Equal(expected, Localization.NormalizeLanguage(input));
        }

        [Theory]
        [InlineData("fr", "Copier les logs")]
        [InlineData("en", "Copy logs")]
        public void CopyLogs_IsLocalized(string code, string expected)
        {
            var localization = Localization.Instance;
            string previous = localization.RequestedLanguage;

            try
            {
                localization.SetLanguage(code);
                Assert.Equal(expected, localization["CopyLogs"]);
            }
            finally
            {
                localization.SetLanguage(previous);
            }
        }

        [Fact]
        public void TranslatePresetName_MapsFrenchAndEnglishLabels()
        {
            var localization = Localization.Instance;
            string previous = localization.RequestedLanguage;

            try
            {
                localization.SetLanguage("en");
                Assert.Equal("Very fast", Localization.TranslatePresetName("Très rapide"));
                Assert.Equal("Very fast", Localization.TranslatePresetName("very fast"));
                Assert.Equal("Custom", Localization.TranslatePresetName("Custom"));

                localization.SetLanguage("fr");
                Assert.Equal("Très rapide", Localization.TranslatePresetName("Very fast"));
            }
            finally
            {
                localization.SetLanguage(previous);
            }
        }

        [Fact]
        public void TranslateFractalName_ReturnsLocalizedNames()
        {
            var localization = Localization.Instance;
            string previous = localization.RequestedLanguage;

            try
            {
                localization.SetLanguage("en");
                Assert.Equal("Julia Set", Localization.TranslateFractalName(FractalType.Julia));
                Assert.Equal("Newton Fractal", Localization.TranslateFractalName(FractalType.Newton));

                localization.SetLanguage("fr");
                Assert.Equal("Ensemble de Julia", Localization.TranslateFractalName(FractalType.Julia));
            }
            finally
            {
                localization.SetLanguage(previous);
            }
        }
    }
}
