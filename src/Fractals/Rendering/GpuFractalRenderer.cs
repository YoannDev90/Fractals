using System;
using System.Collections.Generic;
using System.Linq;
using ILGPU;
using ILGPU.Runtime;

namespace Fractals
{
    /// <summary>
    /// Information about a GPU device exposed by a GPU backend.
    /// </summary>
    public sealed record GpuDeviceInfo(
        int Index,
        string Name,
        string Backend,
        long MemorySize,
        int ComputeUnits = 0)
    {
        public string DisplayName => ComputeUnits > 0
            ? $"{Name} ({Backend}, {FormatMemory(MemorySize)}, {ComputeUnits} CU)"
            : $"{Name} ({Backend}, {FormatMemory(MemorySize)})";

        public static string FormatMemory(long bytes)
        {
            if (bytes <= 0) return Localization.Get("LogUnknownMemory");
            double gb = bytes / (1024.0 * 1024.0 * 1024.0);
            return gb >= 1.0
                ? $"{gb:F1} {Localization.Get("UnitGigabytes")}"
                : $"{bytes / (1024.0 * 1024.0):F0} {Localization.Get("UnitMegabytes")}";
        }
    }

    /// <summary>
    /// GPU rendering through ILGPU (CUDA/OpenCL) with automatic CPU fallback.
    /// The kernel computes in float; deep zooms stay on the FP64 CPU path.
    /// </summary>
    public sealed class GpuFractalRenderer : IDisposable
    {
        public static GpuFractalRenderer Shared { get; } = new();

        private readonly bool _forceCpuAccelerator;
        private readonly object _lock = new();
        private readonly OpenCl12Renderer _openCl12 = new(
            includeCpu: Environment.GetEnvironmentVariable("FRACTALS_OPENCL12_INCLUDE_CPU") == "1");
        private readonly bool _forceOpenCl12 =
            Environment.GetEnvironmentVariable("FRACTALS_OPENCL12_ONLY") == "1";

        private Context? _context;
        private Accelerator? _accelerator;
        private MemoryBuffer1D<uint, Stride1D.Dense>? _outputBuffer;
        private MemoryBuffer1D<uint, Stride1D.Dense>? _paletteBuffer;
        private Action<Index2D, ArrayView<uint>, ArrayView<uint>, int, float, float, float, float, float, int, int, float, int, float>? _kernel;
        private bool _disabled;
        private bool _usingOpenCl12;
        private string? _initError;
        private int _consecutiveFailures;
        private int _configuredDeviceIndex = -1;
        private string _configuredDeviceName = "";
        private IReadOnlyList<GpuDeviceInfo>? _deviceInfos;

        public string? DeviceName { get; private set; }
        public string? DeviceBackend { get; private set; }
        public string? LastError { get; private set; }

        public bool IsAvailable
        {
            get
            {
                lock (_lock)
                {
                    return EnsureInitialized(out _);
                }
            }
        }

        public GpuFractalRenderer(bool forceCpuAccelerator = false)
        {
            _forceCpuAccelerator = forceCpuAccelerator;
        }

