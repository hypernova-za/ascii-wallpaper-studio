using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ASCIIWallpaperStudio.App.Services;

public interface IPreviewWindowService
{
    void ShowPreview(Bitmap bitmap, Color backgroundColor);
}
