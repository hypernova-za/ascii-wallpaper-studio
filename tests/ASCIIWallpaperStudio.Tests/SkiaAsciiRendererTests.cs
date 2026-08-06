using ASCIIWallpaperStudio.Core.Models;
using ASCIIWallpaperStudio.Rendering;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SkiaSharp;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class SkiaAsciiRendererTests
{
    private readonly SkiaAsciiRenderer _renderer = new();

    [Fact]
    public void TargetSize_Set_OutputDimensionsMatchTargetExactly()
    {
        var grid = SolidGrid(columns: 10, rows: 5, ch: 'X');
        var options = new RenderOptions("Menlo", 14f, RgbaColor.White, RgbaColor.Black, TargetWidth: 400, TargetHeight: 300);

        var result = _renderer.Render(grid, options);

        using var image = Image.Load<Rgba32>(result.Png);
        Assert.Equal(400, image.Width);
        Assert.Equal(300, image.Height);
    }

    [Fact]
    public void TargetSize_Null_MatchesNaturalGlyphGridFormula_RegressionLock()
    {
        var grid = SolidGrid(columns: 10, rows: 5, ch: 'X');
        var options = new RenderOptions("Menlo", 14f, RgbaColor.White, RgbaColor.Black);

        var result = _renderer.Render(grid, options);
        var repeat = _renderer.Render(grid, options); // determinism check

        using var image = Image.Load<Rgba32>(result.Png);
        var (cellWidth, cellHeight) = MeasureFont("Menlo", 14f);
        Assert.Equal((int)Math.Ceiling(10 * cellWidth), image.Width);
        Assert.Equal((int)Math.Ceiling(5 * cellHeight), image.Height);
        Assert.False(result.ContentOverflowedTarget);

        // TargetWidth == null must always take the untouched baseline-font path (font auto-fitting only
        // triggers when TargetWidth is set) and must remain fully deterministic across repeated calls --
        // this is the regression lock: the null-target path is unchanged by the font auto-fit sizing logic.
        Assert.Equal(result.Png, repeat.Png);
    }

    [Fact]
    public void TargetSize_TallGridAgainstSquareTarget_OverflowsHeightWithoutThrowing()
    {
        // Post-fix, width is always auto-fit to TargetWidth, so the only way to still force
        // ContentOverflowedTarget is a genuine vertical aspect mismatch: a grid far taller (rows/columns)
        // than the target is tall (targetHeight/targetWidth). Any real monospace font has
        // cellHeight > cellWidth, so rows=30 against only 10 columns, fit into a square 200x200 target,
        // overflows vertically with a large safety margin regardless of which font resolves.
        var grid = SolidGrid(columns: 10, rows: 30, ch: 'X');
        var options = new RenderOptions("Menlo", 14f, RgbaColor.White, RgbaColor.Black, TargetWidth: 200, TargetHeight: 200);

        var result = _renderer.Render(grid, options);

        using var image = Image.Load<Rgba32>(result.Png);
        Assert.Equal(200, image.Width);
        Assert.Equal(200, image.Height);
        Assert.True(result.ContentOverflowedTarget);
    }

    [Fact]
    public void TargetSize_ShortWideGridAgainstTallerTarget_PadsTopAndBottomWithBackgroundColor()
    {
        // Post-fix, width is auto-fit to TargetWidth, so horizontal padding mostly disappears by design
        // (that's the bug fix). To still exercise genuine background padding, mismatch the vertical aspect
        // instead: a short/wide grid against a target proportionally taller than the fitted content needs
        // leaves real top/bottom letterbox bands, with a large safety margin (any real monospace font's
        // height/width ratio is well under the threshold that would erase the band here).
        var grid = SolidGrid(columns: 40, rows: 2, ch: 'X');
        var background = new RgbaColor(10, 20, 30);
        var options = new RenderOptions("Menlo", 14f, RgbaColor.White, background, TargetWidth: 2000, TargetHeight: 1000);

        var result = _renderer.Render(grid, options);

        using var image = Image.Load<Rgba32>(result.Png);
        // Horizontally centered (not a corner) and well inside the vertical gap, so this can't accidentally
        // land on anti-aliased glyph ink even for an unusually tall fallback font.
        var topBand = image[image.Width / 2, 50];
        var bottomBand = image[image.Width / 2, image.Height - 50];
        Assert.Equal(background.R, topBand.R);
        Assert.Equal(background.G, topBand.G);
        Assert.Equal(background.B, topBand.B);
        Assert.Equal(background.R, bottomBand.R);
        Assert.Equal(background.G, bottomBand.G);
        Assert.Equal(background.B, bottomBand.B);
    }

    [Fact]
    public void CellColors_Set_EachGlyphUsesItsOwnCellColor()
    {
        var grid = new AsciiGrid(2, 1);
        grid[0, 0] = '█';
        grid[0, 1] = '█';

        var colorA = new RgbaColor(200, 30, 30);
        var colorB = new RgbaColor(30, 30, 200);
        var colors = new ColorGrid(2, 1);
        colors[0, 0] = colorA;
        colors[0, 1] = colorB;

        var options = new RenderOptions("Menlo", 24f, RgbaColor.White, RgbaColor.Black, CellColors: colors);

        var result = _renderer.Render(grid, options);

        using var image = Image.Load<Rgba32>(result.Png);
        var cellWidth = image.Width / 2;
        var sampleY = image.Height / 2;
        var pixelA = image[cellWidth / 2, sampleY];
        var pixelB = image[cellWidth + cellWidth / 2, sampleY];

        Assert.Equal(colorA.R, pixelA.R);
        Assert.Equal(colorA.G, pixelA.G);
        Assert.Equal(colorA.B, pixelA.B);
        Assert.Equal(colorB.R, pixelB.R);
        Assert.Equal(colorB.G, pixelB.G);
        Assert.Equal(colorB.B, pixelB.B);
    }

    [Fact]
    public void CellColors_Null_AllGlyphsUseFlatTextColor_RegressionLock()
    {
        var grid = new AsciiGrid(2, 1);
        grid[0, 0] = '█';
        grid[0, 1] = '█';

        var textColor = new RgbaColor(200, 30, 30);
        var options = new RenderOptions("Menlo", 24f, textColor, RgbaColor.Black); // CellColors defaults to null

        var result = _renderer.Render(grid, options);

        using var image = Image.Load<Rgba32>(result.Png);
        var cellWidth = image.Width / 2;
        var sampleY = image.Height / 2;
        var pixelLeft = image[cellWidth / 2, sampleY];
        var pixelRight = image[cellWidth + cellWidth / 2, sampleY];

        Assert.Equal(textColor.R, pixelLeft.R);
        Assert.Equal(textColor.G, pixelLeft.G);
        Assert.Equal(textColor.B, pixelLeft.B);
        Assert.Equal(textColor.R, pixelRight.R);
        Assert.Equal(textColor.G, pixelRight.G);
        Assert.Equal(textColor.B, pixelRight.B);
    }

    [Fact]
    public void TargetSize_FillEquivalentGrid_ContentReachesBothHorizontalEdges_BugFix()
    {
        // Reproduces the reported bug exactly: default Columns (160), the hardcoded FontSize (14pt -- there
        // is no FontSize UI control), a Fill-mode-equivalent grid (content aspect already matches the
        // target's, as AsciiPipeline.ComputeRows(0.5625, 160) with GlyphAspectRatio=0.55 gives rows=50),
        // against a real 4K target. Pre-fix, the natural (unfitted 14pt) render is only ~1349px wide inside
        // a 3840px canvas -- centered, leaving an ~1245px empty band on each side, far outside the 192px
        // (5%-of-width) edge band checked below. Post-fix, width is auto-fit to the target, so glyph ink
        // should reach into the first and last 5% of the canvas width.
        const int columns = 160;
        const int rows = 50;
        const int targetWidth = 3840;
        const int targetHeight = 2160;
        var grid = SolidGrid(columns, rows, 'X');
        var options = new RenderOptions("Menlo", 14f, RgbaColor.White, RgbaColor.Black, targetWidth, targetHeight);

        var result = _renderer.Render(grid, options);

        using var image = Image.Load<Rgba32>(result.Png);
        var edgeBandWidth = image.Width / 20; // 5%

        Assert.True(
            ColumnBandContainsTextColor(image, xStart: 0, xEnd: edgeBandWidth),
            "expected glyph ink within the first 5% of canvas width -- content should reach the left edge");
        Assert.True(
            ColumnBandContainsTextColor(image, xStart: image.Width - edgeBandWidth, xEnd: image.Width),
            "expected glyph ink within the last 5% of canvas width -- content should reach the right edge");
    }

    private static bool ColumnBandContainsTextColor(Image<Rgba32> image, int xStart, int xEnd)
    {
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = xStart; x < xEnd; x++)
            {
                var pixel = image[x, y];
                if (pixel.R > 200 && pixel.G > 200 && pixel.B > 200)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static (float CellWidth, float CellHeight) MeasureFont(string family, float size)
    {
        var typeface = SKFontManager.Default.MatchFamily(family) ?? SKTypeface.Default;
        using var font = new SKFont(typeface, size);
        font.GetFontMetrics(out var metrics);
        return (font.MeasureText("M"), metrics.Descent - metrics.Ascent);
    }

    private static AsciiGrid SolidGrid(int columns, int rows, char ch)
    {
        var grid = new AsciiGrid(columns, rows);
        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < columns; col++)
            {
                grid[row, col] = ch;
            }
        }

        return grid;
    }
}