        /// <summary>
        /// Selects the GPU device by index in <see cref="GetDevices"/>,
        /// or by name substring (takes precedence). Index -1 = auto.
        /// </summary>
        public void Configure(int deviceIndex, string? deviceName, bool forceReset = false)
        {
            lock (_lock)
            {
                int normalizedIndex = deviceIndex < 0 ? -1 : deviceIndex;
                string normalizedName = (deviceName ?? "").Trim();

                if (!forceReset &&
                    _configuredDeviceIndex == normalizedIndex &&
                    string.Equals(_configuredDeviceName, normalizedName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                _configuredDeviceIndex = normalizedIndex;
                _configuredDeviceName = normalizedName;
                _openCl12.Configure(normalizedIndex, normalizedName);
                ResetAccelerator();
            }
        }

        /// <summary>
        /// Lists CUDA/OpenCL GPUs in a stable order (CUDA first, then compute units).
        /// </summary>
        public IReadOnlyList<GpuDeviceInfo> GetDevices()
        {
            lock (_lock)
            {
                if (_deviceInfos != null)
                    return _deviceInfos;

                if (_forceOpenCl12)
                {
                    _deviceInfos = _openCl12.GetDevices();
                    if (_deviceInfos.Count > 0)
                        LastError = null;
                    else
                        LastError = _openCl12.LastError;
                    return _deviceInfos;
                }

                try
                {
                    if (_context != null)
                    {
                        _deviceInfos = BuildDeviceInfos(_context);
                    }
                    else
                    {
                        using var context = Context.CreateDefault();
                        _deviceInfos = BuildDeviceInfos(context);
                    }
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    _deviceInfos = Array.Empty<GpuDeviceInfo>();
                }

                if (!_forceCpuAccelerator && _deviceInfos.Count == 0)
                {
                    var fallbackDevices = _openCl12.GetDevices();
                    if (fallbackDevices.Count > 0)
                    {
                        _deviceInfos = fallbackDevices;
                        LastError = null;
                    }
                    else if (string.IsNullOrWhiteSpace(LastError))
                    {
                        LastError = _openCl12.LastError;
                    }
                }

                return _deviceInfos;
            }
        }

        /// <summary>
        /// Human-readable description of detected GPUs for logs.
        /// </summary>
        public string DescribeDevices()
        {
            var devices = GetDevices();
            if (devices.Count == 0)
                return Localization.Get("LogNoGpu");

            return Localization.Format("LogGpuDetected", string.Join("; ",
                devices.Select(d => $"[{d.Index}] {d.DisplayName}")));
        }

        public bool TryRender(
            int width,
            int height,
            FractalType fractalType,
            int maxIter,
            double scale,
            double offsetX,
            double offsetY,
            double juliaReal,
            double juliaImag,
            double hueMultiplier,
            uint[] palette,
            out uint[]? pixels,
            out string? error)
        {
            pixels = null;
            error = null;

            if (width <= 0 || height <= 0 || maxIter <= 0 || palette.Length == 0)
            {
                error = Localization.Get("LogGpuInvalidParams");
                return false;
            }

            if (fractalType == FractalType.Newton)
            {
                error = Localization.Get("LogNewtonCpu");
                return false;
            }

            lock (_lock)
            {
                if (!EnsureInitialized(out error))
                    return false;

                if (_usingOpenCl12)
                {
                    if (_openCl12.TryRender(
                        width, height, fractalType, maxIter, scale, offsetX, offsetY,
                        juliaReal, juliaImag, hueMultiplier, palette,
                        out pixels, out error))
                    {
                        _consecutiveFailures = 0;
                        LastError = null;
                        return true;
                    }

                    _consecutiveFailures++;
                    LastError = error;
                    if (_consecutiveFailures >= 3)
                    {
                        _disabled = true;
                        _initError = Localization.Format("LogGpuDisabledAfterFailures", error ?? "Unknown error");
                    }
                    return false;
                }

                try
                {
                    int pixelCount = checked(width * height);
                    if (_outputBuffer == null || _outputBuffer.Length != pixelCount)
                    {
                        _outputBuffer?.Dispose();
                        _outputBuffer = _accelerator!.Allocate1D<uint>(pixelCount);
                    }

                    if (_paletteBuffer == null || _paletteBuffer.Length != palette.Length)
                    {
                        _paletteBuffer?.Dispose();
                        _paletteBuffer = _accelerator!.Allocate1D<uint>(palette.Length);
                    }

                    _paletteBuffer.CopyFromCPU(palette);

                    _kernel!(
                        new Index2D(width, height),
                        _outputBuffer.View,
                        _paletteBuffer.View,
                        width,
                        (float)scale,
                        (float)offsetX,
                        (float)offsetY,
                        (float)juliaReal,
                        (float)juliaImag,
                        maxIter,
                        (int)fractalType,
                        (float)(360.0 * hueMultiplier / maxIter),
                        palette.Length,
                        (float)FractalColorizer.PaletteScale);

                    _accelerator!.Synchronize();

                    var result = new uint[pixelCount];
                    _outputBuffer.CopyToCPU(result);
                    pixels = result;
                    _consecutiveFailures = 0;
                    LastError = null;
                    return true;
                }
                catch (Exception ex)
                {
                    _consecutiveFailures++;
                    LastError = ex.Message;
                    error = ex.Message;
                    if (_consecutiveFailures >= 3)
                    {
                        _disabled = true;
                        _initError = Localization.Format("LogGpuDisabledAfterFailures", ex.Message);
                    }
                    return false;
                }
            }
        }

        private bool EnsureInitialized(out string? error)
        {
            if (_disabled)
            {
                error = _initError ?? Localization.Get("LogGpuDisabled");
                return false;
            }

            if (_usingOpenCl12)
            {
                if (_openCl12.TryEnsureInitialized(out error))
                {
                    DeviceName = _openCl12.DeviceName;
                    DeviceBackend = "OpenCL 1.2";
                    return true;
                }

                _disabled = true;
                _initError = Localization.Format("LogGpuInitFailed", error ?? "Unknown error");
                error = _initError;
                return false;
            }

            if (_forceOpenCl12)
            {
                if (TryUseOpenCl12(out error))
                    return true;

                _disabled = true;
                _initError = Localization.Format("LogGpuInitFailed", error ?? "Unknown error");
                error = _initError;
                return false;
            }

            if (_accelerator != null && _kernel != null)
            {
                error = null;
                return true;
            }

            try
            {
                _context = Context.CreateDefault();

                Device? device;
                if (_forceCpuAccelerator ||
                    Environment.GetEnvironmentVariable("FRACTALS_GPU_FORCE_CPU") == "1")
                {
                    device = _context.Devices.FirstOrDefault(d => d.AcceleratorType == AcceleratorType.CPU);
                }
                else
                {
                    device = SelectDevice(GetGpuDevices(_context));
                }

                if (device == null)
                {
                    string? openClError = null;
                    if (!_forceCpuAccelerator && TryUseOpenCl12(out openClError))
                    {
                        error = null;
                        return true;
                    }

                    _disabled = true;
                    _initError = string.IsNullOrWhiteSpace(openClError)
                        ? Localization.Get("LogNoGpu")
                        : Localization.Format("LogGpuInitFailed", openClError);
                    error = _initError;
                    return false;
                }

                _accelerator = device.CreateAccelerator(_context);
                DeviceName = _accelerator.Name;
                DeviceBackend = BackendName(device.AcceleratorType);
                _kernel = _accelerator.LoadAutoGroupedStreamKernel<
                    Index2D, ArrayView<uint>, ArrayView<uint>, int, float, float, float, float, float, int, int, float, int, float
                >(FractalKernel);

                error = null;
                return true;
            }
            catch (Exception ex)
            {
                if (!_forceCpuAccelerator && TryUseOpenCl12(out var openClError))
                {
                    error = null;
                    return true;
                }

                _disabled = true;
                _initError = Localization.Format("LogGpuInitFailed", ex.Message);
                error = _initError;
                return false;
            }
        }

        private bool TryUseOpenCl12(out string? error)
        {
            var devices = _openCl12.GetDevices();
            if (devices.Count == 0)
            {
                error = _openCl12.LastError;
                return false;
            }

            _openCl12.Configure(_configuredDeviceIndex, _configuredDeviceName);
            if (!_openCl12.TryEnsureInitialized(out error))
                return false;

            _usingOpenCl12 = true;
            DeviceName = _openCl12.DeviceName;
            DeviceBackend = "OpenCL 1.2";
            LastError = null;
            return true;
        }

        private Device? SelectDevice(IReadOnlyList<Device> devices)
        {
            if (_configuredDeviceName.Length > 0)
            {
                var named = devices.FirstOrDefault(d =>
                    d.Name.Contains(_configuredDeviceName, StringComparison.OrdinalIgnoreCase));
                if (named != null)
                    return named;
            }

            if (_configuredDeviceIndex >= 0 && _configuredDeviceIndex < devices.Count)
                return devices[_configuredDeviceIndex];

            return devices
                .OrderBy(d => d.AcceleratorType == AcceleratorType.Cuda ? 0 : 1)
                .ThenByDescending(d => d.NumMultiprocessors)
                .ThenByDescending(d => d.MemorySize)
                .FirstOrDefault();
        }

        private static List<Device> GetGpuDevices(Context context)
        {
            return context.Devices
                .Where(d => d.AcceleratorType is AcceleratorType.Cuda or AcceleratorType.OpenCL)
                .OrderBy(d => d.AcceleratorType == AcceleratorType.Cuda ? 0 : 1)
                .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static List<GpuDeviceInfo> BuildDeviceInfos(Context context)
        {
            return GetGpuDevices(context)
                .Select((device, index) => new GpuDeviceInfo(
                    index,
                    device.Name,
                    BackendName(device.AcceleratorType),
                    device.MemorySize,
                    device.NumMultiprocessors))
                .ToList();
        }

        private static string BackendName(AcceleratorType type) => type switch
        {
            AcceleratorType.Cuda => "CUDA",
            AcceleratorType.OpenCL => "OpenCL",
            AcceleratorType.CPU => "CPU",
            _ => type.ToString()
        };

        private void ResetAccelerator()
        {
            _outputBuffer?.Dispose();
            _paletteBuffer?.Dispose();
            _accelerator?.Dispose();
            _context?.Dispose();
            _openCl12.ResetContext();

            _outputBuffer = null;
            _paletteBuffer = null;
            _accelerator = null;
            _context = null;
            _kernel = null;
            _disabled = false;
            _usingOpenCl12 = false;
            _initError = null;
            _consecutiveFailures = 0;
            DeviceName = null;
            DeviceBackend = null;
            LastError = null;
        }

        private static void FractalKernel(
            Index2D index,
            ArrayView<uint> output,
            ArrayView<uint> palette,
            int width,
            float scale,
            float offsetX,
            float offsetY,
            float juliaReal,
            float juliaImag,
            int maxIter,
            int fractalType,
            float hueScale,
            int paletteSize,
            float paletteScale)
        {
            int px = index.X;
            int py = index.Y;
            int outputIndex = py * width + px;

            float x0 = offsetX + px * scale;
            float y0 = offsetY + py * scale;

            if (fractalType == 0)
            {
                // Main cardioid and period-2 bulb: interior points.
                float dx = x0 - 0.25f;
                float yy = y0 * y0;
                float q = dx * dx + yy;
                if (q * (q + dx) <= 0.25f * yy)
                {
                    output[outputIndex] = 0xFF000000u;
                    return;
                }

                float xp1 = x0 + 1.0f;
                if (xp1 * xp1 + yy <= 0.0625f)
                {
                    output[outputIndex] = 0xFF000000u;
                    return;
                }
            }

            float zx, zy, cReal, cImag;
            if (fractalType == 1)
            {
                zx = x0;
                zy = y0;
                cReal = juliaReal;
                cImag = juliaImag;
            }
            else
            {
                zx = 0.0f;
                zy = 0.0f;
                cReal = x0;
                cImag = y0;
            }

            int iter = 0;
            for (; iter < maxIter; iter++)
            {
                float x2 = zx * zx;
                float y2 = zy * zy;
                if (x2 + y2 > 4.0f)
                    break;

                float newX = x2 - y2 + cReal;
                if (fractalType == 2)
                    zy = 2.0f * MathF.Abs(zx) * MathF.Abs(zy) + cImag;
                else if (fractalType == 3)
                    zy = -2.0f * zx * zy + cImag;
                else
                    zy = 2.0f * zx * zy + cImag;
                zx = newX;
            }

            uint color;
            if (iter >= maxIter)
            {
                color = 0xFF000000u;
            }
            else
            {
                float r2 = zx * zx + zy * zy;
                float smooth = iter + 1.0f - MathF.Log(0.5f * MathF.Log(r2)) * 1.4426950408889634f;
                if (!(smooth >= 0.0f) || smooth > 1e30f)
                    smooth = iter;

                float hue = (smooth * hueScale) % 360.0f;
                if (hue < 0.0f)
                    hue += 360.0f;

                int idx = (int)(hue * paletteScale);
                if (idx < 0)
                    idx = 0;
                if (idx >= paletteSize)
                    idx = paletteSize - 1;
                color = palette[idx];
            }

            output[outputIndex] = color;
        }

        public void Dispose()
        {
            lock (_lock)
            {
                ResetAccelerator();
                _openCl12.Dispose();
                _deviceInfos = null;
            }
        }
    }
}
