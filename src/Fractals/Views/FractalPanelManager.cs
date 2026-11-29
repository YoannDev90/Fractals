using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Fractals
{
    /// <summary>
    /// Manages the information panel display
    /// </summary>
    public class FractalPanelManager
    {
        private SolidColorBrush _selectedBrush = new(Color.FromRgb(100, 200, 255));
        private static readonly SolidColorBrush UnselectedBrush = new(Color.FromRgb(180, 180, 180));
        private static readonly SolidColorBrush PausedBrush = new(Color.FromRgb(255, 170, 0));
        private static readonly SolidColorBrush CompletedBrush = new(Color.FromRgb(136, 255, 136));

        private readonly UserControl _view;
        private readonly Dictionary<string, Control> _controls = new();
        private Action<int>? _gpuDeviceSelected;
        private Action<string>? _languageSelected;

        public FractalPanelManager(UserControl view)
        {
            _view = view;
        }

        /// <summary>
        /// Registers the GPU device selector callback.
        /// </summary>
        public void SetGpuDeviceSelectedHandler(Action<int> handler)
        {
            _gpuDeviceSelected = handler;
        }

        /// <summary>
        /// Registers the language selector callback.
        /// </summary>
        public void SetLanguageSelectedHandler(Action<string> handler)
        {
            _languageSelected = handler;
        }

        /// <summary>
        /// Applies the configured highlight color.
        /// </summary>
        public void ConfigureHighlight(Color color)
        {
            _selectedBrush = new SolidColorBrush(color);
        }

        /// <summary>
        /// Resolves a control by name and caches the result.
        /// </summary>
        private T? Find<T>(string name) where T : Control
        {
            if (_controls.TryGetValue(name, out var cached))
                return cached as T;

            var control = _view.FindControl<T>(name);
            if (control != null)
                _controls[name] = control;
            return control;
        }

        /// <summary>
        /// Updates the fractal type display
        /// </summary>
        public void UpdateFractalTypeDisplay(FractalType currentType)
        {
            var fractalTypeText = Find<TextBlock>("FractalTypeText");
            if (fractalTypeText != null)
            {
                fractalTypeText.Text = Localization.TranslateFractalName(currentType);
            }

            UpdateFractalListDisplay(currentType);
        }

        /// <summary>
        /// Updates the available fractal list
        /// </summary>
        private void UpdateFractalListDisplay(FractalType currentType)
        {
            var fractalList = Find<StackPanel>("FractalList");
            if (fractalList == null) return;

            fractalList.Children.Clear();

            var fractals = new[]
            {
                FractalType.Mandelbrot,
                FractalType.Julia,
                FractalType.BurningShip,
                FractalType.Tricorn,
                FractalType.Newton
            };

            for (int i = 0; i < fractals.Length; i++)
            {
                var type = fractals[i];
                bool isSelected = type == currentType;

                var textBlock = new TextBlock
                {
                    Text = $"F{i + 1}. {Localization.TranslateFractalName(type)}",
                    FontSize = 15,
                    Foreground = isSelected ? _selectedBrush : UnselectedBrush,
                    FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal
                };

                fractalList.Children.Add(textBlock);
            }
        }

        /// <summary>
        /// Updates the zoom display
        /// </summary>
        public void UpdateZoomDisplay(double viewZoom, double fractalScale)
        {
            double totalZoom = viewZoom * (3.0 / fractalScale);
            string zoomText = totalZoom < 100000 ? $"x {totalZoom:F5}" : $"x {totalZoom:E2}";

            var zoomTextBlock = Find<TextBlock>("ZoomText");
            if (zoomTextBlock != null)
                zoomTextBlock.Text = zoomText;
        }

        /// <summary>
        /// Updates the center display
        /// </summary>
        public void UpdateCenterDisplay(double centerX, double centerY)
        {
            var centerXText = Find<TextBlock>("CenterXText");
            var centerYText = Find<TextBlock>("CenterYText");

            if (centerXText != null)
                centerXText.Text = $"{centerX:F8}";
            if (centerYText != null)
                centerYText.Text = $"{centerY:F8}i";
        }

        /// <summary>
        /// Updates the cursor display
        /// </summary>
        public void UpdateCursorDisplay(double mouseX, double mouseY)
        {
            var cursorXText = Find<TextBlock>("CursorXText");
            var cursorYText = Find<TextBlock>("CursorYText");

            if (cursorXText != null)
                cursorXText.Text = $"{mouseX:F8}";
            if (cursorYText != null)
                cursorYText.Text = $"{mouseY:F8}i";
        }

        /// <summary>
        /// Updates the quality display
        /// </summary>
        public void UpdateQualityDisplay(List<QualityPreset> presets, int currentIndex)
        {
            var qualityList = Find<StackPanel>("QualityList");
            if (qualityList == null) return;

            qualityList.Children.Clear();

            for (int i = 0; i < presets.Count; i++)
            {
                var preset = presets[i];
                bool isSelected = i == currentIndex;

                var textBlock = new TextBlock
                {
                    Text = Localization.Format("QualityItem", i + 1,
                        Localization.TranslatePresetName(preset.Name), preset.Width, preset.Height),
                    FontSize = 15,
                    Foreground = isSelected ? _selectedBrush : UnselectedBrush,
                    FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal
                };

                qualityList.Children.Add(textBlock);
            }
        }

        /// <summary>
        /// Updates the iteration display
        /// </summary>
        public void UpdateIterationDisplay(List<IterationPreset> presets, int currentIndex)
        {
            var iterationList = Find<StackPanel>("IterationList");
            if (iterationList == null) return;

            iterationList.Children.Clear();

            for (int i = 0; i < presets.Count; i++)
            {
                var preset = presets[i];
                bool isSelected = i == currentIndex;

                var textBlock = new TextBlock
                {
                    Text = Localization.Format("IterationItem", i + 1,
                        Localization.TranslatePresetName(preset.Name), preset.MaxIterations),
                    FontSize = 15,
                    Foreground = isSelected ? _selectedBrush : UnselectedBrush,
                    FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal
                };

                iterationList.Children.Add(textBlock);
            }
        }

        /// <summary>
        /// Updates the GPU device selector.
        /// -1 = auto, -2 = CPU, >= 0 = device index.
        /// </summary>
        public bool UpdateGpuDeviceDisplay(
            IReadOnlyList<GpuDeviceInfo> devices,
            int selectedIndex,
            string selectedName,
            string backend)
        {
            var list = Find<StackPanel>("GpuDeviceList");
            if (list == null) return false;

            list.Children.Clear();

            bool cpuSelected = string.Equals(backend, "cpu", StringComparison.OrdinalIgnoreCase);
            int matchedIndex = -1;

            if (!string.IsNullOrEmpty(selectedName))
            {
                foreach (var device in devices)
                {
                    if (device.Name.Contains(selectedName, StringComparison.OrdinalIgnoreCase))
                    {
                        matchedIndex = device.Index;
                        break;
                    }
                }
            }
            else if (selectedIndex >= 0)
            {
                foreach (var device in devices)
                {
                    if (device.Index == selectedIndex)
                    {
                        matchedIndex = selectedIndex;
                        break;
                    }
                }
            }

            bool autoSelected = !cpuSelected && matchedIndex < 0;

            AddGpuItem(list, Localization.Get("GpuAuto"), -1, autoSelected);
            AddGpuItem(list, Localization.Get("GpuCpu"), -2, cpuSelected);

            foreach (var device in devices)
            {
                AddGpuItem(
                    list,
                    $"[{device.Index}] {device.DisplayName}",
                    device.Index,
                    !cpuSelected && device.Index == matchedIndex);
            }

            if (devices.Count == 0)
            {
                list.Children.Add(new TextBlock
                {
                    Text = Localization.Get("GpuNone"),
                    FontSize = 13,
                    Foreground = UnselectedBrush,
                    FontStyle = FontStyle.Italic,
                    TextWrapping = TextWrapping.Wrap
                });
            }

            return true;
        }

        /// <summary>
        /// Shows the result of saving the settings.
        /// </summary>
        public void ShowSettingsSaved(bool success)
        {
            var status = Find<TextBlock>("SaveSettingsStatus");
            if (status == null) return;

            status.Text = success
                ? Localization.Get("SettingsSaved")
                : Localization.Get("SettingsSaveFailed");
            status.Foreground = success ? CompletedBrush : PausedBrush;
        }

        public void ResetSaveSettingsStatus()
        {
            var status = Find<TextBlock>("SaveSettingsStatus");
            if (status == null) return;

            status.Text = Localization.Get("SaveSettingsHint");
            status.Foreground = UnselectedBrush;
        }

        /// <summary>
        /// Shows the result of copying the log to the clipboard.
        /// </summary>
        public void ShowLogsCopied(bool success)
        {
            var status = Find<TextBlock>("CopyLogsStatus");
            if (status == null) return;

            status.Text = success
                ? Localization.Get("LogsCopied")
                : Localization.Get("LogsCopyFailed");
            status.Foreground = success ? CompletedBrush : PausedBrush;
        }

        public void ResetCopyLogsStatus()
        {
            var status = Find<TextBlock>("CopyLogsStatus");
            if (status == null) return;

            status.Text = Localization.Get("CopyLogsHint");
            status.Foreground = UnselectedBrush;
        }

        /// <summary>
        /// Rebuilds the language selector.
        /// </summary>
        public void UpdateLanguageDisplay(string requestedLanguage)
        {
            var list = Find<StackPanel>("LanguageList");
            if (list == null) return;

            list.Children.Clear();

            foreach (var option in Localization.Instance.AvailableLanguages)
            {
                bool isSelected = option.Code == requestedLanguage;
                var textBlock = new TextBlock
                {
                    Text = Localization.Get(option.DisplayKey),
                    FontSize = 14,
                    Foreground = isSelected ? _selectedBrush : UnselectedBrush,
                    FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal,
                    Cursor = new Cursor(StandardCursorType.Hand)
                };

                string code = option.Code;
                textBlock.PointerPressed += (_, _) => _languageSelected?.Invoke(code);
                list.Children.Add(textBlock);
            }
        }

        private void AddGpuItem(StackPanel list, string label, int selection, bool isSelected)
        {
            var textBlock = new TextBlock
            {
                Text = label,
                FontSize = 14,
                Foreground = isSelected ? _selectedBrush : UnselectedBrush,
                FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal,
                Cursor = new Cursor(StandardCursorType.Hand),
                TextWrapping = TextWrapping.Wrap
            };

            textBlock.PointerPressed += (_, _) => _gpuDeviceSelected?.Invoke(selection);
            list.Children.Add(textBlock);
        }

        /// <summary>
        /// Updates the generation display
        /// </summary>
        public void UpdateGenerationDisplay(bool isGenerating, bool isPaused, double speed,
            int currentLine, int totalLines, System.TimeSpan lastTime, string qualityName, string iterationName)
        {
            var statusText = Find<TextBlock>("GenerationStatusText");
            var speedText = Find<TextBlock>("GenerationSpeedText");
            var timeRemainingText = Find<TextBlock>("GenerationTimeRemainingText");

            if (isGenerating)
            {
                // Status: rendering or paused
                if (statusText != null)
                {
                    statusText.Text = isPaused
                        ? Localization.Get("StatusPaused")
                        : Localization.Get("StatusGenerating");
                    statusText.Foreground = isPaused ? PausedBrush : _selectedBrush;
                }

                // Speed
                if (speedText != null)
                {
                    if (speed > 0 && !isPaused)
                        speedText.Text = Localization.Format("SpeedValue", speed);
                    else
                        speedText.Text = isPaused
                            ? Localization.Get("SpeedPaused")
                            : Localization.Get("Calculating");
                }

                // Remaining time
                if (timeRemainingText != null && speed > 0 && currentLine > 0 && !isPaused)
                {
                    int remainingLines = totalLines - currentLine;
                    double secondsRemaining = remainingLines / speed;

                    if (secondsRemaining < 60)
                        timeRemainingText.Text = Localization.Format("TimeValueSeconds", secondsRemaining);
                    else if (secondsRemaining < 3600)
                        timeRemainingText.Text = Localization.Format("TimeValueMinutes", secondsRemaining / 60);
                    else
                        timeRemainingText.Text = Localization.Format("TimeValueHours", secondsRemaining / 3600);
                }
                else if (timeRemainingText != null)
                {
                    timeRemainingText.Text = isPaused
                        ? Localization.Get("TimePause")
                        : Localization.Get("Calculating");
                }
            }
            else
            {
                // Rendering finished
                if (statusText != null)
                {
                    statusText.Text = Localization.Get("StatusDone");
                    statusText.Foreground = CompletedBrush;
                }

                if (speedText != null)
                {
                    speedText.Text = Localization.TranslatePresetName(qualityName);
                }

                if (timeRemainingText != null)
                {
                    if (lastTime.TotalSeconds > 0)
                        timeRemainingText.Text = $"{lastTime.TotalSeconds:F2}s";
                    else
                        timeRemainingText.Text = Localization.Get("TimePlaceholder");
                }
            }
        }

        /// <summary>
        /// Toggles panel visibility
        /// </summary>
        public bool TogglePanelVisibility()
        {
            var panel = Find<Border>("InfoPanel");
            if (panel != null)
            {
                panel.IsVisible = !panel.IsVisible;
                return panel.IsVisible;
            }
            return true;
        }
    }
}
