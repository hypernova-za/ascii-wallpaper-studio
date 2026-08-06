using System.Security.Cryptography;
using ASCIIWallpaperStudio.Core.Adjustments;
using ASCIIWallpaperStudio.Core.Coloring;
using ASCIIWallpaperStudio.Core.Cropping;
using ASCIIWallpaperStudio.Core.Grayscale;
using ASCIIWallpaperStudio.Core.Mapping;
using ASCIIWallpaperStudio.Core.Models;
using ASCIIWallpaperStudio.Core.Pipeline;
using ASCIIWallpaperStudio.ImageProcessing;
using ASCIIWallpaperStudio.Rendering;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

/// <summary>Golden-master regression test: PipelineOptions.Default (wallpaper mode off, no crop) must keep
/// producing byte-identical output as the pipeline grows new opt-in stages. Replaces the ad hoc manual check
/// M1->M2 relied on for the same property; M3 adds cropping/target-resolution branching that must be provably
/// inert when unused. Uses the real DI-registered implementations end to end, not fakes.</summary>
public class PipelineDefaultRegressionTests
{
    // SHA-256 of PipelineOptions.Default's PNG output for the deterministic fixture image built below.
    // Regenerate deliberately (not "fix the test") if Default's output is ever intentionally changed.
    private const string ExpectedOutputSha256 = "7403B57FBD09043B44FB4714A11AB360D3C13D4B56B8F1C7E1EB48DFF645D360";

    [Fact]
    public async Task DefaultOptions_ProducesByteIdenticalOutput()
    {
        var fixturePath = Path.Combine(Path.GetTempPath(), $"ascii-wallpaper-studio-fixture-{Guid.NewGuid():N}.png");
        try
        {
            await CreateFixtureImageAsync(fixturePath);

            var pipeline = new AsciiPipeline(
                new ImageSharpImageLoader(),
                new CropRectCalculator(),
                new ImageSharpImageCropper(),
                new TonalAdjustmentProcessor(new ContrastToneCurve(), new BrightnessToneCurve(), new GammaToneCurve()),
                new GaussianImageSharpener(),
                new ImageSharpImageResizer(),
                new LuminanceGrayscaleConverter(),
                new ColorGridSampler(),
                new LuminanceAsciiMapper(),
                new SkiaAsciiRenderer());

            var result = await pipeline.RunAsync(fixturePath, PipelineOptions.Default with { Columns = 40 });

            var actualHash = Convert.ToHexString(SHA256.HashData(result.Png));
            Assert.Equal(ExpectedOutputSha256, actualHash);
        }
        finally
        {
            File.Delete(fixturePath);
        }
    }

    private static async Task CreateFixtureImageAsync(string path)
    {
        using var image = new Image<Rgba32>(64, 32);
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                var r = (byte)(x * 255 / (image.Width - 1));
                var g = (byte)(y * 255 / (image.Height - 1));
                var b = (byte)((x + y) * 255 / (image.Width + image.Height - 2));
                image[x, y] = new Rgba32(r, g, b, 255);
            }
        }

        await image.SaveAsPngAsync(path);
    }
}
