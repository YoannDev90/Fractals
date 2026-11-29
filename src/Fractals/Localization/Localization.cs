using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace Fractals
{
    public sealed record LanguageOption(string Code, string DisplayKey);

    /// <summary>
    /// Runtime localization service. The XAML layer binds to the indexer through
    /// <see cref="TranslateExtension"/>; code-behind uses <see cref="Get"/> and <see cref="Format"/>.
    /// </summary>
    public sealed class Localization : INotifyPropertyChanged
    {
        private static readonly Lazy<Localization> LazyInstance = new(() => new Localization());
        public static Localization Instance => LazyInstance.Value;

        private static readonly IReadOnlyList<LanguageOption> LanguageOptions = new[]
        {
            new LanguageOption("auto", "LanguageAuto"),
            new LanguageOption("fr", "LanguageFrench"),
            new LanguageOption("en", "LanguageEnglish")
        };

        private static readonly Dictionary<string, Dictionary<string, string>> Strings = new(StringComparer.Ordinal)
        {
            ["fr"] = new(StringComparer.Ordinal)
            {
                ["ActiveFractal"] = "FRACTALE ACTIVE",
                ["FractalType"] = "TYPE DE FRACTALE",
                ["Zoom"] = "ZOOM",
                ["Status"] = "STATUT",
                ["Speed"] = "VITESSE",
                ["Time"] = "TEMPS",
                ["ComplexCoordinates"] = "COORDONNÉES COMPLEXES",
                ["Center"] = "Centre",
                ["Cursor"] = "Curseur",
                ["QualitySection"] = "QUALITÉ • Q + 1-5",
                ["IterationsSection"] = "ITÉRATIONS • I + 1-5",
                ["GpuSection"] = "GPU • CLIQUER POUR CHANGER",
                ["Persistence"] = "PERSISTANCE",
                ["SaveSettings"] = "Sauvegarder les réglages",
                ["SaveSettingsHint"] = "Fractale, position, qualité, itérations et GPU",
                ["KeyboardShortcuts"] = "RACCOURCIS CLAVIER",
                ["ShortcutChangeFractal"] = "Changer fractale",
                ["ShortcutQuality"] = "Qualité",
                ["ShortcutIterations"] = "Itérations",
                ["ShortcutZoom"] = "Zoom / Dézoom",
                ["ShortcutRegenerate"] = "Régénérer",
                ["ShortcutReset"] = "Réinitialiser",
                ["ShortcutPauseResume"] = "Pause / Reprendre",
                ["ShortcutCancel"] = "Annuler",
                ["ShortcutUndoRedo"] = "Annuler / Rétablir",
                ["ShortcutExportPng"] = "Exporter PNG",
                ["ShortcutHidePanel"] = "Masquer le panneau",
                ["ShortcutFullscreen"] = "Plein écran",
                ["LanguageSection"] = "LANGUE",
                ["LanguageAuto"] = "Auto",
                ["LanguageFrench"] = "Français",
                ["LanguageEnglish"] = "Anglais",
                ["FractalFallback"] = "Fractale",
                ["FractalMandelbrot"] = "Mandelbrot",
                ["FractalJulia"] = "Ensemble de Julia",
                ["FractalBurningShip"] = "Burning Ship",
                ["FractalTricorn"] = "Tricorn",
                ["FractalNewton"] = "Fractale de Newton",
                ["QualityItem"] = "Q{0}. {1} ({2}x{3})",
                ["IterationItem"] = "I{0}. {1} ({2})",
                ["GpuAuto"] = "Auto (GPU le plus rapide)",
                ["GpuCpu"] = "CPU (FP64)",
                ["GpuNone"] = "Aucun GPU OpenCL/CUDA détecté",
                ["CopyLogs"] = "Copier les logs",
                ["CopyLogsHint"] = "Copie le journal pour diagnostiquer la détection GPU",
                ["LogsCopied"] = "Logs copiés dans le presse-papiers.",
                ["LogsCopyFailed"] = "Impossible de copier les logs.",
                ["SettingsSaved"] = "Réglages sauvegardés dans config.toml.",
                ["SettingsSaveFailed"] = "Échec de la sauvegarde (config.toml en lecture seule ?).",
                ["StatusReady"] = "Prêt",
                ["StatusPaused"] = "En pause",
                ["StatusGenerating"] = "En cours",
                ["StatusDone"] = "Terminé",
                ["SpeedValue"] = "{0:F1} l/s",
                ["SpeedPaused"] = "En pause",
                ["Calculating"] = "Calcul...",
                ["TimeValueSeconds"] = "{0:F0}s",
                ["TimeValueMinutes"] = "{0:F1}min",
                ["TimeValueHours"] = "{0:F1}h",
                ["TimePause"] = "Pause",
                ["TimePlaceholder"] = "--",
                ["SpeedPlaceholder"] = "-- lignes/s",
                ["PresetFast"] = "Rapide",
                ["PresetNormal"] = "Normal",
                ["PresetHigh"] = "Haute",
                ["PresetUltra"] = "Ultra",
                ["PresetExtreme"] = "Extrême",
                ["PresetVeryFast"] = "Très rapide",
                ["PresetDetailed"] = "Détaillé",
                ["PresetVeryDetailed"] = "Très détaillé",
                ["SaveImageTitle"] = "Enregistrer l'image",
                ["PngImages"] = "Images PNG",
                ["AllFiles"] = "Tous les fichiers",
                ["LogAppStarted"] = "Application démarrée",
                ["LogInitialFractal"] = "Fractale initiale : {0}",
                ["LogSaveButtonMissing"] = "Bouton de sauvegarde des réglages introuvable.",
                ["LogCopyLogsButtonMissing"] = "Bouton de copie des logs introuvable.",
                ["LogRenderConfigured"] = "Rendu configuré : backend={0}, gpu_device={1}, gpu_device_name='{2}'",
                ["LogScreenResolution"] = "Résolution d'écran détectée : {0}x{1}",
                ["LogInitializingView"] = "Initialisation de la vue",
                ["LogGpuEnumFailed"] = "Énumération GPU impossible : {0}",
                ["LogGpuEnumError"] = "Erreur de détection GPU : {0}",
                ["LogGpuSelectorUpdated"] = "Sélecteur GPU mis à jour ({0} device(s)).",
                ["LogGpuListMissing"] = "Contrôle GpuDeviceList introuvable.",
                ["LogLogsCopied"] = "Logs copiés dans le presse-papiers.",
                ["LogGpuBackendCpu"] = "Backend de rendu : CPU (FP64)",
                ["LogGpuBackendAuto"] = "Backend de rendu : auto (GPU le plus rapide)",
                ["LogGpuBackendDevice"] = "Backend de rendu : GPU [{0}] {1}",
                ["LogUnknown"] = "inconnu",
                ["LogGenerationStart"] = "Génération - Résolution: {0}x{1}, Itérations: {2}, Centre: ({3:F8}, {4:F8}), Échelle: {5:E2}",
                ["LogGenerationGpu"] = "Génération GPU ({0} - {1}) - Durée: {2:F2}s, Vitesse: {3:F1} lignes/s",
                ["LogGenerationDone"] = "Génération terminée - Durée: {0:F2}s, Vitesse: {1:F1} lignes/s",
                ["LogResolution"] = "Résolution: {0} ({1}x{2})",
                ["LogIterations"] = "Itérations: {0} ({1})",
                ["LogFullscreen"] = "Plein écran: {0}",
                ["LogReset"] = "Réinitialisation",
                ["LogRegenerate"] = "Régénération manuelle",
                ["LogPanelShown"] = "Panneau affiché",
                ["LogPanelHidden"] = "Panneau masqué",
                ["LogCancelFirst"] = "Annulation de la première génération - affichage fond noir",
                ["LogStateSaved"] = "État sauvegardé (historique: {0})",
                ["LogHistorySaveError"] = "Erreur sauvegarde historique",
                ["LogUndo"] = "Undo: {0}/{1}",
                ["LogRedo"] = "Redo: {0}/{1}",
                ["LogCancelRestore"] = "Annulation et restauration",
                ["LogPause"] = "Pause",
                ["LogResume"] = "Reprise",
                ["LogFractal"] = "Fractale: {0}",
                ["LogZoomIn"] = "Zoom in (x3)",
                ["LogZoomOut"] = "Zoom out (/3)",
                ["LogExport"] = "Export: {0}",
                ["LogExportSuccess"] = "Export réussi",
                ["LogExportError"] = "Erreur export",
                ["LogGpuFallback"] = "Rendu GPU indisponible, repli CPU : {0}",
                ["LogGpuInvalidParams"] = "Paramètres de rendu GPU invalides.",
                ["LogNewtonCpu"] = "Newton reste sur le chemin CPU.",
                ["LogGpuDisabled"] = "GPU désactivé.",
                ["LogGpuDisabledAfterFailures"] = "Rendu GPU désactivé après plusieurs échecs : {0}",
                ["LogGpuInitFailed"] = "Initialisation GPU impossible : {0}",
                ["LogNoGpu"] = "Aucun GPU OpenCL/CUDA détecté.",
                ["LogGpuDetected"] = "GPU détectés : {0}",
                ["LogUnknownMemory"] = "mémoire inconnue",
                ["LogSessionStarted"] = "Session démarrée : {0}",
                ["LogWriteError"] = "Erreur d'écriture dans le log : {0}",
                ["LogLoggingInitError"] = "Erreur lors de l'initialisation du logging : {0}",
                ["LogConfigLoadError"] = "Erreur lors du chargement de la configuration : {0}",
                ["LogConfigSaveError"] = "Erreur lors de la sauvegarde de la configuration : {0}",
                ["UnitGigabytes"] = "Go",
                ["UnitMegabytes"] = "Mo"
            },
            ["en"] = new(StringComparer.Ordinal)
            {
                ["ActiveFractal"] = "ACTIVE FRACTAL",
                ["FractalType"] = "FRACTAL TYPE",
                ["Zoom"] = "ZOOM",
                ["Status"] = "STATUS",
                ["Speed"] = "SPEED",
                ["Time"] = "TIME",
                ["ComplexCoordinates"] = "COMPLEX COORDINATES",
                ["Center"] = "Center",
                ["Cursor"] = "Cursor",
                ["QualitySection"] = "QUALITY • Q + 1-5",
                ["IterationsSection"] = "ITERATIONS • I + 1-5",
                ["GpuSection"] = "GPU • CLICK TO CHANGE",
                ["Persistence"] = "PERSISTENCE",
                ["SaveSettings"] = "Save settings",
                ["SaveSettingsHint"] = "Fractal, position, quality, iterations and GPU",
                ["KeyboardShortcuts"] = "KEYBOARD SHORTCUTS",
                ["ShortcutChangeFractal"] = "Change fractal",
                ["ShortcutQuality"] = "Quality",
                ["ShortcutIterations"] = "Iterations",
                ["ShortcutZoom"] = "Zoom in / out",
                ["ShortcutRegenerate"] = "Regenerate",
                ["ShortcutReset"] = "Reset",
                ["ShortcutPauseResume"] = "Pause / resume",
                ["ShortcutCancel"] = "Cancel",
                ["ShortcutUndoRedo"] = "Undo / Redo",
                ["ShortcutExportPng"] = "Export PNG",
                ["ShortcutHidePanel"] = "Hide panel",
                ["ShortcutFullscreen"] = "Full screen",
                ["LanguageSection"] = "LANGUAGE",
                ["LanguageAuto"] = "Auto",
                ["LanguageFrench"] = "French",
                ["LanguageEnglish"] = "English",
                ["FractalFallback"] = "Fractal",
                ["FractalMandelbrot"] = "Mandelbrot",
                ["FractalJulia"] = "Julia Set",
                ["FractalBurningShip"] = "Burning Ship",
                ["FractalTricorn"] = "Tricorn",
                ["FractalNewton"] = "Newton Fractal",
                ["QualityItem"] = "Q{0}. {1} ({2}x{3})",
                ["IterationItem"] = "I{0}. {1} ({2})",
                ["GpuAuto"] = "Auto (fastest GPU)",
                ["GpuCpu"] = "CPU (FP64)",
                ["GpuNone"] = "No OpenCL/CUDA GPU detected",
                ["CopyLogs"] = "Copy logs",
                ["CopyLogsHint"] = "Copies the log to diagnose GPU detection",
                ["LogsCopied"] = "Logs copied to clipboard.",
                ["LogsCopyFailed"] = "Could not copy logs.",
                ["SettingsSaved"] = "Settings saved to config.toml.",
                ["SettingsSaveFailed"] = "Save failed (config.toml read-only?).",
                ["StatusReady"] = "Ready",
                ["StatusPaused"] = "Paused",
                ["StatusGenerating"] = "Rendering",
                ["StatusDone"] = "Done",
                ["SpeedValue"] = "{0:F1} lines/s",
                ["SpeedPaused"] = "Paused",
                ["Calculating"] = "Computing...",
                ["TimeValueSeconds"] = "{0:F0}s",
                ["TimeValueMinutes"] = "{0:F1}min",
                ["TimeValueHours"] = "{0:F1}h",
                ["TimePause"] = "Pause",
                ["TimePlaceholder"] = "--",
                ["SpeedPlaceholder"] = "-- lines/s",
                ["PresetFast"] = "Fast",
                ["PresetNormal"] = "Normal",
                ["PresetHigh"] = "High",
                ["PresetUltra"] = "Ultra",
                ["PresetExtreme"] = "Extreme",
                ["PresetVeryFast"] = "Very fast",
                ["PresetDetailed"] = "Detailed",
                ["PresetVeryDetailed"] = "Very detailed",
                ["SaveImageTitle"] = "Save image",
                ["PngImages"] = "PNG images",
                ["AllFiles"] = "All files",
                ["LogAppStarted"] = "Application started",
                ["LogInitialFractal"] = "Initial fractal: {0}",
                ["LogSaveButtonMissing"] = "Save settings button not found.",
                ["LogCopyLogsButtonMissing"] = "Copy logs button not found.",
                ["LogRenderConfigured"] = "Rendering configured: backend={0}, gpu_device={1}, gpu_device_name='{2}'",
                ["LogScreenResolution"] = "Screen resolution detected: {0}x{1}",
                ["LogInitializingView"] = "Initializing view",
                ["LogGpuEnumFailed"] = "GPU enumeration failed: {0}",
                ["LogGpuEnumError"] = "GPU detection error: {0}",
                ["LogGpuSelectorUpdated"] = "GPU selector updated ({0} device(s)).",
                ["LogGpuListMissing"] = "GpuDeviceList control not found.",
                ["LogLogsCopied"] = "Logs copied to clipboard.",
                ["LogGpuBackendCpu"] = "Rendering backend: CPU (FP64)",
                ["LogGpuBackendAuto"] = "Rendering backend: auto (fastest GPU)",
                ["LogGpuBackendDevice"] = "Rendering backend: GPU [{0}] {1}",
                ["LogUnknown"] = "unknown",
                ["LogGenerationStart"] = "Rendering - Resolution: {0}x{1}, Iterations: {2}, Center: ({3:F8}, {4:F8}), Scale: {5:E2}",
                ["LogGenerationGpu"] = "GPU rendering ({0} - {1}) - Duration: {2:F2}s, Speed: {3:F1} lines/s",
                ["LogGenerationDone"] = "Rendering finished - Duration: {0:F2}s, Speed: {1:F1} lines/s",
                ["LogResolution"] = "Resolution: {0} ({1}x{2})",
                ["LogIterations"] = "Iterations: {0} ({1})",
                ["LogFullscreen"] = "Full screen: {0}",
                ["LogReset"] = "Reset",
                ["LogRegenerate"] = "Manual regeneration",
                ["LogPanelShown"] = "Panel shown",
                ["LogPanelHidden"] = "Panel hidden",
                ["LogCancelFirst"] = "First render cancelled - showing black background",
                ["LogStateSaved"] = "State saved (history: {0})",
                ["LogHistorySaveError"] = "History save error",
                ["LogUndo"] = "Undo: {0}/{1}",
                ["LogRedo"] = "Redo: {0}/{1}",
                ["LogCancelRestore"] = "Cancelling and restoring",
                ["LogPause"] = "Pause",
                ["LogResume"] = "Resume",
                ["LogFractal"] = "Fractal: {0}",
                ["LogZoomIn"] = "Zoom in (x3)",
                ["LogZoomOut"] = "Zoom out (/3)",
                ["LogExport"] = "Export: {0}",
                ["LogExportSuccess"] = "Export succeeded",
                ["LogExportError"] = "Export error",
                ["LogGpuFallback"] = "GPU rendering unavailable, CPU fallback: {0}",
                ["LogGpuInvalidParams"] = "Invalid GPU render parameters.",
                ["LogNewtonCpu"] = "Newton stays on the CPU path.",
                ["LogGpuDisabled"] = "GPU disabled.",
                ["LogGpuDisabledAfterFailures"] = "GPU rendering disabled after repeated failures: {0}",
                ["LogGpuInitFailed"] = "GPU initialization failed: {0}",
                ["LogNoGpu"] = "No OpenCL/CUDA GPU detected.",
                ["LogGpuDetected"] = "GPUs detected: {0}",
                ["LogUnknownMemory"] = "unknown memory",
                ["LogSessionStarted"] = "Session started: {0}",
                ["LogWriteError"] = "Log write error: {0}",
                ["LogLoggingInitError"] = "Logging initialization error: {0}",
                ["LogConfigLoadError"] = "Configuration load error: {0}",
                ["LogConfigSaveError"] = "Configuration save error: {0}",
                ["UnitGigabytes"] = "GB",
                ["UnitMegabytes"] = "MB"
            }
        };

        private Localization()
        {
            _requestedLanguage = "auto";
            _language = Resolve("auto");
        }

        private string _requestedLanguage;
        private string _language;

        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler? LanguageChanged;

        public string this[string key] => GetString(key);

        public string LanguageCode => _language;
        public string RequestedLanguage => _requestedLanguage;
        public IReadOnlyList<LanguageOption> AvailableLanguages => LanguageOptions;

        public static string NormalizeLanguage(string? language)
        {
            string value = (language ?? "auto").Trim().ToLowerInvariant();
            return value is "fr" or "en" ? value : "auto";
        }

        private static string Resolve(string requested)
        {
            if (requested is "fr" or "en")
                return requested;
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("fr", StringComparison.OrdinalIgnoreCase)
                ? "fr"
                : "en";
        }

        public void SetLanguage(string? language)
        {
            string requested = NormalizeLanguage(language);
            string resolved = Resolve(requested);

            if (requested == _requestedLanguage && resolved == _language)
                return;

            _requestedLanguage = requested;
            _language = resolved;

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }

        public static string Get(string key) => Instance.GetString(key);

        public static string Format(string key, params object[] args)
        {
            CultureInfo culture;
            try
            {
                culture = CultureInfo.GetCultureInfo(Instance.LanguageCode);
            }
            catch (CultureNotFoundException)
            {
                culture = CultureInfo.InvariantCulture;
            }

            return string.Format(culture, Get(key), args);
        }

        public static string TranslatePresetName(string? name)
        {
            string value = (name ?? "").Trim();
            string key = value.ToLowerInvariant() switch
            {
                "rapide" or "fast" => "PresetFast",
                "normal" => "PresetNormal",
                "haute" or "high" => "PresetHigh",
                "ultra" => "PresetUltra",
                "extrême" or "extreme" => "PresetExtreme",
                "très rapide" or "very fast" => "PresetVeryFast",
                "détaillé" or "detailed" => "PresetDetailed",
                "très détaillé" or "very detailed" => "PresetVeryDetailed",
                _ => ""
            };

            return key.Length > 0 ? Get(key) : value;
        }

        public static string TranslateFractalName(FractalType type) => type switch
        {
            FractalType.Mandelbrot => Get("FractalMandelbrot"),
            FractalType.Julia => Get("FractalJulia"),
            FractalType.BurningShip => Get("FractalBurningShip"),
            FractalType.Tricorn => Get("FractalTricorn"),
            FractalType.Newton => Get("FractalNewton"),
            _ => Get("FractalFallback")
        };

        private string GetString(string key)
        {
            if (Strings.TryGetValue(_language, out var table) && table.TryGetValue(key, out var value))
                return value;
            if (Strings.TryGetValue("en", out var fallback) && fallback.TryGetValue(key, out var fallbackValue))
                return fallbackValue;
            return key;
        }
    }
}
