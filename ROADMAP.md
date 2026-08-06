# ASCII Wallpaper Studio — Roadmap

Original product spec: [`prompt.txt`](./prompt.txt). That spec is intentionally
huge (clean architecture across 7 projects, dozens of effects/color modes,
batch export, plugin system) and says so itself: **build incrementally, one
milestone at a time, each one compiling and running before the next starts.**
This file tracks what's actually been built vs. what's still ahead, so a
fresh session can pick up work without re-deriving the whole history.

Each milestone was designed via `/plan` before implementation — that's the
process to repeat for M7 and beyond, not a one-off.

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

### ✅ Milestone 3 — Cropping & wallpaper presets (done)

- New pipeline stage: crop, right after load and before tonal/sharpen (a
  perf win for Fill/Center/Manual — shrinks the working image before the two
  full-resolution passes). `ICropRectCalculator` (pure math, `Core`) +
  `IImageCropper`/`ImageSharpImageCropper` (`ImageProcessing`), mirroring the
  `IImageResizer` pattern from M1/M2
- `WallpaperResolution` model (`None`/`Custom` sentinels + 7 named presets:
  1920×1080 … 7680×4320, 3440×1440 ultrawide, 5120×1440 super-ultrawide),
  `CropMode` enum (`Fit`/`Fill`/`Stretch`/`Center`/`Manual`), `NormalizedRect`
  for resolution-independent crop selection
- Opt-in via `WallpaperResolution.None` sentinel (not nullable) so
  `PipelineOptions.Default` stays byte-identical when wallpaper mode is off —
  same regression property M2 established, now backed by a checked-in
  golden-master test (`PipelineDefaultRegressionTests`) instead of an ad hoc
  manual check
- Letterboxing/padding to an exact target resolution happens for free inside
  `SkiaAsciiRenderer`: canvas allocated at the target size, natural glyph
  grid centered within it, `canvas.Clear(BackgroundColor)` already filled the
  whole canvas so no new drawing code was needed. Overflow (natural grid
  bigger than target) silently center-crops via Skia's canvas bounds and
  surfaces a status-bar warning
- `IAsciiRenderer.Render`/`IAsciiPipeline.RunAsync` return type changed from
  `byte[]` to `RenderResult(byte[] Png, bool ContentOverflowedTarget)` to
  carry that overflow flag back to the ViewModel
- Interactive Manual crop: `CropOverlay` (`App/Controls`, plain `Control`
  subclass, no `.axaml`) drawn over the Source Image preview, corner-only
  drag handles (aspect always locked in Manual mode, so edge handles would be
  ambiguous about which other edges move), coordinate transforms through
  the `Image` control's `Stretch="Uniform"` letterboxing. Reuses the existing
  200ms debounce (`ScheduleConversion`) verbatim — no new debounce code
- Gotcha/judgment call: `Fill` and `Center` crop modes are mathematically
  identical in this architecture (the renderer always resamples to a
  character grid, so there's no 1:1-pixel "native size" state for Center to
  mean something different) — kept both to match the spec's named modes,
  documented on `CropMode.Center`
- **Not verified**: interactive Manual-crop dragging (corner resize with
  aspect lock, move, window-resize anchoring) was implemented and reasoned
  through carefully but not click-tested — this session had no GUI
  automation for native Avalonia windows (unlike browser-based apps). A
  human should click through Manual mode at least once before trusting it
  blindly. Everything else (Fit/Fill/Stretch/Center, resolution presets,
  Custom width/height, the golden-master regression) is covered by the
  automated test suite (52 tests, all passing)
- **Post-ship fix**: `MainWindowViewModel`'s default `SelectedCropMode` was
  originally `Fit` — letterbox bars appeared whenever a wallpaper
  resolution's aspect ratio didn't match the source image's own (e.g. 4K's
  16:9 against a non-16:9 photo), which real usage found surprising/
  unwanted. Changed the UI default to `Fill` (crop-to-cover, no bars) after
  user feedback; `Fit` is still available in the Crop Mode dropdown for
  anyone who wants the whole image visible with padding instead.
  `PipelineOptions.Default.CropMode` itself is untouched (still `Fit`,
  irrelevant when `TargetResolution` is `None`) — only the ViewModel's
  initial selection changed
