# 🎨 Fractals Explorer — Interactive Fractal Explorer

A cross-platform interactive application for exploring and rendering fractals (Mandelbrot, Julia, Burning Ship, Tricorn, Newton) in high resolution, built with Avalonia UI and .NET 11.

![.NET](https://img.shields.io/badge/.NET-11.0-512BD4?style=flat-square&logo=dotnet)
![Avalonia](https://img.shields.io/badge/Avalonia-11.3.23-8B44AC?style=flat-square)
![CI](https://github.com/YoannDev90/Fractals/actions/workflows/ci.yml/badge.svg)
![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-lightgrey?style=flat-square)

> The application UI and source comments are in French; this README is in English.

## 📥 Download

### Pre-built binaries

Download the latest release for your operating system:

| Platform | Architecture | Download |
|----------|--------------|----------|
| 🪟 **Windows** | x64 | [Fractals-windows-x64.exe](https://github.com/YoannDev90/Fractals/releases/latest/download/Fractals-windows-x64.exe) |
| 🐧 **Linux** | x64 | [Fractals-linux-x64](https://github.com/YoannDev90/Fractals/releases/latest/download/Fractals-linux-x64) |
| 🍎 **macOS** | Intel (x64) | [Fractals-osx-x64.zip](https://github.com/YoannDev90/Fractals/releases/latest/download/Fractals-osx-x64.zip) |
| 🍎 **macOS** | Apple Silicon (ARM64) | [Fractals-osx-arm64.zip](https://github.com/YoannDev90/Fractals/releases/latest/download/Fractals-osx-arm64.zip) |

**Installation:**

1. Download the archive for your platform.
2. Extract it.
3. Run `Fractals` (Linux/macOS) or `Fractals.exe` (Windows).

**macOS:** On first launch, right-click the app and choose **Open** to bypass Gatekeeper.

**Linux:** If needed, make the binary executable with `chmod +x Fractals`.

---

## 📋 Table of Contents

- [Download](#-download)
- [Features](#-features)
- [Available Fractals](#-available-fractals)
- [Usage](#-usage)
- [Keyboard Shortcuts](#-keyboard-shortcuts)
- [Quality Presets](#-quality-presets)
- [Iteration Levels](#-iteration-levels)
- [Architecture](#-architecture)
- [Building](#-building)
- [Contributing](#-contributing)
- [License](#-license)

## ✨ Features

### 🎯 Multiple fractals

- **Mandelbrot**: the classic, iconic fractal.
- **Julia Set**: Julia sets with customizable parameters.
- **Burning Ship**: a Mandelbrot variant using absolute values.
- **Tricorn**: Mandelbrot with complex conjugation.
- **Newton Fractal**: based on the Newton–Raphson method.

### 🔍 Interactive exploration

- **Near-infinite zoom**: explore fractals at extreme zoom levels.
- **Real-time navigation**: see the complex coordinates under the cursor.
- **Cursor-centered zoom**: zoom directly at the mouse position with `+` and `-`.
- **Progressive rendering**: watch the fractal appear line by line.
- **Pause/resume**: pause a long render with `C`.
- **Fast cancellation**: cancel the current render with `X`.

### 🎨 High-quality rendering

- **5 quality presets**, from 720p to 8K (7680×4320).
- **5 iteration levels**, from 100 to 2000 iterations.
- **Smooth coloring** for fluid gradients.
- **Optimized algorithms** with unsafe code and SIMD where it matters.
- **Automatic screen-resolution adaptation**.

### ⚡ GPU acceleration

- **ILGPU backend** with CUDA and OpenCL support.
- **Automatic CPU fallback** when no compatible GPU or runtime is available.
- **GPU device selector** in the panel: choose `Auto`, `CPU`, or a specific device.
- **Stable device indices** based on backend and device name.

### 💾 History, export, and persistence

- **Undo/redo history** with `Z` and `Y` (up to 50 states).
- **High-resolution PNG export** with a save dialog.
- **Automatic file naming** including date, time, and resolution.
- **Automatic history snapshots** after each render.
- **Save settings** button: persist the current fractal, position, quality, iterations, and GPU backend/device to `config.toml` for the next launch.

### 🎛️ Modern interface

- **Floating panel** with a glass-morphism design.
- **Live information**:
  - zoom level and precision;
  - center and cursor coordinates;
  - render statistics (speed, time remaining);
  - active fractal type;
  - selected quality and iteration level;
  - detected GPU devices.
- **Hideable panel** with `H` for clean screenshots.
- **Full-screen mode** with `F11`.

### 📝 Logging

- **Automatic log files** in `~/.local/share/Fractals/` (Linux/macOS) or `%LOCALAPPDATA%\Fractals\` (Windows).
- **Millisecond timestamps**.
- **Full traceability** of user actions and renders.

## 🌀 Available Fractals

| Key | Fractal | Description |
|-----|---------|-------------|
| **F1** | Mandelbrot | The classic fractal, centered on (-0.5, 0). |
| **F2** | Julia Set | Julia set with `c = -0.7 + 0.27015i`. |
| **F3** | Burning Ship | Variant applying `abs()` to the coordinates. |
| **F4** | Tricorn | Mandelbrot with complex conjugation. |
| **F5** | Newton Fractal | Based on `z³ - 1 = 0` with Newton's method. |

## 🎮 Usage

### First launch

1. **Start the application**: it opens with a Mandelbrot render.
2. **Wait for the render**: the fractal appears progressively.
3. **Explore**: use `+` and `-` to zoom in and out at the cursor.
4. **Switch fractals**: press `F1`–`F5`.
5. **Change quality**: press `Q` then `1`–`5`.
6. **Change iterations**: press `I` then `1`–`5`.

### Advanced exploration

- **Precise zoom**: place the cursor on an interesting area and press `+`.
- **History**: use `Z` (undo) and `Y` (redo) to move through your exploration.
- **Pause**: press `C` to pause a long render.
- **Cancel**: press `X` to cancel and return to the previous state.
- **Export**: press `S` to save the current image as PNG.
- **Persist settings**: click **Save settings** in the panel to write the current view and rendering choices to `config.toml`.

## ⌨️ Keyboard Shortcuts

### Navigation and fractals

| Key | Action |
|-----|--------|
| **F1–F5** | Change fractal type (Mandelbrot, Julia, Burning Ship, Tricorn, Newton). |
| **+ / -** | Zoom in / zoom out, centered on the cursor. |
| **R** | Reset the view to the initial position. |

### Quality and rendering

| Key | Action |
|-----|--------|
| **Q + 1–5** | Change quality (resolution). |
| **I + 1–5** | Change iteration level. |
| **N** | Regenerate the fractal manually. |

### Render controls

| Key | Action |
|-----|--------|
| **C** | Pause / resume rendering. |
| **X** | Cancel the render and return to the previous state. |

### History and saving

| Key | Action |
|-----|--------|
| **Z** | Undo (go back in history). |
| **Y** | Redo (go forward in history). |
| **S** | Save the current image as PNG. |

### Interface

| Key | Action |
|-----|--------|
| **H** | Hide / show the information panel. |
| **F11** | Toggle full-screen mode. |

## 📐 Quality Presets

The UI labels remain in French; the table below shows the label you will see.

| Index | UI label | Resolution | Shortcut |
|-------|----------|------------|----------|
| 1 | **Rapide** | 1280 × 720 | Q+1 |
| 2 | **Normal** | Screen resolution | Q+2 |
| 3 | **Haute** | 2560 × 1440 | Q+3 |
| 4 | **Ultra** | 3840 × 2160 (4K) | Q+4 |
| 5 | **Extrême** | 7680 × 4320 (8K) | Q+5 |

## 🔄 Iteration Levels

| Index | UI label | Iterations | Shortcut | Approx. time at 1080p |
|-------|----------|------------|----------|------------------------|
| 1 | **Très rapide** | 100 | I+1 | ~0.5 s |
| 2 | **Rapide** | 300 | I+2 | ~1.5 s |
| 3 | **Normal** | 500 | I+3 | ~2.5 s |
| 4 | **Détaillé** | 1000 | I+4 | ~5 s |
| 5 | **Très détaillé** | 2000 | I+5 | ~10 s |

*Times are approximate and depend on your CPU/GPU.*

## 🏗️ Architecture

### Technologies

- **.NET 11.0**: modern, high-performance runtime.
- **Avalonia UI 11.3.23**: cross-platform desktop UI.
- **C#** with unsafe code and SIMD intrinsics for performance-critical paths.
- **Skia** (through Avalonia) for graphics and bitmap rendering.
- **Tomlyn** for TOML configuration.
- **ILGPU** for CUDA/OpenCL compute kernels.

### Project layout

```
Fractals/
├── Fractals.sln
├── README.md
├── .github/
│   └── workflows/
│       ├── ci.yml
│       └── release.yml
├── src/
│   └── Fractals/
│       ├── Fractals.csproj
│       ├── App.axaml / App.axaml.cs
│       ├── Program.cs
│       ├── MainWindow.axaml / MainWindow.axaml.cs
│       ├── app.manifest
│       ├── config.toml
│       ├── Assets/
│       │   ├── fractal.ico
│       │   └── fractal.png
│       ├── Configuration/
│       │   └── AppConfig.cs
│       ├── Core/
│       │   ├── FractalCalculator.cs
│       │   ├── FractalColorizer.cs
│       │   ├── FractalHistory.cs
│       │   ├── FractalLogger.cs
│       │   ├── FractalModels.cs
│       │   └── FractalPresetManager.cs
│       ├── Rendering/
│       │   └── GpuFractalRenderer.cs
│       └── Views/
│           ├── FractalView.axaml / FractalView.axaml.cs
│           └── FractalPanelManager.cs
└── tests/
    └── Fractals.Tests/
        ├── Fractals.Tests.csproj
        ├── AppConfigTests.cs
        ├── FractalCalculatorTests.cs
        ├── FractalColorizerTests.cs
        ├── FractalPresetManagerTests.cs
        └── GpuFractalRendererTests.cs
```

### Optimizations

- **Unsafe code**: direct memory access for fast pixel manipulation.
- **Asynchronous rendering**: the UI stays responsive during computation.
- **Progressive refresh**: updates every few lines for visual feedback.
- **Per-fractal escape algorithms**: specialized loops for each fractal type.
- **SIMD**: `Vector<double>` row kernels for Mandelbrot, Julia, Burning Ship, and Tricorn.
- **Smooth coloring**: logarithmic interpolation for fluid colors.
- **GPU rendering**: ILGPU kernels for CUDA/OpenCL with automatic CPU fallback.
- **Adaptive precision**: FP32 on GPU, FP64 on CPU for deep zooms.

## 🛠️ Building

### Prerequisites

- **.NET 11.0 SDK**: [download](https://dotnet.microsoft.com/download/dotnet/11.0).

### From source

```bash
# Clone the repository
git clone https://github.com/YoannDev90/Fractals.git
cd Fractals

# Restore dependencies
dotnet restore Fractals.sln

# Build
dotnet build Fractals.sln -c Release

# Run
dotnet run --project src/Fractals

# Run tests
dotnet test tests/Fractals.Tests/Fractals.Tests.csproj
```

### GPU rendering (optional)

Rendering can be accelerated by the GPU through **ILGPU** (CUDA or OpenCL). If no compatible GPU or runtime is available, the application automatically falls back to the SIMD CPU path.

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

The **GPU** panel section lets you choose `Auto`, `CPU`, or a specific device; the selection is applied immediately. To keep it for the next launch, use **Save settings** or copy the index/name into `config.toml`. Device indices are the ones shown in the panel and in the `GPU détectés : [0] ... [1] ...` log line.

The **Save settings** button writes the current fractal, position, quality, iterations, and GPU backend/device to `config.toml` for the next launch.

The GPU computes in **FP32**. Below `gpu_min_scale` (the size of one pixel in complex units), the application uses the **FP64** CPU path to avoid precision artifacts. The **Newton** fractal always stays on the CPU.

> Release binaries do not include `config.toml`: the application uses built-in defaults. To customize, place a `config.toml` next to the executable (a template is in `src/Fractals/config.toml`).

> The first GPU render includes kernel compilation by the driver; later renders reuse the compiled kernel.

Diagnostics: `FRACTALS_GPU_FORCE_CPU=1` forces ILGPU's CPU accelerator (useful for testing the kernel without a GPU).

### Publishing for distribution

**Windows (x64):**

```bash
dotnet publish src/Fractals/Fractals.csproj -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishTrimmed=false \
  -p:EnableCompressionInSingleFile=true \
  -p:DebuggerSupport=false \
  -p:DebugType=None \
  -o ./publish/win-x64
```

**Linux (x64):**

```bash
dotnet publish src/Fractals/Fractals.csproj -c Release \
  -r linux-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishTrimmed=false \
  -p:EnableCompressionInSingleFile=true \
  -p:DebuggerSupport=false \
  -p:DebugType=None \
  -o ./publish/linux-x64
```

**macOS Intel (x64):**

```bash
dotnet publish src/Fractals/Fractals.csproj -c Release \
  -r osx-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishTrimmed=false \
  -p:EnableCompressionInSingleFile=true \
  -p:DebuggerSupport=false \
  -p:DebugType=None \
  -o ./publish/osx-x64
```

**macOS Apple Silicon (ARM64):**

```bash
dotnet publish src/Fractals/Fractals.csproj -c Release \
  -r osx-arm64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishTrimmed=false \
  -p:EnableCompressionInSingleFile=true \
  -p:DebuggerSupport=false \
  -p:DebugType=None \
  -o ./publish/osx-arm64
```

Optimized executables are written to `./publish/<platform>/`.

> Binaries are self-contained and single-file. Trimming is disabled because ILGPU compiles its kernels at runtime.

### Continuous integration and releases

- `.github/workflows/ci.yml` builds and tests the project on every push and pull request.
- `.github/workflows/release.yml` publishes Windows, Linux, and macOS binaries (self-contained single-file, untrimmed to preserve ILGPU) when a `v*` or `Fractals-v*` tag is created, then attaches them to the GitHub release.

## 🤝 Contributing

Contributions are welcome! To contribute:

1. **Fork** the project.
2. Create a **branch** for your feature: `git checkout -b feature/AmazingFeature`.
3. **Commit** your changes: `git commit -m 'Add some AmazingFeature'`.
4. **Push** the branch: `git push origin feature/AmazingFeature`.
5. Open a **pull request**.

### Ideas for future work

- [ ] Customizable Julia parameters in the UI.
- [ ] More color schemes.
- [ ] Custom export resolutions.
- [ ] Zoom animations.
- [ ] Save/load favorite positions.
- [ ] Mouse-wheel zoom.
- [ ] Drag-and-drop panning.
- [ ] Arbitrary-precision deep zoom.

## 📄 License

This project is licensed under the MIT License — see the `LICENSE` file for details.

## 🙏 Acknowledgements

- **Avalonia Team** for the cross-platform UI framework.
- **.NET community** for the rich ecosystem.
- **Benoit Mandelbrot** for discovering these beautiful fractals.

---

**Built with ❤️ in C# and Avalonia**

*Explore infinity, one fractal at a time.*
