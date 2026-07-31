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

    private readonly ConcurrentDictionary<(string Family, float Size), CachedFont> _fontCache = new();

    public byte[] Render(AsciiGrid grid, RenderOptions options)
    {
        var cached = _fontCache.GetOrAdd((options.FontFamily, options.FontSize), CreateFont);

        var width = (int)Math.Ceiling(grid.Columns * cached.CellWidth);
        var height = (int)Math.Ceiling(grid.Rows * cached.CellHeight);

        var info = new SKImageInfo(Math.Max(1, width), Math.Max(1, height));
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;

        canvas.Clear(ToSkColor(options.BackgroundColor));

        using var paint = new SKPaint { Color = ToSkColor(options.TextColor), IsAntialias = true };

        for (var row = 0; row < grid.Rows; row++)
        {
            var baselineY = row * cached.CellHeight + cached.Ascent;
            for (var col = 0; col < grid.Columns; col++)
            {
                var ch = grid[row, col];
                if (ch == ' ')
                {
                    continue;
                }

                var x = col * cached.CellWidth;
                canvas.DrawText(ch.ToString(), x, baselineY, SKTextAlign.Left, cached.Font, paint);
            }
        }

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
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