- **Post-ship fix (the real fix for the border-appearance bug)**: the
  Fit→Fill default change above did NOT actually solve the reported
  borders — the real root cause was that `SkiaAsciiRenderer` always
  rendered at a hardcoded 14pt font (there is no FontSize UI control
  anywhere in the app) regardless of the requested target resolution, then
  centered that small fixed-size render in the big canvas and padded the
  rest. Confirmed via a real SkiaSharp measurement probe: at the default
  Columns=160, the natural render was only ~1349x815px inside a
  3840x2160 target — about 35% of the width. This affected **every** crop
  mode, not just Fill — none of them ever scaled font size, only content
  *aspect ratio* was ever corrected per mode. Fixed by auto-fitting the
  font size to `TargetWidth` inside `SkiaAsciiRenderer.GetFittedFont`
  (cell width scales exactly linearly with `SKFont` point size for a fixed
  typeface, confirmed empirically, so a single closed-form scale — not an
  iterative search — gets `Columns × fittedCellWidth ≈ TargetWidth`),
  quantized to 0.1pt so the font cache doesn't grow unbounded across
  live-preview slider drags. No new fields needed anywhere —
  `RenderOptions.TargetWidth` and `grid.Columns` already carried everything
  required. Fit mode now shows genuine single-axis letterbox bars (correct
  "contain" semantics) instead of a tiny image floating in background on
  all four sides
- Left `AsciiPipeline`'s `GlyphAspectRatio = 0.55` constant untouched: it's
  a one-size-fits-most approximation shared across 6 fallback font
  families with different true height/width ratios (Menlo's real ratio is
  ~1.933, i.e. ~0.517 would be exact for Menlo specifically), used
  unconditionally including the natural-size path — changing it would
  perturb the golden-master regression hash for no benefit to this bug.
  The ~6% residual this leaves is real but small (a few percent of
  content clipped on one axis for Fill-like modes) and already absorbed by
  the existing overflow-clip/pad-with-background logic; the
  `ContentOverflowedTarget` warning got a `+1px` tolerance so pure
  `Ceiling`-rounding noise doesn't trigger it, but genuine aspect-ratio
  mismatch still correctly does
- Reworked 3 of the existing `SkiaAsciiRendererTests` whose premises no
  longer held once font-fitting always triggers on any `TargetWidth`, and
  added a new red/green-verified regression test
  (`TargetSize_FillEquivalentGrid_ContentReachesBothHorizontalEdges_BugFix`)
  that reproduces the exact reported scenario — confirmed failing against
  the pre-fix renderer before applying the fix, confirmed passing after

### ✅ Milestone 4 — Full RGB color mode (done)

- The spec's `# Color Modes` section lists 13 modes; the app only had flat
  "Monochrome" (one `TextColor` for the whole grid) until now. M4 adds
  **Full RGB**: each glyph is drawn in the color sampled from the source
  image at that grid cell instead of one flat color. Character *selection*
  (which glyph, from the luminance ramp) is unchanged, only the color it's
  drawn in
- New `ColorMode` enum (`Monochrome`/`FullRgb` only — the other 11 spec
  modes, ANSI/Gradient/Palette limited/five named presets/Custom palette,
  are deferred to a future milestone, not designed away). Same
  opt-in-via-default pattern M3 used for `TargetResolution`:
  `PipelineOptions.Default.ColorMode` stays `Monochrome`, so the existing
  golden-master hash needed zero changes
