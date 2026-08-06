using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using ASCIIWallpaperStudio.Core.Pipeline;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

/// <summary>Whole-pipeline wiring tests using hand-written fakes (no mocking library in this project).
/// Per-stage unit tests cover each service's own logic; these cover the cross-cutting branching in
/// AsciiPipeline.RunAsync itself: whether cropping happens at all, and which aspect ratio drives rows.</summary>
public class AsciiPipelineTests
{
    // Mirrors AsciiPipeline's private GlyphAspectRatio constant; duplicated here because it's an
    // implementation detail of the formula under test, not part of the public contract.
    private const double GlyphAspectRatio = 0.55;

    [Fact]
    public async Task NoTargetResolution_SkipsCropAndUsesSourceAspectRatio()
    {
        var callOrder = new List<string>();
        var loader = new FakeImageLoader(SolidColor(200, 100), callOrder);
        var cropCalculator = new FakeCropRectCalculator(null, callOrder);
        var cropper = new FakeImageCropper(callOrder);
        var (tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer) = FakeStages.Create(callOrder);
        var pipeline = new AsciiPipeline(loader, cropCalculator, cropper, tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer);

        var options = PipelineOptions.Default with { Columns = 100 };
        await pipeline.RunAsync("irrelevant.png", options);

        Assert.False(cropCalculator.WasCalled);
        Assert.False(cropper.WasCalled);
        Assert.Equal(100, resizer.LastTargetWidth);
        Assert.Equal(ExpectedRows(100, 100.0 / 200.0), resizer.LastTargetHeight);
        Assert.Null(renderer.LastOptions!.TargetWidth);
        Assert.Null(renderer.LastOptions!.TargetHeight);
        Assert.Equal(["load", "tonal", "sharpen", "resize", "grayscale", "map", "render"], callOrder);
    }

    [Fact]
    public async Task Fit_KeepsFullImageAndUsesSourceAspectRatioForRows()
    {
        var callOrder = new List<string>();
        var loader = new FakeImageLoader(SolidColor(200, 100), callOrder);
        var cropCalculator = new FakeCropRectCalculator(null, callOrder); // real CropRectCalculator also returns null for Fit
        var cropper = new FakeImageCropper(callOrder);
        var (tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer) = FakeStages.Create(callOrder);
        var pipeline = new AsciiPipeline(loader, cropCalculator, cropper, tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer);

        var options = PipelineOptions.Default with
        {
            Columns = 100,
            CropMode = CropMode.Fit,
            TargetResolution = WallpaperResolution.FullHd,
        };
        await pipeline.RunAsync("irrelevant.png", options);

        Assert.True(cropCalculator.WasCalled);
        Assert.False(cropper.WasCalled);
        Assert.Equal(200, cropCalculator.LastSourceWidth);
        Assert.Equal(100, cropCalculator.LastSourceHeight);
        Assert.Equal(1920, cropCalculator.LastTargetWidth);
        Assert.Equal(1080, cropCalculator.LastTargetHeight);
        // Source aspect (100/200), not the target's (1080/1920) -- Fit lets content aspect differ from target so it can letterbox.
        Assert.Equal(ExpectedRows(100, 100.0 / 200.0), resizer.LastTargetHeight);
        Assert.Equal(1920, renderer.LastOptions!.TargetWidth);
        Assert.Equal(1080, renderer.LastOptions!.TargetHeight);
    }

    [Fact]
    public async Task FillOrManual_CropsBeforeTonalAdjustAndUsesCroppedImageAspectRatio()
    {
        var callOrder = new List<string>();
        var loader = new FakeImageLoader(SolidColor(200, 100), callOrder);
        var croppedRect = new CropRect(10, 5, 160, 90); // aspect 160/90, deliberately different from the 200/100 source
        var cropCalculator = new FakeCropRectCalculator(croppedRect, callOrder);
        var cropper = new FakeImageCropper(callOrder);
        var (tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer) = FakeStages.Create(callOrder);
        var pipeline = new AsciiPipeline(loader, cropCalculator, cropper, tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer);

        var options = PipelineOptions.Default with
        {
            Columns = 100,
            CropMode = CropMode.Fill,
            TargetResolution = WallpaperResolution.FullHd,
        };
        await pipeline.RunAsync("irrelevant.png", options);

        Assert.True(cropper.WasCalled);
        Assert.Equal(croppedRect, cropper.LastRect);
        Assert.Equal(["load", "cropCalc", "crop", "tonal", "sharpen", "resize", "grayscale", "map", "render"], callOrder);
        // Rows must be derived from the *cropped* image's aspect ratio (90/160), not the original source's (100/200).
        Assert.Equal(ExpectedRows(100, 90.0 / 160.0), resizer.LastTargetHeight);
        Assert.Equal(160, tonal.LastImageWidth);
        Assert.Equal(90, tonal.LastImageHeight);
    }

