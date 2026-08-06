namespace ASCIIWallpaperStudio.Core.Models;

public enum ColorMode
{
    /// <summary>One flat <see cref="PipelineOptions.TextColor"/> for every glyph.</summary>
    Monochrome,

    /// <summary>Each glyph is drawn in the color sampled from the source image at that grid cell.</summary>
    FullRgb,

    // The spec's other color modes (ANSI, Gradient, Palette limited, named presets, Custom palette)
    // are deferred to a future milestone, not designed away.
}
