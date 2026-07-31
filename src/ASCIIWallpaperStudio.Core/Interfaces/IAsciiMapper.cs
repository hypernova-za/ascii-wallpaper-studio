using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IAsciiMapper
{
    AsciiGrid Map(GrayscaleImage grayscale, AsciiCharacterSet characterSet);
}
