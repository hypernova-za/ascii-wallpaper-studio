namespace ASCIIWallpaperStudio.Core.Models;

public sealed class AsciiGrid
{
    private readonly char[] _cells;

    public int Columns { get; }
    public int Rows { get; }

    public AsciiGrid(int columns, int rows)
    {
        Columns = columns;
        Rows = rows;
        _cells = new char[columns * rows];
    }

    public char this[int row, int column]
    {
        get => _cells[row * Columns + column];
        set => _cells[row * Columns + column] = value;
    }
}
