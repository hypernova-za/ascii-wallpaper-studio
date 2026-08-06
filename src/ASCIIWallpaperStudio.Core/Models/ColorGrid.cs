namespace ASCIIWallpaperStudio.Core.Models;

public sealed class ColorGrid
{
    private readonly RgbaColor[] _cells;

    public int Columns { get; }
    public int Rows { get; }

    public ColorGrid(int columns, int rows)
    {
        Columns = columns;
        Rows = rows;
        _cells = new RgbaColor[columns * rows];
    }

    public RgbaColor this[int row, int column]
    {
        get => _cells[row * Columns + column];
        set => _cells[row * Columns + column] = value;
    }
}
