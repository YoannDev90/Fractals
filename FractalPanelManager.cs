using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Fractals
{
    /// <summary>
    /// Gestion de l'affichage du panneau d'informations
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

        public FractalPanelManager(UserControl view)
        {
            _view = view;
        }

        /// <summary>
        /// Enregistre le callback du sélecteur de device GPU.
        /// </summary>
        public void SetGpuDeviceSelectedHandler(Action<int> handler)
        {
            _gpuDeviceSelected = handler;
        }

        /// <summary>
        /// Applique la couleur de surbrillance configurée.
        /// </summary>
        public void ConfigureHighlight(Color color)
        {
            _selectedBrush = new SolidColorBrush(color);
        }

        /// <summary>
        /// Résout un contrôle par son nom et mémorise le résultat.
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
        /// Met à jour l'affichage du type de fractale
        /// </summary>
        public void UpdateFractalTypeDisplay(FractalType currentType)
        {
            var fractalTypeText = Find<TextBlock>("FractalTypeText");
            if (fractalTypeText != null)
            {
                string displayName = currentType switch
                {
                    FractalType.Mandelbrot => "Mandelbrot",
                    FractalType.Julia => "Julia Set",
                    FractalType.BurningShip => "Burning Ship",
                    FractalType.Tricorn => "Tricorn",
                    FractalType.Newton => "Newton Fractal",
                    _ => "Fractale"
                };
                fractalTypeText.Text = displayName;
            }

            UpdateFractalListDisplay(currentType);
        }

        /// <summary>
        /// Met à jour la liste des fractales disponibles
        /// </summary>
        private void UpdateFractalListDisplay(FractalType currentType)
        {
            var fractalList = Find<StackPanel>("FractalList");
            if (fractalList == null) return;

            fractalList.Children.Clear();

            var fractals = new[]
            {
                (FractalType.Mandelbrot, "F1. Mandelbrot"),
                (FractalType.Julia, "F2. Julia Set"),
                (FractalType.BurningShip, "F3. Burning Ship"),
                (FractalType.Tricorn, "F4. Tricorn"),
                (FractalType.Newton, "F5. Newton Fractal")
            };

            foreach (var (type, label) in fractals)
            {
                bool isSelected = type == currentType;

                var textBlock = new TextBlock
                {
                    Text = label,
                    FontSize = 15,
                    Foreground = isSelected ? _selectedBrush : UnselectedBrush,
                    FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal
                };

                fractalList.Children.Add(textBlock);
            }
        }

        /// <summary>
        /// Met à jour l'affichage du zoom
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
        /// Met à jour l'affichage du centre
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
        /// Met à jour l'affichage du curseur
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
        /// Met à jour l'affichage de la résolution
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
                    Text = string.Format("Q{0}. {1} ({2}x{3})", i + 1, preset.Name, preset.Width, preset.Height),
                    FontSize = 15,
                    Foreground = isSelected ? _selectedBrush : UnselectedBrush,
                    FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal
                };

                qualityList.Children.Add(textBlock);
            }
        }

        /// <summary>
        /// Met à jour l'affichage des itérations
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
                    Text = $"I{i + 1}. {preset.Name} ({preset.MaxIterations})",
                    FontSize = 15,
                    Foreground = isSelected ? _selectedBrush : UnselectedBrush,
                    FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal
                };

                iterationList.Children.Add(textBlock);
            }
        }

        /// <summary>
        /// Met à jour le sélecteur de device GPU.
        /// -1 = auto, -2 = CPU, >= 0 = index du device.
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

            AddGpuItem(list, "Auto (GPU le plus rapide)", -1, autoSelected);
            AddGpuItem(list, "CPU (FP64)", -2, cpuSelected);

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
                    Text = "Aucun GPU OpenCL/CUDA détecté",
                    FontSize = 13,
                    Foreground = UnselectedBrush,
                    FontStyle = FontStyle.Italic,
                    TextWrapping = TextWrapping.Wrap
                });
            }

            return true;
        }

        /// <summary>
        /// Affiche le résultat de la sauvegarde des réglages.
        /// </summary>
        public void ShowSettingsSaved(bool success)
        {
            var status = Find<TextBlock>("SaveSettingsStatus");
            if (status == null) return;

            status.Text = success
                ? "Réglages sauvegardés dans config.toml."
                : "Échec de la sauvegarde (config.toml en lecture seule ?).";
            status.Foreground = success ? CompletedBrush : PausedBrush;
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
        /// Met à jour l'affichage de la génération
        /// </summary>
        public void UpdateGenerationDisplay(bool isGenerating, bool isPaused, double speed,
            int currentLine, int totalLines, System.TimeSpan lastTime, string qualityName, string iterationName)
        {
            var statusText = Find<TextBlock>("GenerationStatusText");
            var speedText = Find<TextBlock>("GenerationSpeedText");
            var timeRemainingText = Find<TextBlock>("GenerationTimeRemainingText");

            if (isGenerating)
            {
                // Statut : En cours ou En pause
                if (statusText != null)
                {
                    statusText.Text = isPaused ? "En pause" : "En cours";
                    statusText.Foreground = isPaused ? PausedBrush : _selectedBrush;
                }

                // Vitesse
                if (speedText != null)
                {
                    if (speed > 0 && !isPaused)
                        speedText.Text = $"{speed:F1} l/s";
                    else
                        speedText.Text = isPaused ? "En pause" : "Calcul...";
                }

                // Temps restant
                if (timeRemainingText != null && speed > 0 && currentLine > 0 && !isPaused)
                {
                    int remainingLines = totalLines - currentLine;
                    double secondsRemaining = remainingLines / speed;

                    if (secondsRemaining < 60)
                        timeRemainingText.Text = $"{secondsRemaining:F0}s";
                    else if (secondsRemaining < 3600)
                        timeRemainingText.Text = $"{secondsRemaining / 60:F1}min";
                    else
                        timeRemainingText.Text = $"{secondsRemaining / 3600:F1}h";
                }
                else if (timeRemainingText != null)
                {
                    timeRemainingText.Text = isPaused ? "Pause" : "Calcul...";
                }
            }
            else
            {
                // Génération terminée
                if (statusText != null)
                {
                    statusText.Text = "Terminé";
                    statusText.Foreground = CompletedBrush;
                }

                if (speedText != null)
                {
                    speedText.Text = $"{qualityName}";
                }

                if (timeRemainingText != null)
                {
                    if (lastTime.TotalSeconds > 0)
                        timeRemainingText.Text = $"{lastTime.TotalSeconds:F2}s";
                    else
                        timeRemainingText.Text = "--";
                }
            }
        }

        /// <summary>
        /// Bascule la visibilité du panneau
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
