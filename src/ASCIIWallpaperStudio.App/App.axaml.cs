using ASCIIWallpaperStudio.App.Services;
using ASCIIWallpaperStudio.App.ViewModels;
using ASCIIWallpaperStudio.Core.Interfaces;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;

namespace ASCIIWallpaperStudio.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            var pipeline = Services.GetRequiredService<IAsciiPipeline>();
            var imageLoader = Services.GetRequiredService<IImageLoader>();
            var previewWindowService = new PreviewWindowService(window);
            window.DataContext = new MainWindowViewModel(pipeline, window.StorageProvider, imageLoader, previewWindowService);
            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
