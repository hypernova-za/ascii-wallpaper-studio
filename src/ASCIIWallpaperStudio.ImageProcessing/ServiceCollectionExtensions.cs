using ASCIIWallpaperStudio.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ASCIIWallpaperStudio.ImageProcessing;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddImageProcessing(this IServiceCollection services)
    {
        services.AddSingleton<IImageLoader, ImageSharpImageLoader>();
        services.AddSingleton<IImageResizer, ImageSharpImageResizer>();
        services.AddSingleton<IImageSharpener, GaussianImageSharpener>();
        services.AddSingleton<IImageCropper, ImageSharpImageCropper>();
        return services;
    }
}
