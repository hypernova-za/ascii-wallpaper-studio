using ASCIIWallpaperStudio.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ASCIIWallpaperStudio.Rendering;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAsciiRendering(this IServiceCollection services)
    {
        services.AddSingleton<IAsciiRenderer, SkiaAsciiRenderer>();
        return services;
    }
}
