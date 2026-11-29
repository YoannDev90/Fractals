# Architecture

## Technologies

- **.NET 11.0**: runtime.
- **Avalonia UI 12.2.0**: cross-platform desktop UI.
- **C#** with unsafe code and SIMD intrinsics for performance-critical paths.
- **Skia** (through Avalonia) for graphics and bitmap rendering.
- **Tomlyn** for TOML configuration.
- **ILGPU** for CUDA/OpenCL compute kernels, with an OpenCL 1.2 fallback for rusticl/older drivers.

## Project layout

```
Fractals/
├── Fractals.sln
├── README.md
├── TRANSLATING.md
├── CHANGELOG.md
├── CONTRIBUTING.md
├── CODE_OF_CONDUCT.md
├── SECURITY.md
├── LICENSE
├── global.json
├── .editorconfig
├── .gitattributes
├── .gitignore
├── .github/
│   ├── ISSUE_TEMPLATE/
│   ├── dependabot.yml
│   ├── pull_request_template.md
│   └── workflows/
│       ├── ci.yml
│       └── release.yml
├── docs/
│   ├── ARCHITECTURE.md
│   ├── BUILDING.md
│   ├── USAGE.md
│   └── screenshot.png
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
│       ├── Localization/
│       │   ├── Localization.cs
│       │   └── TranslateExtension.cs
│       ├── Rendering/
│       │   ├── GpuFractalRenderer.cs
│       │   └── OpenCl12Renderer.cs
│       └── Views/
│           ├── FractalView.axaml / FractalView.axaml.cs
│           └── FractalPanelManager.cs
└── tests/
    └── Fractals.Tests/
        ├── Fractals.Tests.csproj
        ├── AppConfigTests.cs
        ├── FractalCalculatorTests.cs
        ├── FractalColorizerTests.cs
        ├── FractalLoggerTests.cs
        ├── FractalPresetManagerTests.cs
        ├── FractalSimdTests.cs
        ├── GpuFractalRendererTests.cs
        ├── LocalizationTests.cs
        └── OpenCl12RendererTests.cs
```

## Optimizations

- **Unsafe code**: direct memory access for fast pixel manipulation.
- **Asynchronous rendering**: the UI stays responsive during computation.
- **Progressive refresh**: 64-256 row bands reduce per-band bitmap locks and UI updates.
- **Per-fractal escape algorithms**: specialized loops for each fractal type.
- **SIMD**: `Vector<double>` row kernels for Mandelbrot, Julia, Burning Ship, Tricorn, and Newton.
- **Smooth coloring**: logarithmic interpolation with a precomputed hue step and no per-pixel square root.
- **Fast pixel copy**: full-width bands use one `Buffer.MemoryCopy` instead of one copy per row.
- **GPU rendering**: ILGPU kernels for CUDA/OpenCL, with a minimal OpenCL 1.2 fallback for devices ILGPU rejects (for example Mesa rusticl) and automatic CPU fallback.
- **GPU selection**: auto mode prefers CUDA, then the device with the most compute units, then memory, so a discrete GPU wins over an iGPU that reports shared memory.
- **Adaptive precision**: FP32 on GPU, FP64 on CPU for deep zooms.
- **Runtime localization**: dictionary-backed `Localization` service with XAML bindings, so language changes refresh the panel without restarting.
