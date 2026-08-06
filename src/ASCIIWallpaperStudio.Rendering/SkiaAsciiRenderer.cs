using System.Collections.Concurrent;
using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using SkiaSharp;

namespace ASCIIWallpaperStudio.Rendering;

/// <summary>Draws an AsciiGrid to a PNG, one monospace glyph per cell. Font metrics are cached per
/// (family, size) pair so repeated renders (e.g. live preview) don't re-resolve the typeface each time.</summary>
public sealed class SkiaAsciiRenderer : IAsciiRenderer
{
    private static readonly string[] FallbackMonospaceFamilies =
    [
        "Menlo", "Consolas", "Courier New", "DejaVu Sans Mono", "Liberation Mono", "Courier",
    ];

    private const float MinFittedFontSize = 1f;
    private const float MaxFittedFontSize = 2000f;

    private readonly ConcurrentDictionary<(string Family, float Size), CachedFont> _fontCache = new();

    public RenderResult Render(AsciiGrid grid, RenderOptions options)
    {
        // When a target resolution is set, the font is auto-fit so the natural glyph grid actually spans
        // the target width, instead of rendering at a small fixed size and mostly padding around it (the
        // fixed FontSize alone made the natural grid only ~35% of a typical wallpaper resolution's width).
        var cached = options.TargetWidth is int targetWidth && targetWidth > 0 && grid.Columns > 0
            ? GetFittedFont(options.FontFamily, options.FontSize, targetWidth, grid.Columns)
            : _fontCache.GetOrAdd((options.FontFamily, options.FontSize), CreateFont);

        var naturalWidth = (int)Math.Ceiling(grid.Columns * cached.CellWidth);
        var naturalHeight = (int)Math.Ceiling(grid.Rows * cached.CellHeight);

        // Canvas is sized to the requested wallpaper resolution when one is set; the natural glyph grid is
        // then centered within it. Any gap becomes free letterboxing (canvas.Clear already fills the whole
        // canvas); any overflow is silently clipped by Skia's canvas bounds — a symmetric center-crop.
        var canvasWidth = options.TargetWidth ?? naturalWidth;
        var canvasHeight = options.TargetHeight ?? naturalHeight;
        var offsetX = (canvasWidth - naturalWidth) / 2f;
        var offsetY = (canvasHeight - naturalHeight) / 2f;
        // +1px tolerance absorbs Math.Ceiling's inherent sub-pixel rounding noise on the width axis; it
        // does not mask genuine aspect-ratio mismatch (e.g. Fit's intentional letterboxing, or the small
        // GlyphAspectRatio approximation residual), which is real and worth surfacing to the user.
        var contentOverflowedTarget = naturalWidth > canvasWidth + 1 || naturalHeight > canvasHeight + 1;

        var info = new SKImageInfo(Math.Max(1, canvasWidth), Math.Max(1, canvasHeight));
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;

        canvas.Clear(ToSkColor(options.BackgroundColor));

        using var paint = new SKPaint { Color = ToSkColor(options.TextColor), IsAntialias = true };

        for (var row = 0; row < grid.Rows; row++)
        {
            var baselineY = offsetY + row * cached.CellHeight + cached.Ascent;
            for (var col = 0; col < grid.Columns; col++)
            {
                var ch = grid[row, col];
                if (ch == ' ')
                {
                    continue;
                }

                if (options.CellColors is not null)
                {
                    paint.Color = ToSkColor(options.CellColors[row, col]);
                }

                var x = offsetX + col * cached.CellWidth;
                canvas.DrawText(ch.ToString(), x, baselineY, SKTextAlign.Left, cached.Font, paint);
            }
        }

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return new RenderResult(data.ToArray(), contentOverflowedTarget);
    }

    /// <summary>Cell width scales exactly linearly with SKFont point size for a fixed typeface, so a single
    /// closed-form scale from a baseline measurement gets columns * fittedCellWidth ≈ targetWidth without
    /// an iterative search.</summary>
    private CachedFont GetFittedFont(string family, float baselineSize, int targetWidth, int columns)
    {
        var baseline = _fontCache.GetOrAdd((family, baselineSize), CreateFont);
        if (baseline.CellWidth <= 0f)
        {
            return baseline;
        }

        var desiredCellWidth = (float)targetWidth / columns;
        var rawFittedSize = baselineSize * (desiredCellWidth / baseline.CellWidth);

        // Quantized to 0.1pt (visually lossless) so the font cache's key cardinality stays bounded across
        // live-preview slider drags (Columns 40-600, arbitrary Custom target widths).
        var fittedSize = Math.Clamp(MathF.Round(rawFittedSize, 1), MinFittedFontSize, MaxFittedFontSize);

        return _fontCache.GetOrAdd((family, fittedSize), CreateFont);
    }

    private static CachedFont CreateFont((string Family, float Size) key)
    {
        var typeface = ResolveTypeface(key.Family);
        var font = new SKFont(typeface, key.Size) { Edging = SKFontEdging.Antialias };

        font.GetFontMetrics(out var metrics);
        var cellHeight = metrics.Descent - metrics.Ascent;
        var cellWidth = font.MeasureText("M");

        return new CachedFont(font, cellWidth, cellHeight, -metrics.Ascent);
    }

    private static SKTypeface ResolveTypeface(string requestedFamily)
    {
        var typeface = SKFontManager.Default.MatchFamily(requestedFamily);
        if (typeface is not null)
        {
            return typeface;
        }

        foreach (var fallback in FallbackMonospaceFamilies)
        {
            typeface = SKFontManager.Default.MatchFamily(fallback);
            if (typeface is not null)
            {
                return typeface;
            }
        }

        return SKTypeface.Default;
    }

    private static SKColor ToSkColor(RgbaColor color) => new(color.R, color.G, color.B, color.A);

    private sealed record CachedFont(SKFont Font, float CellWidth, float CellHeight, float Ascent);
}
