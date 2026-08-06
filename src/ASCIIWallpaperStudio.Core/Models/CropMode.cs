namespace ASCIIWallpaperStudio.Core.Models;

public enum CropMode
{
    /// <summary>No crop; the full source is kept and letterboxed to the target aspect ratio at render time.</summary>
    Fit,

    /// <summary>Crop a centered region matching the target aspect ratio, then fill the target completely.</summary>
    Fill,

    /// <summary>No crop; the source is resized without preserving aspect ratio, distorting it to exactly fill the target.</summary>
    Stretch,

    /// <summary>Identical to <see cref="Fill"/> in this pipeline: the ASCII renderer always resamples to a
    /// character grid, so there is no 1:1-pixel "native size" state for Center to mean something different.
    /// Kept as a distinct option to match the product spec's named crop modes.</summary>
    Center,

    /// <summary>Crop the region selected by <see cref="PipelineOptions.ManualCropRect"/>.</summary>
    Manual,
}
