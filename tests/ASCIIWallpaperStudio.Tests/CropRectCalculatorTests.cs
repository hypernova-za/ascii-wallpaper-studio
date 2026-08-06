using ASCIIWallpaperStudio.Core.Cropping;
using ASCIIWallpaperStudio.Core.Models;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class CropRectCalculatorTests
{
    private readonly CropRectCalculator _calculator = new();

    [Fact]
    public void Fit_ReturnsNoCrop()
    {
        var result = _calculator.Compute(1000, 500, 1920, 1080, CropMode.Fit, NormalizedRect.FullFrame);

        Assert.Null(result);
    }

    [Fact]
    public void Stretch_ReturnsNoCrop()
    {
        var result = _calculator.Compute(1000, 500, 1920, 1080, CropMode.Stretch, NormalizedRect.FullFrame);

        Assert.Null(result);
    }

    [Theory]
    [InlineData(CropMode.Fill)]
    [InlineData(CropMode.Center)]
    public void FillAndCenter_ProduceIdenticalCenteredCrop_WhenSourceWiderThanTarget(CropMode mode)
    {
        // 2000x1000 source (2:1) cropped to a 16:9 target -> keep full height, crop the sides.
        var result = _calculator.Compute(2000, 1000, 1920, 1080, mode, NormalizedRect.FullFrame);

        Assert.NotNull(result);
        var rect = result!.Value;
        Assert.Equal(1000, rect.Height);
        Assert.Equal(0, rect.Y);
        var expectedWidth = (int)Math.Round(1000 * (1920.0 / 1080.0));
        Assert.Equal(expectedWidth, rect.Width);
        Assert.Equal((2000 - expectedWidth) / 2, rect.X);
    }

    [Fact]
    public void Fill_ProducesCenteredCrop_WhenSourceTallerThanTarget()
    {
        // 1000x2000 source (1:2) cropped to a 16:9 target -> keep full width, crop top/bottom.
        var result = _calculator.Compute(1000, 2000, 1920, 1080, CropMode.Fill, NormalizedRect.FullFrame);

        Assert.NotNull(result);
        var rect = result!.Value;
        Assert.Equal(1000, rect.Width);
        Assert.Equal(0, rect.X);
        var expectedHeight = (int)Math.Round(1000 / (1920.0 / 1080.0));
        Assert.Equal(expectedHeight, rect.Height);
        Assert.Equal((2000 - expectedHeight) / 2, rect.Y);
    }

    [Theory]
    [InlineData(100, 100, 1920, 1080)]
    [InlineData(50, 50, 3440, 1440)]
    [InlineData(10, 500, 1920, 1080)]
    public void Fill_NeverUpscales_CropStaysWithinSourceBounds(int sourceWidth, int sourceHeight, int targetWidth, int targetHeight)
    {
        var result = _calculator.Compute(sourceWidth, sourceHeight, targetWidth, targetHeight, CropMode.Fill, NormalizedRect.FullFrame);

        Assert.NotNull(result);
        var rect = result!.Value;
        Assert.InRange(rect.Width, 1, sourceWidth);
        Assert.InRange(rect.Height, 1, sourceHeight);
        Assert.True(rect.X >= 0 && rect.X + rect.Width <= sourceWidth);
        Assert.True(rect.Y >= 0 && rect.Y + rect.Height <= sourceHeight);
    }

    [Fact]
    public void Manual_ConvertsNormalizedRectToPixelSpace()
    {
        var manualRect = new NormalizedRect(0.25, 0.5, 0.5, 0.25);

        var result = _calculator.Compute(1000, 800, 1920, 1080, CropMode.Manual, manualRect);

        Assert.NotNull(result);
        var rect = result!.Value;
        Assert.Equal(250, rect.X);
        Assert.Equal(400, rect.Y);
        Assert.Equal(500, rect.Width);
        Assert.Equal(200, rect.Height);
    }

    [Fact]
    public void Manual_ClampsOutOfBoundsRectToSourceBounds()
    {
        var manualRect = new NormalizedRect(-0.5, -0.5, 2.0, 2.0);

        var result = _calculator.Compute(1000, 800, 1920, 1080, CropMode.Manual, manualRect);

        Assert.NotNull(result);
        var rect = result!.Value;
        Assert.Equal(0, rect.X);
        Assert.Equal(0, rect.Y);
        Assert.Equal(1000, rect.Width);
        Assert.Equal(800, rect.Height);
    }

    [Fact]
    public void Manual_ClampsRectThatOverflowsPastSourceEdge()
    {
        var manualRect = new NormalizedRect(0.9, 0.9, 0.5, 0.5);

        var result = _calculator.Compute(1000, 800, 1920, 1080, CropMode.Manual, manualRect);

        Assert.NotNull(result);
        var rect = result!.Value;
        Assert.True(rect.X + rect.Width <= 1000);
        Assert.True(rect.Y + rect.Height <= 800);
    }

    [Fact]
    public void Fill_HandlesExtremeAspectRatio()
    {
        var result = _calculator.Compute(1000, 1000, 5120, 1440, CropMode.Fill, NormalizedRect.FullFrame);

        Assert.NotNull(result);
        var rect = result!.Value;
        Assert.InRange(rect.Width, 1, 1000);
        Assert.InRange(rect.Height, 1, 1000);
    }

    [Fact]
    public void Fill_HandlesOnePixelSource()
    {
        var result = _calculator.Compute(1, 1, 1920, 1080, CropMode.Fill, NormalizedRect.FullFrame);

        Assert.NotNull(result);
        var rect = result!.Value;
        Assert.Equal(1, rect.Width);
        Assert.Equal(1, rect.Height);
        Assert.Equal(0, rect.X);
        Assert.Equal(0, rect.Y);
    }
}
