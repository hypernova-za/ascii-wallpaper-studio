using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ASCIIWallpaperStudio.App.Services;

public sealed class PreviewWindowService(Window ownerWindow) : IPreviewWindowService
{
    private PreviewWindow? _openPreviewWindow;

    public void ShowPreview(Bitmap bitmap, Color backgroundColor)
    {
        if (_openPreviewWindow is not null)
        {
            _openPreviewWindow.Activate();
            return;
        }

        var window = new PreviewWindow(bitmap, backgroundColor);
        var screen = ownerWindow.Screens.ScreenFromWindow(ownerWindow) ?? ownerWindow.Screens.Primary;

        if (screen is not null)
        {
            window.Position = screen.Bounds.Position;
            window.Width = screen.Bounds.Width / screen.Scaling;
            window.Height = screen.Bounds.Height / screen.Scaling;
        }

        window.Closed += (_, _) => _openPreviewWindow = null;
        _openPreviewWindow = window;
        window.Show();
    }
}
