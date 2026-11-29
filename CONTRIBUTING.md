# Contributing to Fractals

Thanks for your interest in improving Fractals! This guide covers the local workflow, project layout, and the checks expected before opening a pull request.

## Prerequisites

- **.NET 11 SDK** (`dotnet --version` should report `11.0.x`).
- Optional: an OpenCL or CUDA runtime for GPU testing.
- Linux GPU testing also needs the ICD loader and the unversioned `libOpenCL.so` symlink (see [Building and GPU setup](docs/BUILDING.md#gpu-rendering-optional)).

## Build and test

```bash
dotnet restore Fractals.sln
dotnet build Fractals.sln -c Release
dotnet test tests/Fractals.Tests/Fractals.Tests.csproj -c Release
```

Run the application:

```bash
dotnet run --project src/Fractals
```

The headless smoke test used in CI-like environments is:

```bash
xvfb-run -a -s "-screen 0 1920x1080x24" \
  dotnet src/Fractals/bin/Release/net11.0/Fractals.dll
```

## Project layout

- `src/Fractals` — Avalonia application.
  - `Configuration/` — TOML configuration and persistence.
  - `Core/` — fractal math, colorization, history, logging, models, presets.
  - `Rendering/` — ILGPU GPU renderer.
  - `Views/` — main view and panel manager.
  - `Assets/` — icon and logo resources.
- `tests/Fractals.Tests` — xUnit tests.
- `docs/` — build/GPU, usage, and architecture guides.
- `Fractals.sln` — solution at the repository root.

## Code style

- Follow the existing C# style (4-space indentation, block namespaces, `_camelCase` fields).
- UI strings are localized through `Localization.Get`/`Localization.Format` in code and `{loc:Translate Key}` in XAML. Source comments and repository documentation are in **English**.
- Keep hot rendering paths allocation-free where practical.
- Prefer small, focused changes over large rewrites.
- Add or update tests for behavior changes, especially config parsing, GPU fallback, and rendering correctness.

## GPU testing

- `FRACTALS_GPU_FORCE_CPU=1` forces ILGPU's CPU accelerator, so GPU tests can run without a physical GPU.
- To test the real OpenCL path, install an OpenCL runtime and verify devices with `clinfo -l`.
- On Linux, ILGPU needs `libOpenCL.so`; install `ocl-icd-opencl-dev` (Debian/Ubuntu) or the equivalent package for your distribution.
- The GPU is used in FP32; deep zooms and the Newton fractal intentionally stay on the CPU FP64 path.

## Pull requests

1. Fork the repository and create a feature branch.
2. Keep commits focused and use clear messages (for example `feat(gpu): ...`, `fix(view): ...`, `docs: ...`).
3. Run the Release build and the full test suite before pushing.
4. Describe the change, the motivation, and the tests performed in the pull request.
5. Do not include generated binaries, local logs, or secrets.

## Reporting bugs

Use the GitHub issue templates and include:

- operating system and architecture;
- .NET version (`dotnet --version`);
- whether the GPU path was used and the device name;
- steps to reproduce;
- relevant log lines from `~/.local/share/Fractals/` or `%LOCALAPPDATA%\Fractals\`.

For security issues, follow [SECURITY.md](SECURITY.md) instead of opening a public issue.
