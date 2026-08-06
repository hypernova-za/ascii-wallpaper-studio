namespace ASCIIWallpaperStudio.Core.Models;

/// <summary>Result of rendering an <see cref="AsciiGrid"/>. <see cref="ContentOverflowedTarget"/> is true when
/// the natural glyph grid was larger than the requested target resolution in either dimension, meaning content
/// got silently center-cropped to fit — callers should surface this so the user isn't confused by clipped output.</summary>
public sealed record RenderResult(byte[] Png, bool ContentOverflowedTarget);
