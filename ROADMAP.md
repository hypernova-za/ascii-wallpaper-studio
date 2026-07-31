# ASCII Wallpaper Studio — Roadmap

Original product spec: [`prompt.txt`](./prompt.txt). That spec is intentionally
huge (clean architecture across 7 projects, dozens of effects/color modes,
batch export, plugin system) and says so itself: **build incrementally, one
milestone at a time, each one compiling and running before the next starts.**
This file tracks what's actually been built vs. what's still ahead, so a
fresh session can pick up work without re-deriving the whole history.

Each milestone was designed via `/plan` before implementation — that's the
process to repeat for M3 and beyond, not a one-off.

## Status

### ✅ Milestone 1 — Bootstrap (done)

Library-first pipeline (Core has zero imaging dependency), Avalonia UI is a
thin consumer via DI.

- Projects: `Core`, `ImageProcessing` (ImageSharp), `Rendering` (SkiaSharp),
  `App` (Avalonia + CommunityToolkit.Mvvm + Microsoft.Extensions.Hosting),
  `Tests` (xUnit)
- Pipeline: load PNG/JPEG → resize+grayscale → luminance→ASCII mapping
  (`Classic` charset) → SkiaSharp render to PNG
- Minimal UI: Open Image button, source preview, ASCII preview
- Gotcha discovered: `SixLabors.ImageSharp` 4.x requires a paid commercial
  license key just to build — pinned to the last free-tier release, `3.1.12`

### ✅ Milestone 2 — Adjustments, settings panel, presets, color (done)

- New pipeline stages: Contrast, Brightness, Gamma (combined into one LUT
  pass), Sharpen (`GaussianSharpen`) — run at full resolution, before resize,
  since sharpening an already-downsampled ~160-column grid does almost
  nothing
- Resize extracted into its own `IImageResizer`; `LuminanceGrayscaleConverter`
  moved into `Core` as pure byte-array math (no imaging dependency)
- Live-updating settings panel: Columns/Contrast/Brightness/Gamma/Sharpen
  sliders, debounced (~200ms, cancel-in-flight) so dragging doesn't queue up
  redundant pipeline runs
- Two more character-set presets: `Dense`, `Blocks` (`Classic` from M1)
- Text/background color pickers (`Avalonia.Controls.ColorPicker`)
- Gotcha discovered: `Avalonia.Controls.ColorPicker` isn't auto-styled by
  `<FluentTheme/>` — needs an explicit `StyleInclude` for its Fluent theme
  XAML, added to `App.axaml`
- Verified `PipelineOptions.Default` still produces byte-identical output to
  M1 (regression check)

## Not yet started — M3+ candidates

Pulled straight from `prompt.txt`'s feature list, grouped into plausible
future milestones. **Not scoped in detail yet** — each of these still needs
its own `/plan` pass before implementation, same as M1/M2. Order below is a
rough guess at priority, not a commitment.

- **Cropping & wallpaper presets** — Fit/Fill/Stretch/Manual/Center crop
  modes; the named resolution presets (1920×1080 … 7680×4320, ultrawide
  variants); custom resolution
- **More file formats** — WEBP, BMP, GIF (first frame), TIFF via ImageSharp;
  drag-and-drop
- **Dithering & mapping quality** — Floyd–Steinberg and ordered dithering;
  histogram equalization; adaptive mapping; character frequency weighting
- **Semantic character mapping** (spec's own suggested differentiator, not
  in the original feature list) — analyze edge direction/texture per block
  and prefer `/ \ | _ #` accordingly, instead of pure luminance. Called out
  in the spec as likely to meaningfully outperform luminance-only mapping at
  low character densities
- **More color modes** — ANSI, gradient, palette-limited, and the named
  presets (Terminal Green, Amber, Blue, Cyberpunk, Matrix), custom palettes
- **Backgrounds** — solid/gradient/image/blurred-source/noise/paper/
  glass/transparent
- **Effects** — glow, bloom, CRT, scanlines, vignette, chromatic aberration,
  film grain, pixelation, matrix rain, and the named style presets
  (Terminal/Blueprint/Cyberpunk/Retro/Minimal)
- **Wallpaper composition mode** (spec's own suggested enhancement, not in
  the original feature list) — ASCII art occupying only part of the canvas
  with negative space, gradients, logo, or system info, for a more
  "designed wallpaper" look rather than a full-canvas photo conversion
- **Export** — JPEG/WEBP/SVG/PDF, clipboard, batch export across a folder
- **Profiles** — save/load all settings as JSON
- **Batch processing** — recursive folders, naming templates, overwrite
  protection, progress reporting, cancellation
- **Zoom/pan UI** — mouse wheel zoom, pan, fit-to-screen on both preview
  panes
- **Plugin system interfaces** — extensibility points for renderers,
  filters, character mappers, export formats
- **Rendering polish** — kerning/spacing/margin controls, text glow/drop
  shadow/outline/emboss, subpixel rendering, Ultra Quality mode
- **Test coverage** — spec targets >90% coverage in Core; still well short
  of that since most of Core's surface doesn't exist yet
- **Docs** — README, Mermaid architecture diagram, developer/extension guide
  (spec asks for these; none exist yet beyond this roadmap)

## Explicitly out of scope until picked up above

GPU-accelerated rendering is spec'd as "future interface only" — no
concrete milestone for it yet, just don't design against it being absent.
