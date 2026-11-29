using System;
using System.Linq;
using ILGPU;
using ILGPU.Runtime;

namespace Fractals
{
    /// <summary>
    /// Rendu GPU via ILGPU (CUDA/OpenCL) avec repli automatique sur le CPU.
    /// Le noyau calcule en float ; les zooms profonds restent sur le CPU FP64.
    /// </summary>
    public sealed class GpuFractalRenderer : IDisposable
    {
        public static GpuFractalRenderer Shared { get; } = new();

        private readonly bool _forceCpuAccelerator;
        private readonly object _lock = new();

        private Context? _context;
        private Accelerator? _accelerator;
        private MemoryBuffer1D<uint, Stride1D.Dense>? _outputBuffer;
        private MemoryBuffer1D<uint, Stride1D.Dense>? _paletteBuffer;
        private Action<Index2D, ArrayView<uint>, ArrayView<uint>, int, float, float, float, float, float, int, int, float, int, float>? _kernel;
        private bool _disabled;
        private string? _initError;
        private int _consecutiveFailures;

        public string? DeviceName { get; private set; }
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
                error = "Paramètres de rendu GPU invalides.";
                return false;
            }

            if (fractalType == FractalType.Newton)
            {
                error = "Newton reste sur le chemin CPU.";
                return false;
            }

            lock (_lock)
            {
                if (!EnsureInitialized(out error))
                    return false;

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
                        _initError = $"Rendu GPU désactivé après plusieurs échecs : {ex.Message}";
                    }
                    return false;
                }
            }
        }

        private bool EnsureInitialized(out string? error)
        {
            if (_disabled)
            {
                error = _initError ?? "GPU désactivé.";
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
                var device = SelectDevice(_context);
                if (device == null)
                {
                    _disabled = true;
                    _initError = "Aucun GPU OpenCL/CUDA détecté.";
                    error = _initError;
                    return false;
                }

                _accelerator = device.CreateAccelerator(_context);
                DeviceName = _accelerator.Name;
                _kernel = _accelerator.LoadAutoGroupedStreamKernel<
                    Index2D, ArrayView<uint>, ArrayView<uint>, int, float, float, float, float, float, int, int, float, int, float
                >(FractalKernel);

                error = null;
                return true;
            }
            catch (Exception ex)
            {
                _disabled = true;
                _initError = $"Initialisation GPU impossible : {ex.Message}";
                error = _initError;
                return false;
            }
        }

        private Device? SelectDevice(Context context)
        {
            if (_forceCpuAccelerator ||
                Environment.GetEnvironmentVariable("FRACTALS_GPU_FORCE_CPU") == "1")
            {
                return context.Devices.FirstOrDefault(d => d.AcceleratorType == AcceleratorType.CPU);
            }

            return context.Devices
                .Where(d => d.AcceleratorType is AcceleratorType.Cuda or AcceleratorType.OpenCL)
                .OrderBy(d => d.AcceleratorType == AcceleratorType.Cuda ? 0 : 1)
                .ThenByDescending(d => d.MemorySize)
                .FirstOrDefault();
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
                // Cardioïde principale et bulbe de période 2 : points intérieurs.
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
                _outputBuffer?.Dispose();
                _paletteBuffer?.Dispose();
                _accelerator?.Dispose();
                _context?.Dispose();
                _outputBuffer = null;
                _paletteBuffer = null;
                _accelerator = null;
                _context = null;
                _kernel = null;
            }
        }
    }
}
