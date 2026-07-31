namespace ASCIIWallpaperStudio.Core.Models;

/// <summary>A character ramp ordered darkest (index 0) to lightest (last index).</summary>
public sealed record AsciiCharacterSet(string Name, string Ramp)
{
    public static AsciiCharacterSet Classic { get; } = new("Classic", "@%#*+=-:.");
}
