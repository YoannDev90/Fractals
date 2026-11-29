using System;
using System.Globalization;
using System.IO;
using System.Collections.Generic;
using Tomlyn;
using Tomlyn.Model;

namespace Fractals
{
    public class AppConfig
    {
        // Singleton
        private static AppConfig? _instance;
        public static AppConfig Instance => _instance ??= Load();

        // General
        public int DefaultQuality { get; set; } = 1;
        public int DefaultIterations { get; set; } = 1;
        public int MaxHistoryStates { get; set; } = 50;
        public bool ShowPanelOnStartup { get; set; } = true;

        // Fractal
        public double InitialCenterX { get; set; } = -0.5;
        public double InitialCenterY { get; set; } = 0.0;
        public double InitialScale { get; set; } = 3.0;
        public double ZoomFactor { get; set; } = 3.0;
        public string DefaultFractal { get; set; } = "Mandelbrot";

        // Quality Presets
        public List<QualityPreset> QualityPresets { get; set; } = new();

        // Iteration Presets
        public List<IterationPreset> IterationPresets { get; set; } = new();

        // Rendering
        public int RefreshEveryNLines { get; set; } = 5;
        public bool ShowProgress { get; set; } = true;
        public string RenderingBackend { get; set; } = "auto";
        public double GpuMinScale { get; set; } = 0.0001;
        public int GpuDeviceIndex { get; set; } = -1;
        public string GpuDeviceName { get; set; } = "";

        // Colors
        public double ColorSaturation { get; set; } = 0.8;
        public double ColorValue { get; set; } = 1.0;
        public double HueMultiplier { get; set; } = 3.0;

        // Paths
        public string LogDirectory { get; set; } = "";
        public string HistoryDirectory { get; set; } = "";
        public string ExportDirectory { get; set; } = "";

        // Logging
        public bool LoggingEnabled { get; set; } = true;
        public string LogLevel { get; set; } = "INFO";
        public int LogRetentionDays { get; set; } = 30;

        // UI
        public string UiLanguage { get; set; } = "auto";
        public string FontFamily { get; set; } = "Inter";
        public int FontSize { get; set; } = 12;
        public string PanelBackground { get; set; } = "#E6000000";
        public string HighlightColor { get; set; } = "#64C8FF";

        private static string GetConfigPath(string? path = null) =>
            path ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.toml");

