using System;
using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace Fractals
{
    /// <summary>
    /// XAML helper: <c>Text="{loc:Translate Key}"</c> binds to the localization
    /// indexer and refreshes when the language changes.
    /// </summary>
    public sealed class TranslateExtension : MarkupExtension
    {
        public TranslateExtension()
        {
        }

        public TranslateExtension(string key)
        {
            Key = key;
        }

        public string Key { get; set; } = "";

        public override object ProvideValue(IServiceProvider serviceProvider) =>
            new Binding
            {
                Path = $"[{Key}]",
                Source = Localization.Instance,
                Mode = BindingMode.OneWay
            };
    }
}