- New `ColorGrid`/`IColorGridSampler`/`ColorGridSampler` (`Core/Coloring`),
  mirroring `AsciiGrid`/`IGrayscaleConverter`/`LuminanceGrayscaleConverter`'s
  shape exactly. Samples from the *post-adjustment, post-resize* image — the
  same one already feeding `IGrayscaleConverter` — so Contrast/Brightness/
  Gamma/Sharpen affect colors too, consistently with the rest of the
  pipeline. This is also the more correct choice, not just the cheaper one:
  `ImageSharpImageResizer`'s default bicubic resampler already area-averages
  each cell's source region, so a direct per-cell sample is already the
  "average color of that block" a colored-ASCII renderer wants, no separate
  averaging pass needed
- Alpha is forced fully opaque (`A = 255`) when sampling, regardless of the
  source's own alpha channel — avoids a surprising partial-transparency
  blending edge case for PNG sources with real alpha; "keep the original
  colors" was read as hue/brightness, not original compositing behavior
- `SkiaAsciiRenderer` mutates its single reused `SKPaint.Color` per glyph
  when `RenderOptions.CellColors` is set, right before `DrawText` inside the
  existing space-skip guard — no new allocations, no behavior change when
  `CellColors` is null (M1–M3 regression preserved)
- UI: Color Mode combobox placed immediately before Text Color in the
  settings panel; Text Color picker hides in Full RGB mode via
  `IsMonochromeMode` (`[NotifyPropertyChangedFor]`, same pattern as M3's
  `IsCustomResolution`). Background Color stays visible in both modes — it's
  still the canvas fill behind/around glyphs and in space cells
- **Not verified**: same limitation as M3's Manual crop — no GUI automation
  for native Avalonia windows in this environment, so the Color Mode
  toggle's actual on-screen appearance (colored glyphs rendering correctly,
  Text Color picker hiding/reappearing) was reasoned through and covered by
  targeted renderer/pipeline tests, but not click-tested. Everything else
  (Monochrome regression, Full RGB color sampling correctness, alpha
  forcing, pipeline wiring) is covered by the automated suite (60 tests, all
  passing)

### ✅ Milestone 5 — More file formats + drag-and-drop (done)

- `ImageSharpImageLoader` needed **zero code changes**: `Image.LoadAsync`'s
  magic-byte auto-detection already covers BMP/GIF/TIFF/WEBP via
  `Configuration.Default`, all bundled in the single already-referenced
  `SixLabors.ImageSharp` package (confirmed by reading the installed
  assembly directly — no new NuGet dependencies). Animated GIF already only
  ever reads frame 0 (`CopyPixelDataTo` on the RootFrame) — confirmed with a
  real two-frame GIF fixture test, not just code-reading
- Closed a real gap: SkiaSharp's `SKCodec` (what Avalonia's `Bitmap` class
  uses for the Source Image preview) supports BMP/GIF/WEBP but not TIFF —
  confirmed via web search — so the pipeline could already process TIFF
  while the preview pane would throw. Fixed with a fallback: try
  `new Bitmap(path)` first (unchanged fast path for the formats that
  already worked), and only on exception decode via the same `IImageLoader`
  the pipeline uses and convert to a `WriteableBitmap`
  (`App/Imaging/DecodedImageBitmapFactory.cs`). The row-copy math is
  factored out from the Avalonia-platform-dependent bitmap construction
  specifically so it's unit-testable without booting a live Avalonia
  `Application` — added a `ProjectReference` from `Tests` to `App` (still
  just a class library assembly underneath its WinExe output; no display
  needed) plus an `InternalsVisibleTo` for the `internal` copy method
- Drag-and-drop onto the Source Image pane, via Avalonia 12.1.1's
  `IDataTransfer`/`DataTransferExtensions.TryGetFiles` API — note this
  supersedes the older `IDataObject`/`DataFormats.Files` surface entirely;
  `DragEventArgs` exposes `DataTransfer`, not `Data` (verified by reflecting
  over the installed `Avalonia.Base.dll` directly after an initial plan
  based on the old API failed to compile — don't trust memory of older
  Avalonia versions for this API, always confirm against the installed
  assembly)
