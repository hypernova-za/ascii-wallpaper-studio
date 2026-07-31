using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Pipeline;

public sealed class AsciiPipeline : IAsciiPipeline
{
    // Typical monospace glyphs are roughly twice as tall as they are wide; compensating for that
    // keeps the rendered grid from looking horizontally squashed relative to the source image.
    private const double GlyphAspectRatio = 0.55;

    private readonly IImageLoader _imageLoader;
    private readonly ITonalAdjustmentProcessor _tonalAdjustmentProcessor;
    private readonly IImageSharpener _imageSharpener;
    private readonly IImageResizer _imageResizer;
    private readonly IGrayscaleConverter _grayscaleConverter;
    private readonly IAsciiMapper _asciiMapper;
    private readonly IAsciiRenderer _asciiRenderer;

    public AsciiPipeline(
        IImageLoader imageLoader,
        ITonalAdjustmentProcessor tonalAdjustmentProcessor,
        IImageSharpener imageSharpener,
        IImageResizer imageResizer,
        IGrayscaleConverter grayscaleConverter,
        IAsciiMapper asciiMapper,
        IAsciiRenderer asciiRenderer)
    {
        _imageLoader = imageLoader;
        _tonalAdjustmentProcessor = tonalAdjustmentProcessor;
        _imageSharpener = imageSharpener;
        _imageResizer = imageResizer;
        _grayscaleConverter = grayscaleConverter;
        _asciiMapper = asciiMapper;
        _asciiRenderer = asciiRenderer;
    }

    public async Task<byte[]> RunAsync(string imagePath, PipelineOptions options, CancellationToken cancellationToken = default)
    {
        var image = await _imageLoader.LoadAsync(imagePath, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        image = _tonalAdjustmentProcessor.Apply(image, options.Contrast, options.Brightness, options.Gamma);
        image = _imageSharpener.Sharpen(image, options.SharpenAmount);
        cancellationToken.ThrowIfCancellationRequested();

        var rows = ComputeRows(image, options.Columns);
        image = _imageResizer.Resize(image, options.Columns, rows);
        cancellationToken.ThrowIfCancellationRequested();

        var grayscale = _grayscaleConverter.Convert(image);
        var grid = _asciiMapper.Map(grayscale, options.CharacterSet);
        var renderOptions = new RenderOptions(options.FontFamily, options.FontSize, options.TextColor, options.BackgroundColor);

        return _asciiRenderer.Render(grid, renderOptions);
    }

    private static int ComputeRows(DecodedImage image, int columns)
    {
        var aspectCorrectedRows = columns * ((double)image.Height / image.Width) * GlyphAspectRatio;
        return Math.Max(1, (int)Math.Round(aspectCorrectedRows));
    }
}
