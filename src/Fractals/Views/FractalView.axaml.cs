using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Media.Imaging;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SN = System.Numerics;
using Vec = System.Numerics.Vector<double>;
using VecL = System.Numerics.Vector<long>;

namespace Fractals
{
    public partial class FractalView : UserControl
    {
        // Refactored components
        private readonly FractalLogger _logger;
        private readonly FractalHistory _history;
        private readonly FractalPresetManager _presetManager;
        private readonly FractalPanelManager _panelManager;
        private readonly AppConfig _config;
        private IReadOnlyList<GpuDeviceInfo> _gpuDevices = Array.Empty<GpuDeviceInfo>();
        private bool _gpuDevicesLogged;

        // Current fractal state
        private FractalType _currentFractalType = FractalType.Mandelbrot;
        private double _fractalCenterX = -0.5;
        private double _fractalCenterY;
        private double _fractalScale = 3.0;

        // Julia parameters
        private double _juliaConstantReal = -0.7;
        private double _juliaConstantImag = 0.27015;

        // View and rendering
        private double _viewZoom = 1.0;
        private double _viewOffsetX;
        private double _viewOffsetY;
        private WriteableBitmap? _bitmap;
        private bool _isGenerating = true;
        private bool _isPaused;
        private CancellationTokenSource? _generationCts;
        private readonly SemaphoreSlim _historySaveGate = new(1, 1);

        // Current dimensions
        private int _currentImageWidth;
        private int _currentImageHeight;
        private int _maxIter = 300;

        // Previous state for quick cancel (X key)
        private WriteableBitmap? _previousBitmap;
        private FractalState? _previousState;

        // Mouse position
        private Point _lastMousePosition;
        private long _lastCursorUpdateTicks;

        // Generation statistics
        private double _generationSpeed;
        private TimeSpan _lastGenerationTime;
        private int _currentLine;

        // Q and I key state
        private bool _qKeyPressed;
        private bool _iKeyPressed;

        public FractalView()
        {
            _config = AppConfig.Instance;
            Localization.Instance.SetLanguage(_config.UiLanguage);
            InitializeComponent();
            Focusable = true;
            Localization.Instance.LanguageChanged += OnLanguageChanged;

            // Initialize components
            if (Enum.TryParse<FractalType>(_config.DefaultFractal, true, out var defaultFractal))
                _currentFractalType = defaultFractal;
            FractalColorizer.Configure(_config.ColorSaturation, _config.ColorValue, _config.HueMultiplier);

            _logger = new FractalLogger(_config.LoggingEnabled, _config.LogLevel, _config.LogRetentionDays);
            _logger.Log(Localization.Get("LogAppStarted"));
            _logger.Log(Localization.Format("LogInitialFractal", _currentFractalType));

            var saveButton = this.FindControl<Border>("SaveSettingsButton");
            if (saveButton != null)
            {
                saveButton.Cursor = new Cursor(StandardCursorType.Hand);
                saveButton.PointerPressed += OnSaveSettingsPressed;
            }
            else
            {
                _logger.Log(Localization.Get("LogSaveButtonMissing"), "WARNING");
            }

            var copyLogsButton = this.FindControl<Border>("CopyLogsButton");
            if (copyLogsButton != null)
            {
                copyLogsButton.Cursor = new Cursor(StandardCursorType.Hand);
                copyLogsButton.PointerPressed += OnCopyLogsPressed;
            }
            else
            {
                _logger.Log(Localization.Get("LogCopyLogsButtonMissing"), "WARNING");
            }

            _history = new FractalHistory(_config.GetHistoryDirectory(), maxStates: _config.MaxHistoryStates);

            // Start with a default resolution
            int screenWidth = 1920;
            int screenHeight = 1080;
            _presetManager = new FractalPresetManager(screenWidth, screenHeight, _config.QualityPresets, _config.IterationPresets);
            _presetManager.SetQualityIndex(_config.DefaultQuality);
            _presetManager.SetIterationIndex(_config.DefaultIterations);
            _panelManager = new FractalPanelManager(this);
            _panelManager.SetGpuDeviceSelectedHandler(OnGpuDeviceSelected);
            _panelManager.SetLanguageSelectedHandler(OnLanguageSelected);
            GpuFractalRenderer.Shared.Configure(_config.GpuDeviceIndex, _config.GpuDeviceName);
            _logger.Log(Localization.Format("LogRenderConfigured", _config.RenderingBackend,
                _config.GpuDeviceIndex, _config.GpuDeviceName));
            ApplyUiConfig();

            if (!_config.ShowPanelOnStartup)
                _panelManager.TogglePanelVisibility();

            _fractalCenterX = _config.InitialCenterX;
            _fractalCenterY = _config.InitialCenterY;
            _fractalScale = _config.InitialScale;

            _currentImageWidth = _presetManager.CurrentQuality.Width;
            _currentImageHeight = _presetManager.CurrentQuality.Height;
            _maxIter = _presetManager.CurrentIteration.MaxIterations;

            this.AttachedToVisualTree += async (_, _) =>
            {
                this.Focus();

                // Get the screen resolution
                var window = this.VisualRoot as Window;
                if (window != null)
                {
                    var screen = window.Screens.ScreenFromWindow(window);
                    if (screen != null)
                    {
                        screenWidth = screen.Bounds.Width;
                        screenHeight = screen.Bounds.Height;

                        _logger.Log(Localization.Format("LogScreenResolution", screenWidth, screenHeight));

                        _presetManager.UpdateScreenResolution(screenWidth, screenHeight);
                        _currentImageWidth = _presetManager.CurrentQuality.Width;
                        _currentImageHeight = _presetManager.CurrentQuality.Height;
                    }
                }

                _logger.Log(Localization.Get("LogInitializingView"));
                UpdateAllDisplays();
                await GenerateFractalAsync(true);
                _ = LoadGpuDevicesAsync();
            };

            this.PointerMoved += OnPointerMoved;
            this.PointerPressed += OnPointerPressed;
        }

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            _lastMousePosition = e.GetPosition(this);