    [Fact]
    public async Task Stretch_UsesTargetAspectRatioRegardlessOfImageAspect()
    {
        var callOrder = new List<string>();
        var loader = new FakeImageLoader(SolidColor(200, 100), callOrder); // 2:1 source
        var cropCalculator = new FakeCropRectCalculator(null, callOrder); // real CropRectCalculator also returns null for Stretch
        var cropper = new FakeImageCropper(callOrder);
        var (tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer) = FakeStages.Create(callOrder);
        var pipeline = new AsciiPipeline(loader, cropCalculator, cropper, tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer);

        var options = PipelineOptions.Default with
        {
            Columns = 100,
            CropMode = CropMode.Stretch,
            TargetResolution = WallpaperResolution.SuperUltrawide, // 5120x1440, a very different aspect ratio (~3.56:1) from the 2:1 source
        };
        await pipeline.RunAsync("irrelevant.png", options);

        Assert.False(cropper.WasCalled);
        Assert.Equal(ExpectedRows(100, 1440.0 / 5120.0), resizer.LastTargetHeight);
        Assert.NotEqual(ExpectedRows(100, 100.0 / 200.0), resizer.LastTargetHeight);
    }

    [Fact]
    public async Task FullRgb_SamplesColorAndFlowsIntoRenderOptions()
    {
        var callOrder = new List<string>();
        var loader = new FakeImageLoader(SolidColor(200, 100), callOrder);
        var cropCalculator = new FakeCropRectCalculator(null, callOrder);
        var cropper = new FakeImageCropper(callOrder);
        var (tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer) = FakeStages.Create(callOrder);
        var pipeline = new AsciiPipeline(loader, cropCalculator, cropper, tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer);

        var options = PipelineOptions.Default with { Columns = 100, ColorMode = ColorMode.FullRgb };
        await pipeline.RunAsync("irrelevant.png", options);

        Assert.True(colorSampler.WasCalled);
        Assert.Same(colorSampler.Result, renderer.LastOptions!.CellColors);
        Assert.Equal(["load", "tonal", "sharpen", "resize", "grayscale", "colorSample", "map", "render"], callOrder);
    }

    [Fact]
    public async Task Monochrome_SkipsColorSamplingAndLeavesCellColorsNull()
    {
        var callOrder = new List<string>();
        var loader = new FakeImageLoader(SolidColor(200, 100), callOrder);
        var cropCalculator = new FakeCropRectCalculator(null, callOrder);
        var cropper = new FakeImageCropper(callOrder);
        var (tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer) = FakeStages.Create(callOrder);
        var pipeline = new AsciiPipeline(loader, cropCalculator, cropper, tonal, sharpener, resizer, grayscale, colorSampler, mapper, renderer);

        var options = PipelineOptions.Default with { Columns = 100 }; // ColorMode.Monochrome is the default
        await pipeline.RunAsync("irrelevant.png", options);

        Assert.False(colorSampler.WasCalled);
        Assert.Null(renderer.LastOptions!.CellColors);
    }

    private static int ExpectedRows(int columns, double aspectRatio) =>
        Math.Max(1, (int)Math.Round(columns * aspectRatio * GlyphAspectRatio));

    private static DecodedImage SolidColor(int width, int height)
    {
        var rgba = new byte[width * height * 4];
        for (var i = 0; i < rgba.Length; i += 4)
        {
            rgba[i + 3] = 255;
        }

        return new DecodedImage(width, height, rgba);
    }

    private sealed class FakeImageLoader(DecodedImage image, List<string> callOrder) : IImageLoader
    {
        public Task<DecodedImage> LoadAsync(string path, CancellationToken cancellationToken = default)
        {
            callOrder.Add("load");
            return Task.FromResult(image);
        }
    }

