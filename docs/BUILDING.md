# Building and GPU setup

## Prerequisites

- **.NET 11 SDK**: [download](https://dotnet.microsoft.com/download/dotnet/11.0).
- Optional: an OpenCL or CUDA runtime for GPU rendering.

## Build, test, run

```bash
dotnet restore Fractals.sln
dotnet build Fractals.sln -c Release
dotnet test tests/Fractals.Tests/Fractals.Tests.csproj -c Release
dotnet run --project src/Fractals
```

Headless smoke test:

```bash
xvfb-run -a -s "-screen 0 1920x1080x24" \
  dotnet src/Fractals/bin/Release/net11.0/Fractals.dll
```

## GPU rendering (optional)

Rendering can be accelerated through **ILGPU** (CUDA or OpenCL). If no compatible GPU or runtime is available, the application automatically falls back to the SIMD CPU path.

- **Windows**: the graphics driver usually provides OpenCL/CUDA.
- **Linux AMD**: install an OpenCL runtime (ROCm OpenCL or Mesa Rusticl) **and** the ICD loader with the `libOpenCL.so` symlink.
  - Debian/Ubuntu: `sudo apt install ocl-icd-opencl-dev`
  - Arch Linux: `sudo pacman -S ocl-icd rocm-opencl-runtime clinfo`, then `sudo usermod -aG render "$USER"` and log in again. If ROCm does not support your GPU, use Mesa Rusticl with `RUSTICL_ENABLE=radeonsi`.
  - Fedora: `sudo dnf install ocl-icd-devel`
  - Verify with `clinfo -l`: your GPU should appear. Without the `libOpenCL.so` symlink, ILGPU does not detect OpenCL and the CPU path is used.
- **macOS**: OpenCL is deprecated; CPU fallback is expected.

Configuration in `config.toml`:

```toml
[rendering]
backend = "auto"       # auto | cpu | gpu ("gpu" still falls back to CPU)
gpu_min_scale = 0.0001 # below this, CPU FP64 for deep zooms
gpu_device = -1        # -1 = auto, otherwise an index from the panel/log
gpu_device_name = ""   # device-name substring, takes precedence over gpu_device
```

The **GPU** panel section lets you choose `Auto`, `CPU`, or a specific device; the selection is applied immediately. Device indices are the ones shown in the panel and in the `GPU détectés : [0] ... [1] ...` log line.

The **Save settings** button writes the current fractal, position, quality, iterations, and GPU backend/device to `config.toml` for the next launch.

The GPU computes in **FP32**. Below `gpu_min_scale` (the size of one pixel in complex units), the application uses the **FP64** CPU path to avoid precision artifacts. The **Newton** fractal always stays on the CPU.

> Release binaries do not include `config.toml`: the application uses built-in defaults. To customize, place a `config.toml` next to the executable (a template is in `src/Fractals/config.toml`).

> The first GPU render includes kernel compilation by the driver; later renders reuse the compiled kernel.

Diagnostics: `FRACTALS_GPU_FORCE_CPU=1` forces ILGPU's CPU accelerator (useful for testing the kernel without a GPU).

## Publishing

Replace `RID` with `win-x64`, `linux-x64`, `osx-x64`, or `osx-arm64`:

```bash
dotnet publish src/Fractals/Fractals.csproj -c Release \
  -r RID \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishTrimmed=false \
  -p:EnableCompressionInSingleFile=true \
  -p:DebuggerSupport=false \
  -p:DebugType=None \
  -o ./publish/RID
```

Binaries are self-contained and single-file. Trimming is disabled because ILGPU compiles its kernels at runtime.

## Continuous integration and releases

- `.github/workflows/ci.yml` builds and tests the project on every push and pull request.
- `.github/workflows/release.yml` publishes Windows, Linux, and macOS binaries when a `v*` or `Fractals-v*` tag is created, then attaches them and `SHA256SUMS.txt` to the GitHub release.