            // Mouse events can arrive at several kHz, so limit
            // TextBlock updates to about 60 Hz.
            long now = Environment.TickCount64;
            if (now - _lastCursorUpdateTicks < 16)
                return;
            _lastCursorUpdateTicks = now;

            var (mouseX, mouseY) = GetComplexCoordinatesAtMouse();
            _panelManager.UpdateCursorDisplay(mouseX, mouseY);
        }

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            // Future click handling
        }

        private async Task LoadGpuDevicesAsync()
        {
            try
            {
                _gpuDevices = await Task.Run(() => GpuFractalRenderer.Shared.GetDevices());
            }
            catch (Exception ex)
            {
                _logger.Log(Localization.Format("LogGpuEnumFailed", ex.Message), "WARNING");
                _gpuDevices = Array.Empty<GpuDeviceInfo>();
            }

            bool updated = await Dispatcher.UIThread.InvokeAsync(() =>
                _panelManager.UpdateGpuDeviceDisplay(
                    _gpuDevices,
                    _config.GpuDeviceIndex,
                    _config.GpuDeviceName,
                    _config.RenderingBackend));

            _logger.Log(
                updated
                    ? Localization.Format("LogGpuSelectorUpdated", _gpuDevices.Count)
                    : Localization.Get("LogGpuListMissing"),
                updated ? "INFO" : "WARNING");

            if (!_gpuDevicesLogged)
            {
                _logger.Log(GpuFractalRenderer.Shared.DescribeDevices());
                _gpuDevicesLogged = true;
            }

            if (_gpuDevices.Count == 0 && !string.IsNullOrWhiteSpace(GpuFractalRenderer.Shared.LastError))
            {
                _logger.Log(
                    Localization.Format("LogGpuEnumError", GpuFractalRenderer.Shared.LastError),
                    "WARNING");
            }
        }

        private void OnGpuDeviceSelected(int selection)
        {
            switch (selection)
            {
                case -2:
                    _config.RenderingBackend = "cpu";
                    _config.GpuDeviceIndex = -1;
                    _config.GpuDeviceName = "";
                    _logger.Log(Localization.Get("LogGpuBackendCpu"));
                    break;

                case -1:
                    _config.RenderingBackend = "auto";
                    _config.GpuDeviceIndex = -1;
                    _config.GpuDeviceName = "";
                    _logger.Log(Localization.Get("LogGpuBackendAuto"));
                    break;

                default:
                    _config.RenderingBackend = "gpu";
                    _config.GpuDeviceIndex = selection;
                    _config.GpuDeviceName = "";
                    var device = _gpuDevices.FirstOrDefault(d => d.Index == selection);
                    _logger.Log(Localization.Format("LogGpuBackendDevice", selection,
                        device?.DisplayName ?? Localization.Get("LogUnknown")));
                    break;
            }

            GpuFractalRenderer.Shared.Configure(_config.GpuDeviceIndex, _config.GpuDeviceName, forceReset: true);
            _panelManager.UpdateGpuDeviceDisplay(
                _gpuDevices,
                _config.GpuDeviceIndex,
                _config.GpuDeviceName,
                _config.RenderingBackend);

            _ = GenerateFractalAsync(showProgress: true);
        }

        private void OnSaveSettingsPressed(object? sender, PointerPressedEventArgs e)
        {
            _config.UiLanguage = Localization.Instance.RequestedLanguage;
            bool saved = _config.SaveRuntimeSettings(
                _presetManager.CurrentQualityIndex,
                _presetManager.CurrentIterationIndex,
                _currentFractalType,
                _fractalCenterX,
                _fractalCenterY,
                _fractalScale);

            _panelManager.ShowSettingsSaved(saved);
            _logger.Log(
                saved ? Localization.Get("SettingsSaved") : Localization.Get("SettingsSaveFailed"),
                saved ? "INFO" : "ERROR");
        }

        private async void OnCopyLogsPressed(object? sender, PointerPressedEventArgs e)
        {
            string logs = _logger.GetRecentLogs();
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;

            if (clipboard == null || string.IsNullOrWhiteSpace(logs))
            {
                _panelManager.ShowLogsCopied(false);
                _logger.Log(Localization.Get("LogsCopyFailed"), "WARNING");
                return;
            }

            try
            {
                await clipboard.SetTextAsync(logs);
                _panelManager.ShowLogsCopied(true);
                _logger.Log(Localization.Get("LogLogsCopied"));
            }
            catch (Exception ex)
            {
                _panelManager.ShowLogsCopied(false);
                _logger.LogError(Localization.Get("LogsCopyFailed"), ex);
            }
        }

        private void OnLanguageSelected(string code)
        {
            _config.UiLanguage = Localization.NormalizeLanguage(code);
            Localization.Instance.SetLanguage(_config.UiLanguage);
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            _config.UiLanguage = Localization.Instance.RequestedLanguage;
            _panelManager.ResetSaveSettingsStatus();
            _panelManager.ResetCopyLogsStatus();
            UpdateAllDisplays();
        }

        private void ApplyUiConfig()
        {
            FontFamily = new FontFamily(_config.FontFamily);
            FontSize = _config.FontSize;

            if (this.FindControl<Border>("InfoPanel") is { } panel &&
                Color.TryParse(_config.PanelBackground, out var panelColor))
            {
                panel.Background = new SolidColorBrush(panelColor);
            }

            if (Color.TryParse(_config.HighlightColor, out var highlight))
            {
                _panelManager.ConfigureHighlight(highlight);

                if (this.FindControl<TextBlock>("FractalTypeText") is { } title)
                    title.Foreground = new SolidColorBrush(highlight);
            }
        }

        private void UpdateAllDisplays()
        {
            _panelManager.UpdateFractalTypeDisplay(_currentFractalType);
            _panelManager.UpdateZoomDisplay(_viewZoom, _fractalScale);
            _panelManager.UpdateCenterDisplay(_fractalCenterX, _fractalCenterY);
            _panelManager.UpdateQualityDisplay(_presetManager.QualityPresets, _presetManager.CurrentQualityIndex);
            _panelManager.UpdateIterationDisplay(_presetManager.IterationPresets, _presetManager.CurrentIterationIndex);
            _panelManager.UpdateLanguageDisplay(Localization.Instance.RequestedLanguage);
            UpdateGenerationDisplay();
        }

        private void UpdateGenerationDisplay()
        {
            var quality = _presetManager.CurrentQuality;
            var iteration = _presetManager.CurrentIteration;

            _panelManager.UpdateGenerationDisplay(
                _isGenerating, _isPaused, _generationSpeed,
                _currentLine, _currentImageHeight, _lastGenerationTime,
                quality.Name, iteration.Name
            );
        }

        private async Task GenerateFractalAsync(bool showProgress)
        {
            _generationCts?.Cancel();
            var cts = new CancellationTokenSource();
            _generationCts = cts;
            var token = cts.Token;

            int width = _currentImageWidth;
            int height = _currentImageHeight;
            int maxIter = _maxIter;
            FractalType fractalType = _currentFractalType;
            double juliaReal = _juliaConstantReal;
            double juliaImag = _juliaConstantImag;

            double scale = _fractalScale / Math.Min(width, height);
            double offsetX = _fractalCenterX - (_fractalScale * width / height) / 2;
            double offsetY = _fractalCenterY - _fractalScale / 2;

            // Real coordinate of each column, computed once per frame.
            var xCoords = new double[width];
            for (int px = 0; px < width; px++)
                xCoords[px] = offsetX + px * scale;

            _logger.Log(Localization.Format("LogGenerationStart", width, height, maxIter,
                _fractalCenterX, _fractalCenterY, _fractalScale));

            _isGenerating = true;
            _isPaused = false;
            _currentLine = 0;

            // Save the current state BEFORE generating
            if (_bitmap != null)
            {
                SaveCurrentState();
            }

            // Reset the view
            _viewZoom = 1.0;
            _viewOffsetX = 0.0;
            _viewOffsetY = 0.0;

            var bitmap = new WriteableBitmap(
                new PixelSize(width, height),
                new Vector(96, 96),
                Avalonia.Platform.PixelFormat.Bgra8888,
                Avalonia.Platform.AlphaFormat.Opaque
            );
            _bitmap = bitmap;

            UpdateAllDisplays();

            if (ShouldUseGpu(fractalType, scale))
            {
                var gpuStopwatch = Stopwatch.StartNew();
                uint[]? gpuPixels = null;
                string? gpuError = null;
                bool gpuRendered = false;

                try
                {
                    gpuRendered = await Task.Run(
                        () => GpuFractalRenderer.Shared.TryRender(
                            width, height, fractalType, maxIter, scale, offsetX, offsetY,
                            juliaReal, juliaImag, FractalColorizer.HueMultiplier,
                            FractalColorizer.GetPalette(), out gpuPixels, out gpuError),
                        token);
                }
                catch (OperationCanceledException)
                {
                    if (ReferenceEquals(_generationCts, cts))
                    {
                        _isGenerating = false;
                        _isPaused = false;
                        UpdateGenerationDisplay();
                    }
                    return;
                }
                catch (Exception ex)
                {
                    gpuError = ex.Message;
                }

                if (token.IsCancellationRequested)
                {
                    _isGenerating = false;
                    _isPaused = false;
                    UpdateGenerationDisplay();
                    return;
                }

                if (gpuRendered && gpuPixels != null)
                {
                    CopyFullBufferToBitmap(bitmap, gpuPixels, width, height);

                    _currentLine = height;
                    _lastGenerationTime = gpuStopwatch.Elapsed;
                    _generationSpeed = _lastGenerationTime.TotalSeconds > 0
                        ? height / _lastGenerationTime.TotalSeconds
                        : 0;
                    _isGenerating = false;
                    _isPaused = false;
                    UpdateGenerationDisplay();

                    await SaveStateToHistoryAsync();

                    _logger.Log(Localization.Format("LogGenerationGpu",
                        GpuFractalRenderer.Shared.DeviceBackend ?? "",
                        GpuFractalRenderer.Shared.DeviceName ?? "",
                        _lastGenerationTime.TotalSeconds,
                        _generationSpeed));
                    return;
                }

                if (!string.IsNullOrEmpty(gpuError))
                {
                    _logger.Log(Localization.Format("LogGpuFallback", gpuError), "WARNING");
                }
            }

            bool reportProgress = showProgress && _config.ShowProgress;
            int bandHeight = Math.Clamp(_config.RefreshEveryNLines * 32, 64, 256);
            var bandBuffer = new uint[bandHeight * width];
            var stopwatch = Stopwatch.StartNew();

            try
            {
                for (int bandStart = 0; bandStart < height; bandStart += bandHeight)
                {
                    // Pause handling
                    while (_isPaused && !token.IsCancellationRequested)
                    {
                        UpdateGenerationDisplay();
                        await Task.Delay(50);
                    }
                    token.ThrowIfCancellationRequested();

                    int yStart = bandStart;
                    int yEnd = Math.Min(bandStart + bandHeight, height);

                    // Parallel computation off the UI thread
                    await Task.Run(
                        () => ComputeBand(bandBuffer, xCoords, width, yStart, yEnd, scale, offsetY,
                                          fractalType, maxIter, juliaReal, juliaImag, token),
                        token);

                    token.ThrowIfCancellationRequested();

                    // Copy to the bitmap on the UI thread
                    CopyBandToBitmap(bitmap, bandBuffer, width, yStart, yEnd);

                    _currentLine = yEnd;
                    double elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
                    _generationSpeed = elapsedSeconds > 0 ? yEnd / elapsedSeconds : 0;

                    if (reportProgress)
                    {
                        UpdateGenerationDisplay();
                        InvalidateVisual();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                if (ReferenceEquals(_generationCts, cts))
                {
                    _isGenerating = false;
                    _isPaused = false;
                    UpdateGenerationDisplay();
                }
                return;
            }

            if (!ReferenceEquals(_generationCts, cts))
            {
                return;
            }

            _lastGenerationTime = stopwatch.Elapsed;
            _isGenerating = false;
            _isPaused = false;
            UpdateGenerationDisplay();

            // Save to history
            await SaveStateToHistoryAsync();

            _logger.Log(Localization.Format("LogGenerationDone",
                _lastGenerationTime.TotalSeconds,
                height / _lastGenerationTime.TotalSeconds));
        }

        private bool ShouldUseGpu(FractalType fractalType, double scale)
        {
            if (_config.RenderingBackend == "cpu")
                return false;
            if (fractalType == FractalType.Newton)
                return false;
            return scale >= _config.GpuMinScale;
        }

        private static void ComputeBand(uint[] bandBuffer, double[] xCoords, int width, int yStart, int yEnd,
            double scale, double offsetY, FractalType fractalType, int maxIter,
            double juliaReal, double juliaImag, CancellationToken token)
        {
            var options = new ParallelOptions { CancellationToken = token };
            bool useSimd = fractalType is FractalType.Mandelbrot or FractalType.Julia
                or FractalType.BurningShip or FractalType.Tricorn;
            double hueScale = 360.0 * FractalColorizer.HueMultiplier / maxIter;

            Parallel.For(yStart, yEnd, options, py =>
            {
                int rowBase = (py - yStart) * width;
                double y0 = py * scale + offsetY;

                if (fractalType == FractalType.Newton)
                {
                    ComputeNewtonRowSimd(bandBuffer, rowBase, xCoords, width, y0, maxIter);
                    return;
                }

                if (useSimd)
                {
                    ComputeRowSimd(bandBuffer, rowBase, xCoords, width, y0, fractalType, maxIter,
                        juliaReal, juliaImag, hueScale);
                    return;
                }

                for (int px = 0; px < width; px++)
                {
                    double x0 = xCoords[px];

                    int iter = FractalCalculator.Calculate(
                        fractalType, x0, y0, maxIter,
                        juliaReal, juliaImag,
                        out double lastX, out double lastY);

                    bandBuffer[rowBase + px] = fractalType == FractalType.Newton
                        ? FractalColorizer.GetNewtonArgb(iter, maxIter, lastX, lastY)
                        : FractalColorizer.GetArgb(iter, maxIter, lastX, lastY, hueScale);
                }
            });
        }

        private static void ComputeRowSimd(uint[] bandBuffer, int rowBase, double[] xCoords, int width,
            double y0, FractalType fractalType, int maxIter, double juliaReal, double juliaImag,
            double hueScale)
        {
            int lanes = Vec.Count;
            bool isMandelbrot = fractalType == FractalType.Mandelbrot;
            bool isBurningShip = fractalType == FractalType.BurningShip;
            bool isTricorn = fractalType == FractalType.Tricorn;
            bool usePixelConstant = isMandelbrot || isBurningShip || isTricorn;

            var zero = Vec.Zero;
            var zeroMask = VecL.Zero;
            var one = new Vec(1.0);
            var two = new Vec(2.0);
            var four = new Vec(4.0);
            var quarter = new Vec(0.25);
            var sixteenth = new Vec(0.0625);
            var maxIterVector = new Vec(maxIter);
            var y0Vector = new Vec(y0);
            var juliaRealVector = new Vec(juliaReal);
            var juliaImagVector = new Vec(juliaImag);

            int px = 0;
            for (; px + lanes <= width; px += lanes)
            {
                var x0 = new Vec(xCoords.AsSpan(px, lanes));

                Vec vx, vy, cReal, cImag;
                if (usePixelConstant)
                {
                    vx = zero;
                    vy = zero;
                    cReal = x0;
                    cImag = y0Vector;
                }
                else
                {
                    vx = x0;
                    vy = y0Vector;
                    cReal = juliaRealVector;
                    cImag = juliaImagVector;
                }

                Vec counts = zero;
                VecL outsideMask = zeroMask;
                if (isMandelbrot)
                {
                    // Points inside the main cardioid or the period-2 bulb are skipped.
                    var dx = x0 - quarter;
                    var yy = y0Vector * y0Vector;
                    var q = dx * dx + yy;
                    var insideCardioid = SN.Vector.LessThanOrEqual(q * (q + dx), quarter * yy);
                    var xPlusOne = x0 + one;
                    var insideBulb = SN.Vector.LessThanOrEqual(xPlusOne * xPlusOne + yy, sixteenth);
                    var inside = insideCardioid | insideBulb;
                    outsideMask = SN.Vector.Equals(inside, zeroMask);
                    counts = SN.Vector.ConditionalSelect(inside, maxIterVector, zero);
                }

                Vec lastX = zero;
                Vec lastY = zero;
                VecL previousActive = isMandelbrot ? outsideMask : new VecL(-1L);

                for (int i = 0; i < maxIter; i++)
                {
                    var magnitude = vx * vx + vy * vy;
                    var active = SN.Vector.LessThanOrEqual(magnitude, four);
                    if (isMandelbrot)
                        active &= outsideMask;

                    // Remember z for points that just escaped
                    // (once only, not on every following iteration).
                    var justEscaped = previousActive & SN.Vector.OnesComplement(active);
                    lastX = SN.Vector.ConditionalSelect(justEscaped, vx, lastX);
                    lastY = SN.Vector.ConditionalSelect(justEscaped, vy, lastY);

                    if (SN.Vector.EqualsAll(active, zeroMask))
                        break;

                    var newX = vx * vx - vy * vy + cReal;
                    if (isBurningShip)
                        vy = two * SN.Vector.Abs(vx) * SN.Vector.Abs(vy) + cImag;
                    else if (isTricorn)
                        vy = SN.Vector.Negate(two * vx * vy) + cImag;
                    else
                        vy = two * vx * vy + cImag;
                    vx = newX;

                    counts += SN.Vector.ConditionalSelect(active, one, zero);
                    previousActive = active;
                }

                for (int lane = 0; lane < lanes; lane++)
                {
                    int iter = (int)counts[lane];
                    bandBuffer[rowBase + px + lane] =
                        FractalColorizer.GetArgb(iter, maxIter, lastX[lane], lastY[lane], hueScale);
                }
            }

            // Remainder of the row (width not a multiple of Vec.Count).
            for (; px < width; px++)
            {
                int iter = FractalCalculator.Calculate(
                    fractalType, xCoords[px], y0, maxIter,
                    juliaReal, juliaImag,
                    out double lastX, out double lastY);

                bandBuffer[rowBase + px] = FractalColorizer.GetArgb(iter, maxIter, lastX, lastY, hueScale);
            }
        }

        private static void ComputeNewtonRowSimd(uint[] bandBuffer, int rowBase, double[] xCoords, int width,
            double y0, int maxIter)
        {
            int lanes = Vec.Count;
            var zero = Vec.Zero;
            var zeroMask = VecL.Zero;
            var one = new Vec(1.0);
            var two = new Vec(2.0);
            var three = new Vec(3.0);
            var tolerance = new Vec(1e-10);
            var singularDenominator = new Vec(1e-24);
            var y0Vector = new Vec(y0);

            int px = 0;
            for (; px + lanes <= width; px += lanes)
            {
                var vx = new Vec(xCoords.AsSpan(px, lanes));
                var vy = y0Vector;
                var counts = zero;
                var active = new VecL(-1L);
                var lastX = zero;
                var lastY = zero;

                for (int i = 0; i < maxIter; i++)
                {
                    var x2 = vx * vx - vy * vy;
                    var y2 = two * vx * vy;

                    var x3 = x2 * vx - y2 * vy - one;
                    var y3 = x2 * vy + y2 * vx;

                    var denomX = three * x2;
                    var denomY = three * y2;
                    var denom = denomX * denomX + denomY * denomY;
                    var validDenominator = SN.Vector.GreaterThanOrEqual(denom, singularDenominator);
                    var safeDenom = SN.Vector.ConditionalSelect(validDenominator, denom, one);

                    var divX = (x3 * denomX + y3 * denomY) / safeDenom;
                    var divY = (y3 * denomX - x3 * denomY) / safeDenom;
                    divX = SN.Vector.ConditionalSelect(active, divX, zero);
                    divY = SN.Vector.ConditionalSelect(active, divY, zero);

                    vx = SN.Vector.ConditionalSelect(active, vx - divX, vx);
                    vy = SN.Vector.ConditionalSelect(active, vy - divY, vy);

                    var converged = SN.Vector.LessThan(SN.Vector.Abs(divX), tolerance)
                        & SN.Vector.LessThan(SN.Vector.Abs(divY), tolerance);
                    var stillActive = active & SN.Vector.OnesComplement(converged) & validDenominator;
                    var justStopped = active & SN.Vector.OnesComplement(stillActive);

                    lastX = SN.Vector.ConditionalSelect(justStopped, vx, lastX);
                    lastY = SN.Vector.ConditionalSelect(justStopped, vy, lastY);

                    counts += SN.Vector.ConditionalSelect(stillActive, one, zero);
                    active = stillActive;

                    if (SN.Vector.EqualsAll(active, zeroMask))
                        break;
                }

                // Lanes that reach maxIter keep their final z for coloring.
                lastX = SN.Vector.ConditionalSelect(active, vx, lastX);
                lastY = SN.Vector.ConditionalSelect(active, vy, lastY);

                for (int lane = 0; lane < lanes; lane++)
                {
                    int iter = (int)counts[lane];
                    bandBuffer[rowBase + px + lane] =
                        FractalColorizer.GetNewtonArgb(iter, maxIter, lastX[lane], lastY[lane]);
                }
            }

            for (; px < width; px++)
            {
                int iter = FractalCalculator.Calculate(
                    FractalType.Newton, xCoords[px], y0, maxIter, 0, 0,
                    out double lastX, out double lastY);

                bandBuffer[rowBase + px] = FractalColorizer.GetNewtonArgb(iter, maxIter, lastX, lastY);
            }
        }

        private static void CopyBandToBitmap(WriteableBitmap bitmap, uint[] bandBuffer, int width, int yStart, int yEnd)
        {
            using var framebuffer = bitmap.Lock();

            unsafe
            {
                byte* destination = (byte*)framebuffer.Address;
                int stride = framebuffer.RowBytes;
                int rowBytes = width * sizeof(uint);
                long totalBytes = (long)rowBytes * (yEnd - yStart);

                fixed (uint* source = bandBuffer)
                {
                    if (stride == rowBytes)
                    {
                        Buffer.MemoryCopy(
                            source,
                            destination + (long)yStart * stride,
                            totalBytes,
                            totalBytes);
                    }
                    else
                    {
                        for (int py = yStart; py < yEnd; py++)
                        {
                            Buffer.MemoryCopy(
                                source + (long)(py - yStart) * width,
                                destination + (long)py * stride,
                                rowBytes,
                                rowBytes);
                        }
                    }
                }
            }
        }

        private static void CopyFullBufferToBitmap(WriteableBitmap bitmap, uint[] buffer, int width, int height)
        {
            using var framebuffer = bitmap.Lock();

            unsafe
            {
                byte* destination = (byte*)framebuffer.Address;
                int stride = framebuffer.RowBytes;
                int rowBytes = width * sizeof(uint);
                long totalBytes = (long)rowBytes * height;

                fixed (uint* source = buffer)
                {
                    if (stride == rowBytes)
                    {
                        Buffer.MemoryCopy(source, destination, totalBytes, totalBytes);
                    }
                    else
                    {
                        for (int py = 0; py < height; py++)
                        {
                            Buffer.MemoryCopy(
                                source + (long)py * width,
                                destination + (long)py * stride,
                                rowBytes,
                                rowBytes);
                        }
                    }
                }
            }
        }

        protected override async void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            // Track the Q and I key state
            if (e.Key == Key.Q)
            {
                _qKeyPressed = true;
                return;
            }
            if (e.Key == Key.I)
            {
                _iKeyPressed = true;
                return;
            }

            // Handle C and X even while generating
            if (e.Key == Key.C && _isGenerating)
            {
                _isPaused = !_isPaused;
                _logger.Log(_isPaused ? Localization.Get("LogPause") : Localization.Get("LogResume"));
                UpdateGenerationDisplay();
                return;
            }

            if (e.Key == Key.X && _isGenerating)
            {
                CancelAndRestorePrevious();
                return;
            }

            if (_isGenerating) return;

            switch (e.Key)
            {
                // History
                case Key.Z:
                    await PerformUndo();
                    return;
                case Key.Y:
                    await PerformRedo();
                    return;

                // Fractals F1-F5
                case Key.F1:
                    ChangeFractal(FractalType.Mandelbrot, -0.5, 0.0);
                    return;
                case Key.F2:
                    ChangeFractal(FractalType.Julia, 0.0, 0.0);
                    return;
                case Key.F3:
                    ChangeFractal(FractalType.BurningShip, -0.5, -0.5);
                    return;
                case Key.F4:
                    ChangeFractal(FractalType.Tricorn, 0.0, 0.0);
                    return;
                case Key.F5:
                    ChangeFractal(FractalType.Newton, 0.0, 0.0);
                    return;

                // Quality Q + 1-5
                case Key.D1:
                case Key.D2:
                case Key.D3:
                case Key.D4:
                case Key.D5:
                case Key.NumPad1:
                case Key.NumPad2:
                case Key.NumPad3:
                case Key.NumPad4:
                case Key.NumPad5:
                    if (_qKeyPressed)
                    {
                        // Q + digit = change quality
                        int qIndex = e.Key >= Key.D1 && e.Key <= Key.D5 ? e.Key - Key.D1 : e.Key - Key.NumPad1;
                        if (_presetManager.SetQualityIndex(qIndex))
                        {
                            var preset = _presetManager.CurrentQuality;
                            _currentImageWidth = preset.Width;
                            _currentImageHeight = preset.Height;
                            _logger.Log(Localization.Format("LogResolution",
                                Localization.TranslatePresetName(preset.Name), preset.Width, preset.Height));
                            _panelManager.UpdateQualityDisplay(_presetManager.QualityPresets, qIndex);
                            _ = GenerateFractalAsync(true);
                        }
                    }
                    else if (_iKeyPressed)
                    {
                        // I + digit = change iterations
                        int iIndex = e.Key >= Key.D1 && e.Key <= Key.D5 ? e.Key - Key.D1 : e.Key - Key.NumPad1;
                        if (_presetManager.SetIterationIndex(iIndex))
                        {
                            var preset = _presetManager.CurrentIteration;
                            _maxIter = preset.MaxIterations;
                            _logger.Log(Localization.Format("LogIterations",
                                Localization.TranslatePresetName(preset.Name), preset.MaxIterations));
                            _panelManager.UpdateIterationDisplay(_presetManager.IterationPresets, iIndex);
                            _ = GenerateFractalAsync(true);
                        }
                    }
                    return;

                // Other commands
                case Key.F11:
                    var window = this.VisualRoot as Window;
                    if (window != null)
                    {
                        var newState = window.WindowState == WindowState.FullScreen
                            ? WindowState.Normal
                            : WindowState.FullScreen;
                        _logger.Log(Localization.Format("LogFullscreen", newState));
                        window.WindowState = newState;
                    }
                    return;

                case Key.S:
                    if (_bitmap != null)
                    {
                        await SaveBitmapWithDialog(_bitmap);
                    }
                    return;

                case Key.R:
                    _logger.Log(Localization.Get("LogReset"));
                    _fractalCenterX = -0.5;
                    _fractalCenterY = 0.0;
                    _fractalScale = 3.0;
                    _ = GenerateFractalAsync(true);
                    return;

                case Key.N:
                    _logger.Log(Localization.Get("LogRegenerate"));
                    _ = GenerateFractalAsync(true);
                    return;

                case Key.Add:
                case Key.OemPlus:
                    _logger.Log(Localization.Get("LogZoomIn"));
                    RegenerateAtMousePosition(true);
                    return;

                case Key.Subtract:
                case Key.OemMinus:
                    _logger.Log(Localization.Get("LogZoomOut"));
                    RegenerateAtMousePosition(false);
                    return;

                case Key.H:
                    bool visible = _panelManager.TogglePanelVisibility();
                    _logger.Log(visible ? Localization.Get("LogPanelShown") : Localization.Get("LogPanelHidden"));
                    return;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);

            // Reset the Q and I key state
            if (e.Key == Key.Q)
            {
                _qKeyPressed = false;
            }
            if (e.Key == Key.I)
            {
                _iKeyPressed = false;
            }
        }

        private void ChangeFractal(FractalType type, double centerX, double centerY)
        {
            _currentFractalType = type;
            _fractalCenterX = centerX;
            _fractalCenterY = centerY;
            _fractalScale = 3.0;
            _logger.Log(Localization.Format("LogFractal", type));
            _ = GenerateFractalAsync(true);
        }

        private void CancelAndRestorePrevious()
        {
            _generationCts?.Cancel();
            _isGenerating = false;
            _isPaused = false;

            if (_previousBitmap != null && _previousState != null)
            {
                _logger.Log(Localization.Get("LogCancelRestore"));

                _bitmap = _previousBitmap;

                // Restore the full state
                _fractalCenterX = _previousState.FractalCenterX;
                _fractalCenterY = _previousState.FractalCenterY;
                _fractalScale = _previousState.FractalScale;
                _maxIter = _previousState.MaxIterations;
                _currentImageWidth = _previousState.ImageWidth;
                _currentImageHeight = _previousState.ImageHeight;
                _currentFractalType = _previousState.FractalType;
                _juliaConstantReal = _previousState.JuliaConstantReal;
                _juliaConstantImag = _previousState.JuliaConstantImag;
                _lastGenerationTime = _previousState.GenerationTime;
                _viewZoom = _previousState.ViewZoom;
                _viewOffsetX = _previousState.ViewOffsetX;
                _viewOffsetY = _previousState.ViewOffsetY;

                _presetManager.SetQualityIndex(_previousState.QualityIndex);
                _presetManager.SetIterationIndex(_previousState.IterationIndex);

                UpdateAllDisplays();
                InvalidateVisual();
            }
            else
            {
                // First render cancelled - show a black background
                _logger.Log(Localization.Get("LogCancelFirst"));

                _bitmap = new WriteableBitmap(
                    new PixelSize(_currentImageWidth, _currentImageHeight),
                    new Vector(96, 96),
                    Avalonia.Platform.PixelFormat.Bgra8888,
                    Avalonia.Platform.AlphaFormat.Opaque
                );

                // Fill with black
                using (var lockedBitmap = _bitmap.Lock())
                {
                    unsafe
                    {
                        var ptr = (uint*)lockedBitmap.Address.ToPointer();
                        int totalPixels = _currentImageWidth * _currentImageHeight;
                        for (int i = 0; i < totalPixels; i++)
                        {
                            ptr[i] = 0xFF000000; // Opaque black (ARGB)
                        }
                    }
                }

                UpdateAllDisplays();
                InvalidateVisual();
            }
        }

        private void SaveCurrentState()
        {
            if (_bitmap == null) return;

            _previousBitmap = _bitmap;
            _previousState = new FractalState
            {
                FractalCenterX = _fractalCenterX,
                FractalCenterY = _fractalCenterY,
                FractalScale = _fractalScale,
                MaxIterations = _maxIter,
                ImageWidth = _currentImageWidth,
                ImageHeight = _currentImageHeight,
                QualityIndex = _presetManager.CurrentQualityIndex,
                IterationIndex = _presetManager.CurrentIterationIndex,
                ViewZoom = _viewZoom,
                ViewOffsetX = _viewOffsetX,
                ViewOffsetY = _viewOffsetY,
                FractalType = _currentFractalType,
                JuliaConstantReal = _juliaConstantReal,
                JuliaConstantImag = _juliaConstantImag,
                GenerationTime = _lastGenerationTime,
                Timestamp = DateTime.Now
            };
        }

        private async Task SaveStateToHistoryAsync()
        {
            if (_bitmap == null) return;

            var bitmap = _bitmap;
            var state = new FractalState
            {
                FractalCenterX = _fractalCenterX,
                FractalCenterY = _fractalCenterY,
                FractalScale = _fractalScale,
                MaxIterations = _maxIter,
                ImageWidth = _currentImageWidth,
                ImageHeight = _currentImageHeight,
                QualityIndex = _presetManager.CurrentQualityIndex,
                IterationIndex = _presetManager.CurrentIterationIndex,
                ViewZoom = _viewZoom,
                ViewOffsetX = _viewOffsetX,
                ViewOffsetY = _viewOffsetY,
                FractalType = _currentFractalType,
                JuliaConstantReal = _juliaConstantReal,
                JuliaConstantImag = _juliaConstantImag,
                GenerationTime = _lastGenerationTime,
                Timestamp = DateTime.Now
            };

            await _historySaveGate.WaitAsync();
            try
            {
                await Task.Run(() => _history.AddState(state, bitmap));
                _logger.Log(Localization.Format("LogStateSaved", _history.Count));
            }
            catch (Exception ex)
            {
                _logger.LogError(Localization.Get("LogHistorySaveError"), ex);
            }
            finally
            {
                _historySaveGate.Release();
            }
        }

        private async Task PerformUndo()
        {
            var state = _history.Undo();
            if (state != null)
            {
                await LoadState(state);
                _logger.Log(Localization.Format("LogUndo", _history.CurrentIndex + 1, _history.Count));
            }
        }

        private async Task PerformRedo()
        {
            var state = _history.Redo();
            if (state != null)
            {
                await LoadState(state);
                _logger.Log(Localization.Format("LogRedo", _history.CurrentIndex + 1, _history.Count));
            }
        }

        private async Task LoadState(FractalState state)
        {
            var bitmap = _history.LoadImage(state);
            if (bitmap == null) return;

            _bitmap = bitmap;
            _fractalCenterX = state.FractalCenterX;
            _fractalCenterY = state.FractalCenterY;
            _fractalScale = state.FractalScale;
            _maxIter = state.MaxIterations;
            _currentImageWidth = state.ImageWidth;
            _currentImageHeight = state.ImageHeight;
            _currentFractalType = state.FractalType;
            _juliaConstantReal = state.JuliaConstantReal;
            _juliaConstantImag = state.JuliaConstantImag;
            _lastGenerationTime = state.GenerationTime;
            _viewZoom = state.ViewZoom;
            _viewOffsetX = state.ViewOffsetX;
            _viewOffsetY = state.ViewOffsetY;

            _presetManager.SetQualityIndex(state.QualityIndex);
            _presetManager.SetIterationIndex(state.IterationIndex);

            SaveCurrentState();
            UpdateAllDisplays();
            InvalidateVisual();

            await Task.CompletedTask;
        }

        private void RegenerateAtMousePosition(bool zoomIn)
        {
            var (complexX, complexY) = ScreenToComplex(_lastMousePosition);
            _fractalCenterX = complexX;
            _fractalCenterY = complexY;

            double zoomFactor = _config.ZoomFactor > 1.0 ? _config.ZoomFactor : 3.0;
            if (zoomIn)
                _fractalScale /= zoomFactor;
            else
                _fractalScale *= zoomFactor;

            _ = GenerateFractalAsync(true);
        }

        private (double, double) GetComplexCoordinatesAtMouse()
        {
            return ScreenToComplex(_lastMousePosition);
        }

        private (double X, double Y) ScreenToComplex(Point screenPoint)
        {
            double baseScale = Math.Min(Bounds.Width / _currentImageWidth, Bounds.Height / _currentImageHeight);
            double displayScale = baseScale * _viewZoom;

            double imgX = (screenPoint.X - (Bounds.Width - _currentImageWidth * displayScale) / 2 - _viewOffsetX) / displayScale;
            double imgY = (screenPoint.Y - (Bounds.Height - _currentImageHeight * displayScale) / 2 - _viewOffsetY) / displayScale;

            double scale = _fractalScale / Math.Min(_currentImageWidth, _currentImageHeight);
            double offsetX = _fractalCenterX - (_fractalScale * _currentImageWidth / _currentImageHeight) / 2;
            double offsetY = _fractalCenterY - _fractalScale / 2;

            return (imgX * scale + offsetX, imgY * scale + offsetY);
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);

            if (_bitmap != null)
            {
                double baseScaleX = Bounds.Width / _currentImageWidth;
                double baseScaleY = Bounds.Height / _currentImageHeight;
                double baseScale = Math.Min(baseScaleX, baseScaleY);
                double finalScale = baseScale * _viewZoom;
                double displayWidth = _currentImageWidth * finalScale;
                double displayHeight = _currentImageHeight * finalScale;
                double offsetX = (Bounds.Width - displayWidth) / 2 + _viewOffsetX;
                double offsetY = (Bounds.Height - displayHeight) / 2 + _viewOffsetY;

                context.DrawImage(_bitmap,
                    new Rect(0, 0, _currentImageWidth, _currentImageHeight),
                    new Rect(offsetX, offsetY, displayWidth, displayHeight));
            }
        }

        private async Task SaveBitmapWithDialog(WriteableBitmap bitmap)
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;

            var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Localization.Get("SaveImageTitle"),
                SuggestedFileName = $"fractal_{DateTime.Now:yyyyMMdd_HHmmss}_{_currentImageWidth}x{_currentImageHeight}.png",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType(Localization.Get("PngImages")) { Patterns = new[] { "*.png" } },
                    new FilePickerFileType(Localization.Get("AllFiles")) { Patterns = new[] { "*.*" } }
                },
                DefaultExtension = "png"
            });

            if (file != null)
            {
                try
                {
                    _logger.Log(Localization.Format("LogExport", file.Name));
                    await using var stream = await file.OpenWriteAsync();
                    bitmap.Save(stream, PngBitmapEncoderOptions.Default);
                    _logger.Log(Localization.Get("LogExportSuccess"));
                }
                catch (Exception ex)
                {
                    _logger.LogError(Localization.Get("LogExportError"), ex);
                }
            }
        }
    }
}

