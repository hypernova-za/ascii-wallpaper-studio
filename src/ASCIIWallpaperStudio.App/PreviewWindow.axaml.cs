using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ASCIIWallpaperStudio.App;

public partial class PreviewWindow : Window
{
    public PreviewWindow(Bitmap bitmap, Color backgroundColor)
    {
        InitializeComponent();

        Background = new SolidColorBrush(backgroundColor);
        PreviewImage.Source = bitmap;

        KeyDown += OnKeyDown;
        RootPanel.PointerPressed += OnPointerPressed;
        Opened += (_, _) => Focus();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e) => Close();
}
