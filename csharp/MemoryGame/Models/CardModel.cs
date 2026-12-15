using CommunityToolkit.Mvvm.ComponentModel;

namespace MemoryGame.Models;

public partial class CardModel : ObservableObject
{
    public int Id { get; }
    public string Symbol { get; }

    [ObservableProperty]
    private bool isFlipped;

    [ObservableProperty]
    private bool isMatched;

    public CardModel(int id, string symbol)
    {
        Id = id;
        Symbol = symbol;
    }
}