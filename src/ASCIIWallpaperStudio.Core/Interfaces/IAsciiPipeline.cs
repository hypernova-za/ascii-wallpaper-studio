using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IAsciiPipeline
{
    Task<RenderResult> RunAsync(string imagePath, PipelineOptions options, CancellationToken cancellationToken = default);
}
