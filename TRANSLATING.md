# Translating the UI

Fractals ships with English and French UI strings. The language can be changed at runtime from the **Language** section of the information panel, or set at startup with `ui_language` in `config.toml`:

```toml
[ui]
# "auto" follows the operating system, or use "fr" / "en"
ui_language = "auto"
```

`auto` resolves to French when the current UI culture is French and to English otherwise.

## How localization works

All UI text lives in `src/Fractals/Localization/Localization.cs`:

- `Strings` contains one dictionary per language (`fr`, `en`).
- `LanguageOptions` defines the entries shown in the language selector.
- `Localization.Get(key)` returns a string for the active language.
- `Localization.Format(key, args)` returns a formatted string for messages with placeholders.
- `TranslateFractalName` and `TranslatePresetName` map stable internal identifiers to localized display names.
- `TranslateExtension` exposes the service to XAML through `{loc:Translate Key}`.

The XAML side uses bindings, so changing the language refreshes the panel immediately:

```xml
<TextBlock Text="{loc:Translate Zoom}"/>
```

Code-behind and log messages use the same keys:

```csharp
statusText.Text = Localization.Get("StatusDone");
_logger.Log(Localization.Format("LogGenerationDone", seconds, speed));
```

## Adding a language

1. Add the language to `LanguageOptions` in `Localization.cs`:

   ```csharp
   new LanguageOption("es", "LanguageSpanish")
   ```

2. Add a dictionary under `Strings` and translate every key. Keep the key names unchanged:

   ```csharp
   ["es"] = new(StringComparer.Ordinal)
   {
       ["ActiveFractal"] = "FRACTAL ACTIVA",
       // ...
   }
   ```

3. Add the display name for the new language to every existing dictionary:

   ```csharp
   ["LanguageSpanish"] = "Español"
   ```

4. Allow the code in `NormalizeLanguage` and `Resolve`:

   ```csharp
   return value is "fr" or "en" or "es" ? value : "auto";
   ```

   ```csharp
   if (requested is "fr" or "en" or "es")
       return requested;
   ```

5. Update `TRANSLATING.md`, `README.md`, and `docs/USAGE.md` with the new language name.

6. Add or extend tests in `tests/Fractals.Tests/LocalizationTests.cs` and run:

   ```bash
   dotnet test tests/Fractals.Tests/Fractals.Tests.csproj -c Release
   ```

## Key conventions

- Keys are PascalCase and describe the UI role, not the current wording (`StatusDone`, not `Termine`).
- Messages with values use numbered placeholders: `{0}`, `{1}`. Keep the same placeholder count and order in every language.
- Do not translate:
  - `FractalType` enum names, configuration keys, preset identifiers, or log level names;
  - `Mandelbrot`, `Burning Ship`, and `Tricorn` when they are proper names (French uses `Ensemble de Julia` and `Fractale de Newton`).
- Preset identifiers in `config.toml` remain stable (`Rapide`, `Très rapide`, etc.). The UI translates them through `TranslatePresetName`.
- Source comments are English. Add new comments in English.

## Checklist for a translation PR

- Every key from the `en` dictionary exists in the new dictionary.
- No placeholder is missing or reordered.
- The language selector displays the new language and switching updates the panel without a restart.
- `ui_language` is accepted from `config.toml` and preserved by **Save settings**.
- `dotnet build` and `dotnet test` pass.
- README, usage guide, and this file mention the new language.
