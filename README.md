# ASCII Wallpaper Studio

A desktop app that converts photographs and artwork into high-resolution ASCII
art wallpapers. Unlike a terminal ASCII converter, the output is a
professionally rendered PNG — every character drawn with a high-quality
monospaced font, at whatever resolution you're targeting (up to 8K).

Built as a **library-first pipeline**: the conversion engine (`Core`) has zero
dependency on any imaging library, so the Avalonia desktop UI is just one thin
consumer sitting on top of it.

## Features

- Load PNG/JPEG/BMP/GIF/TIFF/WEBP (drag-and-drop or file picker)
- Live-updating pipeline: Columns, Contrast, Brightness, Gamma, Sharpen —
  debounced so dragging a slider doesn't queue up redundant renders
- Three character-set presets: Classic, Dense, Blocks
- Color modes: Monochrome (flat text color) and Full RGB (per-glyph sampled
  from the source image)
- Cropping: Fit / Fill / Stretch / Center / Manual (interactive drag handles),
  plus wallpaper resolution presets (1080p through 8K, ultrawide, super-ultrawide)
- Save the rendered wallpaper to PNG

See [`ROADMAP.md`](./ROADMAP.md) for what's shipped per milestone and what's
still ahead (dithering, more color modes, effects/backgrounds, export formats,
batch processing, profiles, and more).

## Architecture

Clean Architecture across four projects plus tests:

| Project | Responsibility |
|---|---|
| `ASCIIWallpaperStudio.Core` | Pure pipeline logic: cropping math, grayscale conversion, tonal adjustments (contrast/brightness/gamma), luminance→ASCII mapping, color sampling. No imaging library dependency. |
| `ASCIIWallpaperStudio.ImageProcessing` | ImageSharp-backed implementations of `Core`'s interfaces: image loading, resizing, cropping, sharpening. |
| `ASCIIWallpaperStudio.Rendering` | SkiaSharp-backed renderer: draws the ASCII grid to a PNG with a monospaced font, auto-fitted to the target resolution. |
| `ASCIIWallpaperStudio.App` | Avalonia UI (MVVM via CommunityToolkit.Mvvm), wired together via `Microsoft.Extensions.Hosting` DI. |
| `ASCIIWallpaperStudio.Tests` | xUnit test suite covering `Core`, `ImageProcessing`, and `Rendering`. |

The pipeline flow: **load → crop → tonal adjustments (contrast/brightness/gamma) →
sharpen → resize → grayscale/color sample → ASCII mapping → render to PNG**.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Getting started

```bash
# Restore & build
dotnet build

# Run the app
dotnet run --project src/ASCIIWallpaperStudio.App

# Run the test suite
dotnet test
```

## Tech stack

.NET 10 · C# · Avalonia UI · SkiaSharp · SixLabors.ImageSharp ·
CommunityToolkit.Mvvm · Microsoft.Extensions.Hosting · xUnit

## Notes

- `SixLabors.ImageSharp` is pinned to `3.1.12` — the last version before it
  moved to a paid commercial license.
- Interactive/manual UI flows (Manual crop dragging, Color Mode toggle,
  drag-and-drop, Save dialog) are covered by the automated suite where the
  underlying logic is concerned, but haven't been click-tested end-to-end in
  this environment — see `ROADMAP.md` for specifics per milestone.
