using System.Collections.ObjectModel;
using System.IO;
using System.Diagnostics;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MemoryGame.Models;

namespace MemoryGame.ViewModels;

public partial class GameViewModel : ObservableObject, IDisposable
{
    private static readonly string HistoryFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "MemoryGame",
        "historia_gier.txt");

    private readonly DispatcherTimer gameTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer hideTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Stopwatch stopwatch = new();
    private readonly List<CardModel> selectedCards = new();
    private readonly Random random = new();
    private bool hasGameStarted;
    private bool gameHistorySaved;
    private readonly string[] symbols =
        { "★", "●", "▲", "■", "♥", "♦", "♣", "♠", "☀", "☂", "♫", "☕", "✿", "◆", "☯", "☾" };

    public ObservableCollection<CardModel> Cards { get; } = new();
    public IReadOnlyList<Difficulty> Difficulties => Difficulty.All;

    [ObservableProperty]
    private Difficulty selectedDifficulty = Difficulty.All[0];

    [ObservableProperty]
    private bool isStartScreenVisible = true;

    [ObservableProperty]
    private bool isHistoryVisible;

    [ObservableProperty]
    private string historyText = "";

    [ObservableProperty]
    private int rows;

    [ObservableProperty]
    private int columns;

    [ObservableProperty]
    private int moveCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElapsedText))]
    private TimeSpan elapsedTime;

    [ObservableProperty]
    private int matchedPairs;

    [ObservableProperty]
    private int pairCount;

    [ObservableProperty]
    private bool isGameWon;

    [ObservableProperty]
    private bool isWinMessageVisible;

    [ObservableProperty]
    private string winMessage = "";

    public string ElapsedText => $"{(int)ElapsedTime.TotalMinutes:00}:{ElapsedTime.Seconds:00}";

    public GameViewModel()
    {
        gameTimer.Tick += GameTimer_Tick;
        hideTimer.Tick += HideTimer_Tick;
        InitializeGame(SelectedDifficulty);
    }

    [RelayCommand]
    private void NewGame()
    {
        InitializeGame(SelectedDifficulty);
    }

    [RelayCommand]
    private void RestartGame()
    {
        InitializeGame(SelectedDifficulty);
    }

    [RelayCommand]
    private void StartGame()
    {
        InitializeGame(SelectedDifficulty);
        IsStartScreenVisible = false;
    }

    [RelayCommand]
    private void ReturnToStart()
    {
        gameTimer.Stop();
        hideTimer.Stop();
        stopwatch.Stop();
        IsHistoryVisible = false;
        IsStartScreenVisible = true;
    }

    [RelayCommand]
    private void ShowHistory()
    {
        try
        {
            HistoryText = File.Exists(HistoryFilePath)
                ? File.ReadAllText(HistoryFilePath)
                : "Brak rozegranych gier.";
        }
        catch (IOException)
        {
            HistoryText = "Nie udało się odczytać historii gier.";
        }
        catch (UnauthorizedAccessException)
        {
            HistoryText = "Brak uprawnień do odczytania historii gier.";
        }

        IsHistoryVisible = true;
    }

    [RelayCommand]
    private void CloseHistory()
    {
        IsHistoryVisible = false;
    }

    [RelayCommand]
    private void ClearHistory()
    {
        try
        {
            if (File.Exists(HistoryFilePath))
                File.Delete(HistoryFilePath);

            HistoryText = "Historia została wyczyszczona.";
        }
        catch (IOException)
        {
            HistoryText = "Nie udało się wyczyścić historii gier.";
        }
        catch (UnauthorizedAccessException)
        {
            HistoryText = "Brak uprawnień do wyczyszczenia historii gier.";
        }
    }

    public void InitializeGame(Difficulty difficulty)
    {
        SaveCurrentGameToHistory();

        // Zatrzymaj też poprzednie oczekiwanie na zakrycie kart.
        gameTimer.Stop();
        hideTimer.Stop();
        stopwatch.Reset();
        selectedCards.Clear();
        Cards.Clear();
        hasGameStarted = false;
        gameHistorySaved = false;

        SelectedDifficulty = difficulty;
        Rows = difficulty.Rows;
        Columns = difficulty.Columns;
        PairCount = difficulty.PairCount;
        MoveCount = 0;
        MatchedPairs = 0;
        ElapsedTime = TimeSpan.Zero;
        IsGameWon = false;
        IsWinMessageVisible = false;
        WinMessage = "";

        var availableSymbols = symbols.ToList();
        Shuffle(availableSymbols);
        var newCards = new List<CardModel>();
        for (int id = 0; id < PairCount; id++)
        {
            newCards.Add(new CardModel(id, availableSymbols[id]));
            newCards.Add(new CardModel(id, availableSymbols[id]));
        }

        Shuffle(newCards);
        foreach (var card in newCards)
            Cards.Add(card);

        // Czas zaczyna płynąć dopiero po odkryciu pierwszej karty.
    }

    private void Shuffle<T>(List<T> items)
    {
        // Fisher-Yates: każdy element zamieniamy z losowym wcześniejszym.
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    [RelayCommand]
    private void FlipCard(CardModel? card)
    {
        if (card == null || !Cards.Contains(card) || IsGameWon ||
            card.IsFlipped || card.IsMatched || selectedCards.Count == 2)
            return;

        if (!stopwatch.IsRunning)
        {
            hasGameStarted = true;
            stopwatch.Start();
            gameTimer.Start();
        }

        card.IsFlipped = true;
        selectedCards.Add(card);
        if (selectedCards.Count == 2)
        {
            MoveCount++;
            CheckMatch();
        }
    }

    private void CheckMatch()
    {
        if (selectedCards[0].Id != selectedCards[1].Id)
        {
            hideTimer.Start();
            return;
        }

        foreach (var card in selectedCards)
            card.IsMatched = true;

        selectedCards.Clear();
        MatchedPairs++;

        if (Cards.All(card => card.IsMatched))
        {
            stopwatch.Stop();
            gameTimer.Stop();
            ElapsedTime = stopwatch.Elapsed;
            IsGameWon = true;
            WinMessage = $"Wygrałeś! Czas: {ElapsedText}, ruchy: {MoveCount}";
            IsWinMessageVisible = true;
            SaveCurrentGameToHistory();
        }
    }

    private void SaveCurrentGameToHistory()
    {
        if (!hasGameStarted || gameHistorySaved)
            return;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(HistoryFilePath)!);

            if (!File.Exists(HistoryFilePath))
            {
                File.WriteAllText(HistoryFilePath, "Historia gier Memory\r\n====================\r\n");
            }

            var result = IsGameWon ? "WYGRANA" : "PRZEGRANA";
            var entry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | Poziom: {SelectedDifficulty.Name} | " +
                        $"Czas: {ElapsedText} | Ruchy: {MoveCount} | Wynik: {result}{Environment.NewLine}";
            File.AppendAllText(HistoryFilePath, entry);
            gameHistorySaved = true;
        }
        catch (IOException)
        {
            // Brak możliwości zapisu historii nie powinien przerywać gry.
        }
        catch (UnauthorizedAccessException)
        {
            // Brak uprawnień do pliku nie powinien przerywać gry.
        }
    }

    private void HideTimer_Tick(object? sender, EventArgs e)
    {
        hideTimer.Stop();
        foreach (var card in selectedCards)
            card.IsFlipped = false;
        selectedCards.Clear();
    }

    private void GameTimer_Tick(object? sender, EventArgs e)
    {
        ElapsedTime = stopwatch.Elapsed;
    }

    [RelayCommand]
    private void DismissWinMessage()
    {
        IsWinMessageVisible = false;
    }

    public void Dispose()
    {
        SaveCurrentGameToHistory();
        gameTimer.Stop();
        hideTimer.Stop();
        stopwatch.Stop();
        gameTimer.Tick -= GameTimer_Tick;
        hideTimer.Tick -= HideTimer_Tick;
    }
}