- `PickImageAsync`'s post-selection body extracted into public
  `MainWindowViewModel.LoadImageAsync(string path)`, shared by both the file
  picker and the new drag-and-drop handler in `MainWindow.axaml.cs`
- **Not verified**: same limitation as M3/M4 — no GUI automation for native
  Avalonia windows in this environment, so the TIFF-fallback preview and the
  drag-and-drop interaction itself weren't click-tested. Unlike M3/M4
  though, the substantive logic behind both (multi-format decoding, the
  bitmap row-copy math, first-frame GIF handling) *is* covered by the
  automated suite (66 tests, all passing) — only the last mile of "does it
  look right on screen when you actually drag a file onto the window" is
  manual-only

### ✅ Milestone 6 — Minimal save-to-PNG (done)

- The full "Export" candidate (JPEG/WEBP/SVG/PDF, clipboard, batch) was too
  large a jump from the app's actual baseline — there was no save-to-disk at
  all before this, not even one PNG. M6 ships just that: a "Save Image..."
  button that writes the current render to a PNG file
- Reuses the exact `byte[]` `AsciiPipeline.RunAsync` already produced
  (`RenderResult.Png`, retained in a new `LastRenderedPng` observable field
  set inside `ConvertAsync`) rather than re-encoding through the decoded
  `AsciiPreview` Bitmap — avoids a wasteful decode-then-reencode round trip
- Mirrors the existing `PickImageAsync`/`OpenFilePickerAsync` pattern with
  its save-side counterpart (`SaveFilePickerAsync`/`FilePickerSaveOptions`),
  confirmed against the installed Avalonia 12.1.1 assembly directly rather
  than trusted from memory — a discipline picked up after M5's drag-and-drop
  work found the remembered `IDataObject`/`DataFormats.Files` API had
  actually been replaced by `IDataTransfer` in this version
- Save button auto-disables until a render has actually completed, via
  CommunityToolkit.Mvvm's `[RelayCommand(CanExecute = ...)]` +
  `[NotifyCanExecuteChangedFor]` — Avalonia's `Button` respects a bound
  `ICommand`'s `CanExecute` automatically, no explicit `IsEnabled` binding
  needed
- **Not verified**: same limitation as M3/M4/M5 — no GUI automation for
  native Avalonia windows in this environment, so the actual save dialog
  and resulting file weren't click-tested, only that the app builds and
  starts without binding errors

## Not yet started — M7+ candidates

Pulled straight from `prompt.txt`'s feature list, grouped into plausible
future milestones. **Not scoped in detail yet** — each of these still needs
its own `/plan` pass before implementation, same as M1-M6. Order below is a
rough guess at priority, not a commitment.

- **Avalonia.Headless test infrastructure** (not in the original spec's
  feature list — a testing investment, not a product feature) — would give
  real automated coverage of M3's Manual-crop dragging, M4's Color Mode
  toggle, and M5's TIFF-fallback preview / drag-and-drop, all currently
  flagged "not verified, manual-only" above. Considered and deliberately
  deferred during M5 planning rather than folded in, so it gets designed
  properly on its own rather than bolted onto an unrelated milestone

- **Dithering & mapping quality** — Floyd–Steinberg and ordered dithering;
  histogram equalization; adaptive mapping; character frequency weighting
- **Semantic character mapping** (spec's own suggested differentiator, not
  in the original feature list) — analyze edge direction/texture per block
  and prefer `/ \ | _ #` accordingly, instead of pure luminance. Called out
  in the spec as likely to meaningfully outperform luminance-only mapping at
  low character densities
- **More color modes** — ANSI, gradient, palette-limited, and the named
  presets (Terminal Green, Amber, Blue, Cyberpunk, Matrix), custom palettes
  (Monochrome/Full RGB shipped in M4; `ColorMode` enum has room to grow)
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
  (minimal PNG save shipped in M6; this is the rest: other formats,
  clipboard, and batch)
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
