namespace ASCIIWallpaperStudio.Core.Models;

public sealed record PipelineOptions(
    int Columns,
    AsciiCharacterSet CharacterSet,
    string FontFamily,
    float FontSize,
    RgbaColor TextColor,
    RgbaColor BackgroundColor,
    float Contrast,
    float Brightness,
    float Gamma,
    float SharpenAmount)
{
    public static PipelineOptions Default { get; } = new(
        Columns: 160,
        CharacterSet: AsciiCharacterSet.Classic,
        FontFamily: "Menlo",
        FontSize: 14f,
        TextColor: RgbaColor.White,
        BackgroundColor: RgbaColor.Black,
        Contrast: 1f,
        Brightness: 0f,
        Gamma: 1f,
        SharpenAmount: 0f);
}
