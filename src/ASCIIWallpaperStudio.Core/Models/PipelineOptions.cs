namespace ASCIIWallpaperStudio.Core.Models;

public sealed record PipelineOptions(
    int Columns,
    AsciiCharacterSet CharacterSet,
    string FontFamily,
    float FontSize,
    RgbaColor TextColor,
    RgbaColor BackgroundColor)
{
    public static PipelineOptions Default { get; } = new(
        Columns: 160,
        CharacterSet: AsciiCharacterSet.Classic,
        FontFamily: "Menlo",
        FontSize: 14f,
        TextColor: RgbaColor.White,
        BackgroundColor: RgbaColor.Black);
}
