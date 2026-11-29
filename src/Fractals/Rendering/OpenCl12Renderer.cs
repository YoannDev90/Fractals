using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Fractals
{
    /// <summary>
    /// Minimal OpenCL 1.2 renderer used when ILGPU rejects a device because it
    /// reports OpenCL C 1.2 instead of 2.0 (for example Mesa rusticl).
    /// </summary>
    public sealed unsafe class OpenCl12Renderer : IDisposable
    {
        private const string LibraryName = "OpenCL";
        private const int ClSuccess = 0;
        private const uint ClDeviceTypeGpu = 1u << 2;
        private const uint ClDeviceTypeAll = 0xFFFFFFFFu;
        private const uint ClMemReadOnly = 1u << 2;
        private const uint ClMemWriteOnly = 1u << 1;
        private const uint ClDeviceName = 0x102B;
        private const uint ClDeviceAvailable = 0x1027;
        private const uint ClDeviceCompilerAvailable = 0x1028;
        private const uint ClDeviceGlobalMemSize = 0x101F;
        private const uint ClDeviceMaxComputeUnits = 0x1002;
        private const uint ClProgramBuildLog = 0x1183;

        private const string KernelSource = @"
__kernel void fractal(
    __global uint* output,
    __global const uint* palette,
    int width,
    int height,
    float scale,
    float offsetX,
    float offsetY,
    float juliaReal,
    float juliaImag,
    int maxIter,
    int type,
    float hueScale,
    int paletteSize,
    float paletteScale)
{
    int gid = (int)get_global_id(0);
    int px = gid % width;
    int py = gid / width;
    if (py >= height)
        return;

    float x0 = offsetX + px * scale;
    float y0 = offsetY + py * scale;

    if (type == 0)
    {
        float dx = x0 - 0.25f;
        float yy = y0 * y0;
        float q = dx * dx + yy;
        if (q * (q + dx) <= 0.25f * yy)
        {
            output[gid] = 0xFF000000u;
            return;
        }

        float xp1 = x0 + 1.0f;
        if (xp1 * xp1 + yy <= 0.0625f)
        {
            output[gid] = 0xFF000000u;
            return;
        }
    }

    float zx, zy, cReal, cImag;
    if (type == 1)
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
        if (type == 2)
            zy = 2.0f * fabs(zx) * fabs(zy) + cImag;
        else if (type == 3)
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
        float smooth = iter + 1.0f - log2(0.5f * log(r2));
        if (!(smooth >= 0.0f) || smooth > 1e30f)
            smooth = iter;

        float hue = fmod(smooth * hueScale, 360.0f);
        if (hue < 0.0f)
            hue += 360.0f;

        int idx = (int)(hue * paletteScale);
        if (idx < 0)
            idx = 0;
        if (idx >= paletteSize)
            idx = paletteSize - 1;
        color = palette[idx];
    }

    output[gid] = color;
}
";

        private readonly object _lock = new();
        private readonly bool _includeCpu;
        private List<OpenCl12Device>? _devices;
        private IReadOnlyList<GpuDeviceInfo>? _deviceInfos;
        private int _configuredIndex = -1;
        private string _configuredName = "";

        private IntPtr _context;
        private IntPtr _queue;
        private IntPtr _program;
        private IntPtr _kernel;
        private IntPtr _device;
        private IntPtr _outputBuffer;
        private IntPtr _paletteBuffer;
        private long _outputBytes;
        private long _paletteBytes;
        private int _consecutiveFailures;

        public OpenCl12Renderer(bool includeCpu = false)
        {
            _includeCpu = includeCpu;
        }

        public string? DeviceName { get; private set; }
        public string? LastError { get; private set; }

        public IReadOnlyList<GpuDeviceInfo> GetDevices()
        {
            lock (_lock)
            {
                if (_deviceInfos != null)
                    return _deviceInfos;

                try
                {
                    _devices = EnumerateDevices();
                    _deviceInfos = _devices
                        .Select(d => new GpuDeviceInfo(
                            d.Index, d.Name, "OpenCL 1.2", d.MemorySize, d.ComputeUnits))
                        .ToList();
                    if (_deviceInfos.Count > 0)
                        LastError = null;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    _devices = new List<OpenCl12Device>();
                    _deviceInfos = Array.Empty<GpuDeviceInfo>();
                }

                return _deviceInfos;
            }
        }

        public void Configure(int deviceIndex, string? deviceName)
        {
            lock (_lock)
            {
                int normalizedIndex = deviceIndex < 0 ? -1 : deviceIndex;
                string normalizedName = (deviceName ?? "").Trim();
                if (_configuredIndex == normalizedIndex &&
                    string.Equals(_configuredName, normalizedName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                _configuredIndex = normalizedIndex;
                _configuredName = normalizedName;
                ReleaseContext();
            }
        }

        public bool TryEnsureInitialized(out string? error)
        {
            lock (_lock)
            {
                if (_kernel != IntPtr.Zero)
                {
                    error = null;
                    return true;
                }

                try
                {
                    var devices = GetDevices();
                    if (devices.Count == 0)
                    {
                        error = "No OpenCL device detected.";
                        return false;
                    }

                    var selected = SelectDevice();
                    if (selected == null)
                    {
                        error = "No matching OpenCL device.";
                        return false;
                    }

                    CreateContext(selected);
                    DeviceName = selected.Name;
                    LastError = null;
                    error = null;
                    return true;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    error = ex.Message;
                    ReleaseContext();
                    return false;
                }
            }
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
                error = "Invalid OpenCL render parameters.";
                return false;
            }

            if (fractalType == FractalType.Newton)
            {
                error = "Newton uses the CPU renderer.";
                return false;
            }

            lock (_lock)
            {
                if (!TryEnsureInitialized(out error))
                    return false;

                try
                {
                    int pixelCount = checked(width * height);
                    EnsureBuffers(pixelCount, palette.Length);

                    fixed (uint* palettePtr = palette)
                    {
                        Check(
                            clEnqueueWriteBuffer(
                                _queue,
                                _paletteBuffer,
                                1,
                                IntPtr.Zero,
                                (IntPtr)((long)palette.Length * sizeof(uint)),
                                (IntPtr)palettePtr,
                                0,
                                null,
                                IntPtr.Zero),
                            "clEnqueueWriteBuffer");
                    }

                    SetBufferArgument(0, _outputBuffer);
                    SetBufferArgument(1, _paletteBuffer);
                    SetIntArgument(2, width);
                    SetIntArgument(3, height);
                    SetFloatArgument(4, (float)scale);
                    SetFloatArgument(5, (float)offsetX);
                    SetFloatArgument(6, (float)offsetY);
                    SetFloatArgument(7, (float)juliaReal);
                    SetFloatArgument(8, (float)juliaImag);
                    SetIntArgument(9, maxIter);
                    SetIntArgument(10, (int)fractalType);
                    SetFloatArgument(11, (float)(360.0 * hueMultiplier / maxIter));
                    SetIntArgument(12, palette.Length);
                    SetFloatArgument(13, (float)FractalColorizer.PaletteScale);

                    IntPtr globalSize = (IntPtr)pixelCount;
                    Check(
                        clEnqueueNDRangeKernel(
                            _queue,
                            _kernel,
                            1,
                            null,
                            &globalSize,
                            null,
                            0,
                            null,
                            IntPtr.Zero),
                        "clEnqueueNDRangeKernel");

                    var result = new uint[pixelCount];
                    fixed (uint* resultPtr = result)
                    {
                        Check(
                            clEnqueueReadBuffer(
                                _queue,
                                _outputBuffer,
                                1,
                                IntPtr.Zero,
                                (IntPtr)((long)pixelCount * sizeof(uint)),
                                (IntPtr)resultPtr,
                                0,
                                null,
                                IntPtr.Zero),
                            "clEnqueueReadBuffer");
                    }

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
                        ReleaseContext();
                    return false;
                }
            }
        }

        public void ResetContext()
        {
            lock (_lock)
            {
                ReleaseContext();
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                ReleaseContext();
                _devices = null;
                _deviceInfos = null;
            }
        }

        private List<OpenCl12Device> EnumerateDevices()
        {
            int error = clGetPlatformIDs(0, null, out uint platformCount);
            if (error != ClSuccess || platformCount == 0)
                return new List<OpenCl12Device>();

            var platforms = new IntPtr[platformCount];
            fixed (IntPtr* platformPtr = platforms)
            {
                error = clGetPlatformIDs(platformCount, platformPtr, out _);
            }
            Check(error, "clGetPlatformIDs");

            uint deviceType = _includeCpu ? ClDeviceTypeAll : ClDeviceTypeGpu;
            var result = new List<OpenCl12Device>();
            foreach (var platform in platforms)
            {
                error = clGetDeviceIDs(platform, deviceType, 0, null, out uint deviceCount);
                if (error != ClSuccess || deviceCount == 0)
                    continue;

                var devices = new IntPtr[deviceCount];
                fixed (IntPtr* devicePtr = devices)
                {
                    error = clGetDeviceIDs(platform, deviceType, deviceCount, devicePtr, out _);
                }
                if (error != ClSuccess)
                    continue;

                foreach (var device in devices)
                {
                    if (GetDeviceInfoUInt(device, ClDeviceAvailable) == 0 ||
                        GetDeviceInfoUInt(device, ClDeviceCompilerAvailable) == 0)
                    {
                        continue;
                    }

                    result.Add(new OpenCl12Device(
                        0,
                        device,
                        GetDeviceInfoString(device, ClDeviceName),
                        (long)GetDeviceInfoULong(device, ClDeviceGlobalMemSize),
                        (int)GetDeviceInfoUInt(device, ClDeviceMaxComputeUnits)));
                }
            }

            return result
                .OrderByDescending(d => d.ComputeUnits)
                .ThenByDescending(d => d.MemorySize)
                .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .Select((d, index) => new OpenCl12Device(
                    index, d.DeviceId, d.Name, d.MemorySize, d.ComputeUnits))
                .ToList();
        }

        private OpenCl12Device? SelectDevice()
        {
            var handles = _devices ?? new List<OpenCl12Device>();
            if (_configuredName.Length > 0)
            {
                var named = handles.FirstOrDefault(d =>
                    d.Name.Contains(_configuredName, StringComparison.OrdinalIgnoreCase));
                if (named != null)
                    return named;
            }

            if (_configuredIndex >= 0)
            {
                var indexed = handles.FirstOrDefault(d => d.Index == _configuredIndex);
                if (indexed != null)
                    return indexed;
            }

            return handles
                .OrderByDescending(d => d.ComputeUnits)
                .ThenByDescending(d => d.MemorySize)
                .FirstOrDefault();
        }

        private void CreateContext(OpenCl12Device device)
        {
            _device = device.DeviceId;
            IntPtr deviceId = device.DeviceId;

            _context = clCreateContext(
                null, 1, &deviceId, IntPtr.Zero, IntPtr.Zero, out int error);
            Check(error, "clCreateContext");

            _queue = clCreateCommandQueue(_context, _device, 0, out error);
            Check(error, "clCreateCommandQueue");

            IntPtr sourcePtr = Marshal.StringToHGlobalAnsi(KernelSource);
            try
            {
                IntPtr sourceLength = (IntPtr)Encoding.ASCII.GetByteCount(KernelSource);
                _program = clCreateProgramWithSource(
                    _context, 1, &sourcePtr, &sourceLength, out error);
                Check(error, "clCreateProgramWithSource");
            }
            finally
            {
                Marshal.FreeHGlobal(sourcePtr);
            }

            IntPtr buildDevice = _device;
            error = clBuildProgram(
                _program, 1, &buildDevice, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (error != ClSuccess)
            {
                string log = GetBuildLog(_program, _device);
                throw new OpenClException("clBuildProgram", error, log);
            }

            _kernel = clCreateKernel(_program, "fractal", out error);
            Check(error, "clCreateKernel");
        }

        private void EnsureBuffers(int pixelCount, int paletteLength)
        {
            long outputBytes = (long)pixelCount * sizeof(uint);
            if (_outputBuffer == IntPtr.Zero || _outputBytes != outputBytes)
            {
                if (_outputBuffer != IntPtr.Zero)
                    clReleaseMemObject(_outputBuffer);

                _outputBuffer = clCreateBuffer(
                    _context, ClMemWriteOnly, (IntPtr)outputBytes, IntPtr.Zero, out int error);
                Check(error, "clCreateBuffer(output)");
                _outputBytes = outputBytes;
            }

            long paletteBytes = (long)paletteLength * sizeof(uint);
            if (_paletteBuffer == IntPtr.Zero || _paletteBytes != paletteBytes)
            {
                if (_paletteBuffer != IntPtr.Zero)
                    clReleaseMemObject(_paletteBuffer);

                _paletteBuffer = clCreateBuffer(
                    _context, ClMemReadOnly, (IntPtr)paletteBytes, IntPtr.Zero, out int error);
                Check(error, "clCreateBuffer(palette)");
                _paletteBytes = paletteBytes;
            }
        }

        private void SetBufferArgument(uint index, IntPtr buffer)
        {
            IntPtr value = buffer;
            Check(
                clSetKernelArg(_kernel, index, (IntPtr)IntPtr.Size, (IntPtr)(&value)),
                "clSetKernelArg");
        }

        private void SetIntArgument(uint index, int value)
        {
            Check(
                clSetKernelArg(_kernel, index, (IntPtr)sizeof(int), (IntPtr)(&value)),
                "clSetKernelArg");
        }

        private void SetFloatArgument(uint index, float value)
        {
            Check(
                clSetKernelArg(_kernel, index, (IntPtr)sizeof(float), (IntPtr)(&value)),
                "clSetKernelArg");
        }

        private void ReleaseContext()
        {
            if (_outputBuffer != IntPtr.Zero)
            {
                clReleaseMemObject(_outputBuffer);
                _outputBuffer = IntPtr.Zero;
            }

            if (_paletteBuffer != IntPtr.Zero)
            {
                clReleaseMemObject(_paletteBuffer);
                _paletteBuffer = IntPtr.Zero;
            }

            if (_kernel != IntPtr.Zero)
            {
                clReleaseKernel(_kernel);
                _kernel = IntPtr.Zero;
            }

            if (_program != IntPtr.Zero)
            {
                clReleaseProgram(_program);
                _program = IntPtr.Zero;
            }

            if (_queue != IntPtr.Zero)
            {
                clReleaseCommandQueue(_queue);
                _queue = IntPtr.Zero;
            }

            if (_context != IntPtr.Zero)
            {
                clReleaseContext(_context);
                _context = IntPtr.Zero;
            }

            _device = IntPtr.Zero;
            _outputBytes = 0;
            _paletteBytes = 0;
            _consecutiveFailures = 0;
            DeviceName = null;
        }

        private static uint GetDeviceInfoUInt(IntPtr device, uint parameter)
        {
            uint value;
            Check(
                clGetDeviceInfo(
                    device, parameter, (IntPtr)sizeof(uint), (IntPtr)(&value), out _),
                "clGetDeviceInfo");
            return value;
        }

        private static ulong GetDeviceInfoULong(IntPtr device, uint parameter)
        {
            ulong value;
            Check(
                clGetDeviceInfo(
                    device, parameter, (IntPtr)sizeof(ulong), (IntPtr)(&value), out _),
                "clGetDeviceInfo");
            return value;
        }

        private static string GetDeviceInfoString(IntPtr device, uint parameter)
        {
            IntPtr size;
            if (clGetDeviceInfo(
                device, parameter, IntPtr.Zero, IntPtr.Zero, out size) != ClSuccess ||
                size == IntPtr.Zero)
            {
                return "";
            }

            var buffer = new byte[(int)size];
            fixed (byte* bufferPtr = buffer)
            {
                if (clGetDeviceInfo(
                    device, parameter, size, (IntPtr)bufferPtr, out _) != ClSuccess)
                {
                    return "";
                }
            }

            return Encoding.UTF8.GetString(buffer).TrimEnd('\0');
        }

        private static string GetBuildLog(IntPtr program, IntPtr device)
        {
            IntPtr size;
            if (clGetProgramBuildInfo(
                program, device, ClProgramBuildLog, IntPtr.Zero, IntPtr.Zero, out size) != ClSuccess ||
                size == IntPtr.Zero)
            {
                return "";
            }

            var buffer = new byte[(int)size];
            fixed (byte* bufferPtr = buffer)
            {
                if (clGetProgramBuildInfo(
                    program, device, ClProgramBuildLog, size, (IntPtr)bufferPtr, out _) != ClSuccess)
                {
                    return "";
                }
            }

            return Encoding.UTF8.GetString(buffer).TrimEnd('\0');
        }

        private static void Check(int error, string operation)
        {
            if (error != ClSuccess)
                throw new OpenClException(operation, error);
        }

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clGetPlatformIDs(
            uint numEntries, IntPtr* platforms, out uint numPlatforms);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clGetDeviceIDs(
            IntPtr platform, uint deviceType, uint numEntries, IntPtr* devices, out uint numDevices);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clGetDeviceInfo(
            IntPtr device, uint parameter, IntPtr valueSize, IntPtr value, out IntPtr valueSizeRet);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr clCreateContext(
            IntPtr* properties,
            uint numDevices,
            IntPtr* devices,
            IntPtr notify,
            IntPtr userData,
            out int error);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr clCreateCommandQueue(
            IntPtr context, IntPtr device, ulong properties, out int error);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr clCreateProgramWithSource(
            IntPtr context,
            uint count,
            IntPtr* strings,
            IntPtr* lengths,
            out int error);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clBuildProgram(
            IntPtr program,
            uint numDevices,
            IntPtr* devices,
            IntPtr options,
            IntPtr notify,
            IntPtr userData);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clGetProgramBuildInfo(
            IntPtr program,
            IntPtr device,
            uint parameter,
            IntPtr valueSize,
            IntPtr value,
            out IntPtr valueSizeRet);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private static extern IntPtr clCreateKernel(
            IntPtr program, string kernelName, out int error);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clSetKernelArg(
            IntPtr kernel, uint index, IntPtr size, IntPtr value);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr clCreateBuffer(
            IntPtr context, ulong flags, IntPtr size, IntPtr hostPointer, out int error);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clEnqueueWriteBuffer(
            IntPtr queue,
            IntPtr buffer,
            uint blocking,
            IntPtr offset,
            IntPtr size,
            IntPtr pointer,
            uint numEvents,
            IntPtr* eventWaitList,
            IntPtr evt);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clEnqueueNDRangeKernel(
            IntPtr queue,
            IntPtr kernel,
            uint workDimensions,
            IntPtr* globalWorkOffset,
            IntPtr* globalWorkSize,
            IntPtr* localWorkSize,
            uint numEvents,
            IntPtr* eventWaitList,
            IntPtr evt);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clEnqueueReadBuffer(
            IntPtr queue,
            IntPtr buffer,
            uint blocking,
            IntPtr offset,
            IntPtr size,
            IntPtr pointer,
            uint numEvents,
            IntPtr* eventWaitList,
            IntPtr evt);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clReleaseMemObject(IntPtr buffer);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clReleaseKernel(IntPtr kernel);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clReleaseProgram(IntPtr program);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clReleaseCommandQueue(IntPtr queue);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int clReleaseContext(IntPtr context);
    }

    internal sealed record OpenCl12Device(
        int Index,
        IntPtr DeviceId,
        string Name,
        long MemorySize,
        int ComputeUnits);

    internal sealed class OpenClException : Exception
    {
        public OpenClException(string operation, int errorCode, string? buildLog = null)
            : base(string.IsNullOrWhiteSpace(buildLog)
                ? $"{operation} failed with OpenCL error {errorCode}."
                : $"{operation} failed with OpenCL error {errorCode}: {buildLog}")
        {
            ErrorCode = errorCode;
        }

        public int ErrorCode { get; }
    }
}
