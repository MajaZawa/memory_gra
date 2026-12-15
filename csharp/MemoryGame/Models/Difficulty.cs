namespace MemoryGame.Models;

public class Difficulty
{
    public string Name { get; }
    public int Rows { get; }
    public int Columns { get; }
    public int PairCount => Rows * Columns / 2;

    private Difficulty(string name, int rows, int columns)
    {
        Name = name;
        Rows = rows;
        Columns = columns;
    }

    public static IReadOnlyList<Difficulty> All { get; } = new[]
    {
        new Difficulty("Łatwy", 3, 4),
        new Difficulty("Średni", 4, 4),
        new Difficulty("Trudny", 4, 6)
    };
}