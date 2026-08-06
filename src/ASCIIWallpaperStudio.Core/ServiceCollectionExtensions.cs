using ASCIIWallpaperStudio.Core.Adjustments;
using ASCIIWallpaperStudio.Core.Coloring;
using ASCIIWallpaperStudio.Core.Cropping;
using ASCIIWallpaperStudio.Core.Grayscale;
using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Mapping;
using ASCIIWallpaperStudio.Core.Pipeline;
using Microsoft.Extensions.DependencyInjection;

namespace ASCIIWallpaperStudio.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAsciiCore(this IServiceCollection services)
    {
        services.AddSingleton<ICropRectCalculator, CropRectCalculator>();
        services.AddSingleton<IGrayscaleConverter, LuminanceGrayscaleConverter>();
        services.AddSingleton<IColorGridSampler, ColorGridSampler>();
        services.AddSingleton<IAsciiMapper, LuminanceAsciiMapper>();
        services.AddSingleton<ContrastToneCurve>();
        services.AddSingleton<BrightnessToneCurve>();
        services.AddSingleton<GammaToneCurve>();
        services.AddSingleton<ITonalAdjustmentProcessor, TonalAdjustmentProcessor>();
        services.AddSingleton<IAsciiPipeline, AsciiPipeline>();
        return services;
    }
}
