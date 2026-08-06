using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Pipeline;

public sealed class AsciiPipeline : IAsciiPipeline
{
    // Typical monospace glyphs are roughly twice as tall as they are wide; compensating for that
    // keeps the rendered grid from looking horizontally squashed relative to the source image.
    private const double GlyphAspectRatio = 0.55;

    private readonly IImageLoader _imageLoader;
    private readonly ICropRectCalculator _cropRectCalculator;
    private readonly IImageCropper _imageCropper;
    private readonly ITonalAdjustmentProcessor _tonalAdjustmentProcessor;
    private readonly IImageSharpener _imageSharpener;
    private readonly IImageResizer _imageResizer;
    private readonly IGrayscaleConverter _grayscaleConverter;
    private readonly IColorGridSampler _colorGridSampler;
    private readonly IAsciiMapper _asciiMapper;
    private readonly IAsciiRenderer _asciiRenderer;

    public AsciiPipeline(
        IImageLoader imageLoader,
        ICropRectCalculator cropRectCalculator,
        IImageCropper imageCropper,
        ITonalAdjustmentProcessor tonalAdjustmentProcessor,
        IImageSharpener imageSharpener,
        IImageResizer imageResizer,
        IGrayscaleConverter grayscaleConverter,
        IColorGridSampler colorGridSampler,
        IAsciiMapper asciiMapper,
        IAsciiRenderer asciiRenderer)
    {
        _imageLoader = imageLoader;
        _cropRectCalculator = cropRectCalculator;
        _imageCropper = imageCropper;
        _tonalAdjustmentProcessor = tonalAdjustmentProcessor;
        _imageSharpener = imageSharpener;
        _imageResizer = imageResizer;
        _grayscaleConverter = grayscaleConverter;
        _colorGridSampler = colorGridSampler;
        _asciiMapper = asciiMapper;
        _asciiRenderer = asciiRenderer;
    }

    public async Task<RenderResult> RunAsync(string imagePath, PipelineOptions options, CancellationToken cancellationToken = default)
    {
        var image = await _imageLoader.LoadAsync(imagePath, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        var target = options.TargetResolution;
        var hasTarget = target.Width > 0 && target.Height > 0;

        if (hasTarget)
        {
            var cropRect = _cropRectCalculator.Compute(image.Width, image.Height, target.Width, target.Height, options.CropMode, options.ManualCropRect);
            if (cropRect is not null)
            {
                image = _imageCropper.Crop(image, cropRect.Value);
            }
        }

        image = _tonalAdjustmentProcessor.Apply(image, options.Contrast, options.Brightness, options.Gamma);
        image = _imageSharpener.Sharpen(image, options.SharpenAmount);
        cancellationToken.ThrowIfCancellationRequested();

        // Stretch distorts to the target's aspect ratio instead of the (uncropped) source's; every other
        // mode already has an image whose aspect ratio matches the target (Fill/Center/Manual cropped to
        // it, Fit deliberately kept the source's own aspect ratio so it can be letterboxed at render time).
        var aspectRatio = hasTarget && options.CropMode == CropMode.Stretch
            ? (double)target.Height / target.Width
            : (double)image.Height / image.Width;

        var rows = ComputeRows(aspectRatio, options.Columns);
        image = _imageResizer.Resize(image, options.Columns, rows);
        cancellationToken.ThrowIfCancellationRequested();

        var grayscale = _grayscaleConverter.Convert(image);
        var cellColors = options.ColorMode == ColorMode.FullRgb ? _colorGridSampler.Sample(image) : null;
        var grid = _asciiMapper.Map(grayscale, options.CharacterSet);
        var renderOptions = new RenderOptions(
            options.FontFamily,
            options.FontSize,
            options.TextColor,
            options.BackgroundColor,
            TargetWidth: hasTarget ? target.Width : null,
            TargetHeight: hasTarget ? target.Height : null,
            CellColors: cellColors);

        return _asciiRenderer.Render(grid, renderOptions);
    }

    private static int ComputeRows(double aspectRatio, int columns)
    {
        var aspectCorrectedRows = columns * aspectRatio * GlyphAspectRatio;
        return Math.Max(1, (int)Math.Round(aspectCorrectedRows));
    }
}