    private sealed class FakeCropRectCalculator(CropRect? result, List<string> callOrder) : ICropRectCalculator
    {
        public bool WasCalled { get; private set; }
        public int LastSourceWidth { get; private set; }
        public int LastSourceHeight { get; private set; }
        public int LastTargetWidth { get; private set; }
        public int LastTargetHeight { get; private set; }

        public CropRect? Compute(int sourceWidth, int sourceHeight, int targetWidth, int targetHeight, CropMode cropMode, NormalizedRect manualRect)
        {
            WasCalled = true;
            LastSourceWidth = sourceWidth;
            LastSourceHeight = sourceHeight;
            LastTargetWidth = targetWidth;
            LastTargetHeight = targetHeight;
            callOrder.Add("cropCalc");
            return result;
        }
    }

    private sealed class FakeImageCropper(List<string> callOrder) : IImageCropper
    {
        public bool WasCalled { get; private set; }
        public CropRect LastRect { get; private set; }

        public DecodedImage Crop(DecodedImage image, CropRect rect)
        {
            WasCalled = true;
            LastRect = rect;
            callOrder.Add("crop");
            return SolidColor(rect.Width, rect.Height);
        }
    }

    private sealed class FakeTonalAdjustmentProcessor(List<string> callOrder) : ITonalAdjustmentProcessor
    {
        public int LastImageWidth { get; private set; }
        public int LastImageHeight { get; private set; }

        public DecodedImage Apply(DecodedImage image, float contrast, float brightness, float gamma)
        {
            LastImageWidth = image.Width;
            LastImageHeight = image.Height;
            callOrder.Add("tonal");
            return image;
        }
    }

    private sealed class FakeImageSharpener(List<string> callOrder) : IImageSharpener
    {
        public DecodedImage Sharpen(DecodedImage image, float amount)
        {
            callOrder.Add("sharpen");
            return image;
        }
    }

    private sealed class FakeImageResizer(List<string> callOrder) : IImageResizer
    {
        public int LastTargetWidth { get; private set; }
        public int LastTargetHeight { get; private set; }

        public DecodedImage Resize(DecodedImage image, int targetWidth, int targetHeight)
        {
            LastTargetWidth = targetWidth;
            LastTargetHeight = targetHeight;
            callOrder.Add("resize");
            return SolidColor(targetWidth, targetHeight);
        }
    }

    private sealed class FakeGrayscaleConverter(List<string> callOrder) : IGrayscaleConverter
    {
        public GrayscaleImage Convert(DecodedImage image)
        {
            callOrder.Add("grayscale");
            return new GrayscaleImage(image.Width, image.Height, new byte[image.Width * image.Height]);
        }
    }

    private sealed class FakeColorGridSampler(List<string> callOrder) : IColorGridSampler
    {
        public bool WasCalled { get; private set; }
        public ColorGrid Result { get; } = new(1, 1);

        public ColorGrid Sample(DecodedImage image)
        {
            WasCalled = true;
            callOrder.Add("colorSample");
            return Result;
        }
    }

    private sealed class FakeAsciiMapper(List<string> callOrder) : IAsciiMapper
    {
        public AsciiGrid Map(GrayscaleImage grayscale, AsciiCharacterSet characterSet)
        {
            callOrder.Add("map");
            return new AsciiGrid(grayscale.Width, grayscale.Height);
        }
    }

    private sealed class FakeAsciiRenderer(List<string> callOrder) : IAsciiRenderer
    {
        public RenderOptions? LastOptions { get; private set; }

        public RenderResult Render(AsciiGrid grid, RenderOptions options)
        {
            LastOptions = options;
            callOrder.Add("render");
            return new RenderResult([], ContentOverflowedTarget: false);
        }
    }

    private static class FakeStages
    {
        public static (FakeTonalAdjustmentProcessor Tonal, FakeImageSharpener Sharpener, FakeImageResizer Resizer, FakeGrayscaleConverter Grayscale, FakeColorGridSampler ColorSampler, FakeAsciiMapper Mapper, FakeAsciiRenderer Renderer) Create(List<string> callOrder) =>
            (new FakeTonalAdjustmentProcessor(callOrder), new FakeImageSharpener(callOrder), new FakeImageResizer(callOrder), new FakeGrayscaleConverter(callOrder), new FakeColorGridSampler(callOrder), new FakeAsciiMapper(callOrder), new FakeAsciiRenderer(callOrder));
    }
}
