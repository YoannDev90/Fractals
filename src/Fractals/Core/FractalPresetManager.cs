using System;
using System.Collections.Generic;

namespace Fractals
{
    /// <summary>
    /// Gestion des préréglages de qualité et d'itérations
    /// </summary>
    public class FractalPresetManager
    {
        private readonly List<QualityPreset> _qualityPresets = new();
        private readonly List<IterationPreset> _iterationPresets = new();

        public int CurrentQualityIndex { get; private set; } = 1;
        public int CurrentIterationIndex { get; private set; } = 1;

        public FractalPresetManager(int screenWidth, int screenHeight,
            IReadOnlyList<QualityPreset>? qualityPresets = null,
            IReadOnlyList<IterationPreset>? iterationPresets = null)
        {
            if (qualityPresets != null && qualityPresets.Count > 0)
            {
                foreach (var preset in qualityPresets)
                {
                    _qualityPresets.Add(new QualityPreset
                    {
                        Name = preset.Name,
                        Width = preset.Width,
                        Height = preset.Height,
                        MaxIterations = preset.MaxIterations,
                        UseScreenResolution = preset.UseScreenResolution
                    });
                }
            }
            else
            {
                _qualityPresets.Add(new QualityPreset("Rapide", 1280, 720));
                _qualityPresets.Add(new QualityPreset("Normal", screenWidth, screenHeight, useScreenResolution: true));
                _qualityPresets.Add(new QualityPreset("Haute", 2560, 1440));
                _qualityPresets.Add(new QualityPreset("Ultra", 3840, 2160));
                _qualityPresets.Add(new QualityPreset("Extrême", 7680, 4320));
            }

            if (iterationPresets != null && iterationPresets.Count > 0)
            {
                foreach (var preset in iterationPresets)
                {
                    _iterationPresets.Add(new IterationPreset(preset.Name, preset.MaxIterations));
                }
            }
            else
            {
                _iterationPresets.Add(new IterationPreset("Très rapide", 100));
                _iterationPresets.Add(new IterationPreset("Rapide", 300));
                _iterationPresets.Add(new IterationPreset("Normal", 500));
                _iterationPresets.Add(new IterationPreset("Détaillé", 1000));
                _iterationPresets.Add(new IterationPreset("Très détaillé", 2000));
            }

            CurrentQualityIndex = Math.Clamp(CurrentQualityIndex, 0, _qualityPresets.Count - 1);
            CurrentIterationIndex = Math.Clamp(CurrentIterationIndex, 0, _iterationPresets.Count - 1);
        }

        public void UpdateScreenResolution(int screenWidth, int screenHeight)
        {
            foreach (var preset in _qualityPresets)
            {
                if (preset.UseScreenResolution)
                {
                    preset.Width = screenWidth;
                    preset.Height = screenHeight;
                }
            }
        }

        public bool SetQualityIndex(int index)
        {
            if (index >= 0 && index < _qualityPresets.Count)
            {
                CurrentQualityIndex = index;
                return true;
            }
            return false;
        }

        public bool SetIterationIndex(int index)
        {
            if (index >= 0 && index < _iterationPresets.Count)
            {
                CurrentIterationIndex = index;
                return true;
            }
            return false;
        }

        public QualityPreset CurrentQuality => _qualityPresets[CurrentQualityIndex];
        public IterationPreset CurrentIteration => _iterationPresets[CurrentIterationIndex];

        public List<QualityPreset> QualityPresets => _qualityPresets;
        public List<IterationPreset> IterationPresets => _iterationPresets;
    }
}
