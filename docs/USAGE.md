# Usage

The application UI is in French; this guide is in English.

## First launch

1. Start the application. It opens with a Mandelbrot render.
2. Wait for the progressive render to finish.
3. Use `+` and `-` to zoom in and out at the cursor.
4. Press `F1`–`F5` to switch fractals.
5. Press `Q` then `1`–`5` to change quality.
6. Press `I` then `1`–`5` to change the iteration level.

## Exploration

- Place the cursor on an interesting area and press `+` for a precise zoom.
- Use `Z` (undo) and `Y` (redo) to move through the history (up to 50 states).
- Press `C` to pause a long render and `X` to cancel it.
- Press `S` to export the current image as PNG.
- Click **Save settings** in the panel to persist the current fractal, position, quality, iterations, and GPU backend/device to `config.toml`.

## Keyboard shortcuts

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

## Quality presets

The UI labels remain in French.

| Index | UI label | Resolution | Shortcut |
|-------|----------|------------|----------|
| 1 | **Rapide** | 1280 × 720 | Q+1 |
| 2 | **Normal** | Screen resolution | Q+2 |
| 3 | **Haute** | 2560 × 1440 | Q+3 |
| 4 | **Ultra** | 3840 × 2160 (4K) | Q+4 |
| 5 | **Extrême** | 7680 × 4320 (8K) | Q+5 |

## Iteration levels

| Index | UI label | Iterations | Shortcut | Approx. time at 1080p |
|-------|----------|------------|----------|------------------------|
| 1 | **Très rapide** | 100 | I+1 | ~0.5 s |
| 2 | **Rapide** | 300 | I+2 | ~1.5 s |
| 3 | **Normal** | 500 | I+3 | ~2.5 s |
| 4 | **Détaillé** | 1000 | I+4 | ~5 s |
| 5 | **Très détaillé** | 2000 | I+5 | ~10 s |

Times are approximate and depend on your CPU/GPU.

## Available fractals

| Key | Fractal | Description |
|-----|---------|-------------|
| **F1** | Mandelbrot | Classic fractal, centered on (-0.5, 0). |
| **F2** | Julia Set | Julia set with `c = -0.7 + 0.27015i`. |
| **F3** | Burning Ship | Variant applying `abs()` to the coordinates. |
| **F4** | Tricorn | Mandelbrot with complex conjugation. |
| **F5** | Newton Fractal | Based on `z³ - 1 = 0` with Newton's method. |
