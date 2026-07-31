using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Mapping;
using ASCIIWallpaperStudio.Core.Pipeline;
using Microsoft.Extensions.DependencyInjection;

namespace ASCIIWallpaperStudio.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAsciiCore(this IServiceCollection services)
    {
        services.AddSingleton<IAsciiMapper, LuminanceAsciiMapper>();
        services.AddSingleton<IAsciiPipeline, AsciiPipeline>();
        return services;
    }
}