        public static AppConfig Load(string? path = null)
        {
            var config = new AppConfig();
            string configPath = GetConfigPath(path);

            try
            {
                if (!File.Exists(configPath))
                {
                    // Create the default config
                    if (path == null)
                        config.CreateDefaultConfig();
                    return config;
                }

                var tomlContent = File.ReadAllText(configPath);
                var model = TomlSerializer.Deserialize<TomlTable>(tomlContent)!;

                // Load general settings
                if (model.TryGetValue("general", out var generalObj) && generalObj is TomlTable general)
                {
                    config.DefaultQuality = GetInt(general, "default_quality", 1);
                    config.DefaultIterations = GetInt(general, "default_iterations", 1);
                    config.MaxHistoryStates = GetInt(general, "max_history_states", 50);
                    config.ShowPanelOnStartup = GetBool(general, "show_panel_on_startup", true);
                }

                // Load fractal settings
                if (model.TryGetValue("fractale", out var fractaleObj) && fractaleObj is TomlTable fractale)
                {
                    config.InitialCenterX = GetDouble(fractale, "initial_center_x", -0.5);
                    config.InitialCenterY = GetDouble(fractale, "initial_center_y", 0.0);
                    config.InitialScale = GetDouble(fractale, "initial_scale", 3.0);
                    config.ZoomFactor = GetDouble(fractale, "zoom_factor", 3.0);

                    string defaultFractal = GetString(fractale, "default_type", "Mandelbrot");
                    config.DefaultFractal = Enum.TryParse<FractalType>(defaultFractal, true, out _)
                        ? defaultFractal
                        : "Mandelbrot";
                }

                // Load quality presets
                if (model.TryGetValue("quality_presets", out var presetsObj) && presetsObj is TomlTable presets)
                {
                    if (presets.TryGetValue("preset", out var presetArray) && presetArray is TomlTableArray array)
                    {
                        foreach (var item in array)
                        {
                            if (item is TomlTable preset)
                            {
                                config.QualityPresets.Add(new QualityPreset
                                {
                                    Name = GetString(preset, "name", "Normal"),
                                    Width = GetInt(preset, "width", 1920),
                                    Height = GetInt(preset, "height", 1080),
                                    MaxIterations = GetInt(preset, "max_iterations", 300),
                                    UseScreenResolution = GetBool(preset, "use_screen_resolution", false)
                                });
                            }
                        }
                    }
                }

                // Load iteration presets
                if (model.TryGetValue("iteration_presets", out var iterationPresetsObj) && iterationPresetsObj is TomlTable iterationPresets)
                {
                    if (iterationPresets.TryGetValue("preset", out var iterationPresetArray) && iterationPresetArray is TomlTableArray iterationArray)
                    {
                        foreach (var item in iterationArray)
                        {
                            if (item is TomlTable preset)
                            {
                                config.IterationPresets.Add(new IterationPreset(
                                    GetString(preset, "name", "Normal"),
                                    GetInt(preset, "max_iterations", 300)
                                ));
                            }
                        }
                    }
                }

                // Load rendering settings
                if (model.TryGetValue("rendering", out var renderingObj) && renderingObj is TomlTable rendering)
                {
                    config.RefreshEveryNLines = GetInt(rendering, "refresh_every_n_lines", 5);
                    config.ShowProgress = GetBool(rendering, "show_progress", true);
                    config.RenderingBackend = NormalizeBackend(GetString(rendering, "backend", "auto"));
                    config.GpuMinScale = GetDouble(rendering, "gpu_min_scale", 0.0001);
                    config.GpuDeviceIndex = GetInt(rendering, "gpu_device", -1);
                    config.GpuDeviceName = GetString(rendering, "gpu_device_name", "").Trim();
                }

                // Load color settings
                if (model.TryGetValue("colors", out var colorsObj) && colorsObj is TomlTable colors)
                {
                    config.ColorSaturation = GetDouble(colors, "saturation", 0.8);
                    config.ColorValue = GetDouble(colors, "value", 1.0);
                    config.HueMultiplier = GetDouble(colors, "hue_multiplier", 3.0);
                }

                // Load path settings
                if (model.TryGetValue("paths", out var pathsObj) && pathsObj is TomlTable paths)
                {
                    config.LogDirectory = GetString(paths, "log_directory", "");
                    config.HistoryDirectory = GetString(paths, "history_directory", "");
                    config.ExportDirectory = GetString(paths, "export_directory", "");
                }

                // Load logging settings
                if (model.TryGetValue("logging", out var loggingObj) && loggingObj is TomlTable logging)
                {
                    config.LoggingEnabled = GetBool(logging, "enabled", true);
                    config.LogLevel = GetString(logging, "level", "INFO");
                    config.LogRetentionDays = GetInt(logging, "retention_days", 30);
                }

                // Load UI settings
                if (model.TryGetValue("ui", out var uiObj) && uiObj is TomlTable ui)
                {
                    config.UiLanguage = Localization.NormalizeLanguage(GetString(ui, "ui_language", "auto"));
                    config.FontFamily = GetString(ui, "font_family", "Inter");
                    config.FontSize = GetInt(ui, "font_size", 12);
                    config.PanelBackground = GetString(ui, "panel_background", "#E6000000");
                    config.HighlightColor = GetString(ui, "highlight_color", "#64C8FF");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(Localization.Format("LogConfigLoadError", ex.Message));
                config.CreateDefaultConfig();
            }

            return config;
        }

        /// <summary>
        /// Saves the current panel settings to config.toml.
        /// Existing comments and unknown keys are preserved.
        /// </summary>
        public bool SaveRuntimeSettings(
            int qualityIndex,
            int iterationIndex,
            FractalType fractalType,
            double centerX,
            double centerY,
            double scale,
            string? path = null)
        {
            string configPath = GetConfigPath(path);
            string tempPath = configPath + ".tmp";

            try
            {
                var lines = File.Exists(configPath)
                    ? new List<string>(File.ReadAllLines(configPath))
                    : new List<string>();

                DefaultQuality = qualityIndex;
                DefaultIterations = iterationIndex;
                DefaultFractal = fractalType.ToString();
                InitialCenterX = centerX;
                InitialCenterY = centerY;
                InitialScale = scale;

                SetSectionValues(lines, "general", new Dictionary<string, string>
                {
                    ["default_quality"] = qualityIndex.ToString(CultureInfo.InvariantCulture),
                    ["default_iterations"] = iterationIndex.ToString(CultureInfo.InvariantCulture)
                });

                SetSectionValues(lines, "fractale", new Dictionary<string, string>
                {
                    ["default_type"] = Quote(DefaultFractal),
                    ["initial_center_x"] = FormatDouble(centerX),
                    ["initial_center_y"] = FormatDouble(centerY),
                    ["initial_scale"] = FormatDouble(scale)
                });

                SetSectionValues(lines, "rendering", new Dictionary<string, string>
                {
                    ["backend"] = Quote(RenderingBackend),
                    ["gpu_device"] = GpuDeviceIndex.ToString(CultureInfo.InvariantCulture),
                    ["gpu_device_name"] = Quote(GpuDeviceName)
                });

                SetSectionValues(lines, "ui", new Dictionary<string, string>
                {
                    ["ui_language"] = Quote(UiLanguage)
                });

                File.WriteAllLines(tempPath, lines);
                File.Move(tempPath, configPath, overwrite: true);
                return true;
            }
            catch (Exception ex)
            {
                try { File.Delete(tempPath); } catch { }
                Console.WriteLine(Localization.Format("LogConfigSaveError", ex.Message));
                return false;
            }
        }

        private static void SetSectionValues(
            List<string> lines,
            string section,
            IReadOnlyDictionary<string, string> values)
        {
            int header = lines.FindIndex(line => line.Trim() == $"[{section}]");
            if (header < 0)
            {
                if (lines.Count > 0 && lines[^1].Trim().Length > 0)
                    lines.Add("");
                lines.Add($"[{section}]");
                foreach (var (key, value) in values)
                    lines.Add($"{key} = {value}");
                return;
            }

            int end = header + 1;
            while (end < lines.Count && !IsSectionHeader(lines[end]))
                end++;

            foreach (var (key, value) in values)
            {
                int keyIndex = -1;
                for (int i = header + 1; i < end; i++)
                {
                    if (KeyMatches(lines[i], key))
                    {
                        keyIndex = i;
                        break;
                    }
                }

                if (keyIndex >= 0)
                {
                    lines[keyIndex] = $"{key} = {value}";
                }
                else
                {
                    lines.Insert(end, $"{key} = {value}");
                    end++;
                }
            }
        }

        private static bool IsSectionHeader(string line)
        {
            return line.TrimStart().StartsWith("[", StringComparison.Ordinal);
        }

        private static bool KeyMatches(string line, string key)
        {
            int equals = line.IndexOf('=');
            return equals > 0 && line[..equals].Trim() == key;
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        private static string FormatDouble(double value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private void CreateDefaultConfig()
        {
            // Create the default presets
            QualityPresets = new List<QualityPreset>
            {
                new QualityPreset { Name = "Rapide", Width = 1280, Height = 720, MaxIterations = 150 },
                new QualityPreset { Name = "Normal", Width = 1920, Height = 1080, MaxIterations = 300, UseScreenResolution = true },
                new QualityPreset { Name = "Haute", Width = 2560, Height = 1440, MaxIterations = 500 },
                new QualityPreset { Name = "Ultra", Width = 3840, Height = 2160, MaxIterations = 1000 },
                new QualityPreset { Name = "Extrême", Width = 7680, Height = 4320, MaxIterations = 2000 }
            };

            IterationPresets = new List<IterationPreset>
            {
                new IterationPreset("Très rapide", 100),
                new IterationPreset("Rapide", 300),
                new IterationPreset("Normal", 500),
                new IterationPreset("Détaillé", 1000),
                new IterationPreset("Très détaillé", 2000)
            };
        }

        // Helpers
        private static string GetString(TomlTable table, string key, string defaultValue)
        {
            return table.TryGetValue(key, out var value) && value is string str ? str : defaultValue;
        }

        private static int GetInt(TomlTable table, string key, int defaultValue)
        {
            if (table.TryGetValue(key, out var value))
            {
                if (value is long l) return (int)l;
                if (value is int i) return i;
            }
            return defaultValue;
        }

        private static double GetDouble(TomlTable table, string key, double defaultValue)
        {
            if (table.TryGetValue(key, out var value))
            {
                if (value is double d) return d;
                if (value is long l) return (double)l;
                if (value is int i) return (double)i;
            }
            return defaultValue;
        }

        private static bool GetBool(TomlTable table, string key, bool defaultValue)
        {
            return table.TryGetValue(key, out var value) && value is bool b ? b : defaultValue;
        }

        private static string NormalizeBackend(string value)
        {
            var normalized = value.Trim().ToLowerInvariant();
            return normalized is "auto" or "cpu" or "gpu" ? normalized : "auto";
        }

        public string GetLogDirectory()
        {
            if (!string.IsNullOrEmpty(LogDirectory)) return LogDirectory;
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Fractals"
            );
        }

        public string GetHistoryDirectory()
        {
            if (!string.IsNullOrEmpty(HistoryDirectory)) return HistoryDirectory;
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Fractals",
                "History"
            );
        }

        public string GetExportDirectory()
        {
            if (!string.IsNullOrEmpty(ExportDirectory)) return ExportDirectory;
            return Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        }
    }
}
