# Changelog

All notable changes to this project are documented here. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project follows [Semantic Versioning](https://semver.org/).

## [Fractals-v9] - 2026-11-29

### Added

- OpenCL 1.2 fallback renderer for devices that ILGPU rejects, such as Mesa Rusticl on AMD GPUs. It renders Mandelbrot, Julia, Burning Ship, and Tricorn through a minimal OpenCL 1.2 kernel.
- `FRACTALS_OPENCL12_ONLY=1` and `FRACTALS_OPENCL12_INCLUDE_CPU=1` test hooks for the OpenCL 1.2 fallback.

### Changed

- GPU auto-selection now prefers CUDA, then the device with the most compute units, then memory. This avoids choosing an iGPU that reports more shared memory than a discrete GPU.
- GPU device descriptions now carry compute-unit counts for diagnostics and selection.

## [Fractals-v8] - 2026-11-29

### Added

- **Copy logs** button in the GPU section, with localized confirmation and failure feedback.
- GPU detection errors are now written to the log to simplify driver troubleshooting.

### Changed

- CPU rendering is faster: smooth coloring no longer takes a square root per pixel and precomputes the hue step, progressive bands are larger (fewer bitmap locks and UI updates), full-width bands use a single memory copy, and Newton now uses the SIMD row kernel.
- `refresh_every_n_lines` now controls bands of 32x its value (clamped to 64-256 rows) instead of 4x (clamped to 8-128).

## [Fractals-v7] - 2026-11-29

### Added

- GPU device selector in the panel (`Auto`, `CPU`, or a specific CUDA/OpenCL device).
- Stable GPU device enumeration with index, backend, name, and memory information.
- `gpu_device` and `gpu_device_name` configuration keys.
- **Save settings** button that persists the current fractal, position, quality, iterations, and GPU backend/device to `config.toml`.
- `default_type` configuration key for the startup fractal.
- English documentation, contribution guide, changelog, security policy, and issue/PR templates.
- Shortened README with detailed guides moved to `docs/`.
- Repository screenshot in `docs/`.
- Runtime UI localization (English/French) with a language selector and `ui_language` configuration key.
- `TRANSLATING.md` guide and localization tests.

### Changed

- Reorganized the repository into `src/Fractals` and `tests/Fractals.Tests`.
- Updated solution, CI, release workflow, and Avalonia resource paths for the new layout.
- Config saves now patch the TOML file in place, preserving comments and unknown keys.
- Source comments are now in English.
- Updated Avalonia to 12.2.0, Tomlyn to 2.11.1, and the xUnit/coverage tooling.
- Removed the `Avalonia.Diagnostics` reference; that package is not published for Avalonia 12.
- Updated PNG export to the Avalonia 12 `PngBitmapEncoderOptions` overload.
- Migrated TOML loading to the Tomlyn 2 `TomlSerializer` API.

## [Fractals-v6] - 2026-11-29

### Changed

- GPU auto-selection now prefers CUDA, then the OpenCL device with the largest memory (dGPU over iGPU).
- GPU smooth coloring precomputes the hue step and avoids `sqrt` in the hot path.
- Release binaries remain untrimmed so ILGPU can compile kernels at runtime.

## [Fractals-v5] - 2026-11-29

### Added

- ILGPU GPU backend with CUDA/OpenCL kernels for Mandelbrot, Julia, Burning Ship, and Tricorn.
- Automatic CPU fallback, deep-zoom FP64 fallback, and `FRACTALS_GPU_FORCE_CPU` test switch.
- GPU configuration (`backend`, `gpu_min_scale`) and OpenCL setup documentation.

### Changed

- Release workflow publishes self-contained single-file binaries for Windows, Linux, and macOS.
- Trimming disabled because ILGPU compiles kernels at runtime.

## [Fractals-v4] - 2026-11-29

### Added

- .NET 11 and Avalonia 11.3.23 migration.
- Cross-platform CI (Ubuntu/Windows) and release workflow for four RIDs.
- xUnit test project and rendering/configuration regression tests.

## Earlier releases

See the [GitHub releases](https://github.com/YoannDev90/Fractals/releases) for `Fractals-v1` through `Fractals-v3`.

[Unreleased]: https://github.com/YoannDev90/Fractals/compare/Fractals-v9...HEAD
[Fractals-v9]: https://github.com/YoannDev90/Fractals/releases/tag/Fractals-v9
[Fractals-v8]: https://github.com/YoannDev90/Fractals/releases/tag/Fractals-v8
[Fractals-v7]: https://github.com/YoannDev90/Fractals/releases/tag/Fractals-v7
[Fractals-v6]: https://github.com/YoannDev90/Fractals/releases/tag/Fractals-v6
[Fractals-v5]: https://github.com/YoannDev90/Fractals/releases/tag/Fractals-v5
[Fractals-v4]: https://github.com/YoannDev90/Fractals/releases/tag/Fractals-v4
