using ASCIIWallpaperStudio.Core;
using ASCIIWallpaperStudio.ImageProcessing;
using ASCIIWallpaperStudio.Rendering;
using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ASCIIWallpaperStudio.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureServices(services =>
            {
                services.AddAsciiCore();
                services.AddImageProcessing();
                services.AddAsciiRendering();
            })
            .Build();

        App.Services = host.Services;

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
