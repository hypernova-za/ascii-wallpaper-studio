using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IAsciiRenderer
{
    RenderResult Render(AsciiGrid grid, RenderOptions options);
}
