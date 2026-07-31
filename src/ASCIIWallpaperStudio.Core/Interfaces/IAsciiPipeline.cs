using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IAsciiPipeline
{
    /// <returns>PNG-encoded bytes of the rendered ASCII wallpaper.</returns>
    Task<byte[]> RunAsync(string imagePath, PipelineOptions options, CancellationToken cancellationToken = default);
}
