using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IAsciiRenderer
{
    /// <returns>PNG-encoded bytes.</returns>
    byte[] Render(AsciiGrid grid, RenderOptions options);
}
