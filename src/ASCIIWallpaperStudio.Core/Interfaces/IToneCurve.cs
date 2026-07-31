namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IToneCurve
{
    /// <summary>Builds a 256-entry lookup table mapping input byte to adjusted output byte.</summary>
    byte[] BuildLut(float amount);
}
