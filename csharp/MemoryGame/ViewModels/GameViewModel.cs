using System.Collections.ObjectModel;
using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MemoryGame.Models;

namespace MemoryGame.ViewModels;

public partial class GameViewModel : ObservableObject, IDisposable
{
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "MemoryGame");
    private static readonly string AccountsFilePath = Path.Combine(DataDirectory, "gracze.json");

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
    public ObservableCollection<string> Players { get; } = new();
    public IReadOnlyList<Difficulty> Difficulties => Difficulty.All;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayerInitial))]
    private string selectedPlayer = "Gość";

    [ObservableProperty]
    private string newPlayerName = "";

    [ObservableProperty]
    private Difficulty selectedDifficulty = Difficulty.All[0];

    [ObservableProperty]
    private bool isStartScreenVisible = true;

    [ObservableProperty]
    private bool isHistoryVisible;

    [ObservableProperty]
    private bool isProfileMenuVisible;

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
    public string PlayerInitial => string.IsNullOrWhiteSpace(SelectedPlayer)
        ? "?"
        : SelectedPlayer[..1].ToUpperInvariant();
    public bool CanDeleteSelectedPlayer => Players.Count > 1 &&
        !string.Equals(SelectedPlayer, "Gość", StringComparison.OrdinalIgnoreCase);

    public GameViewModel()
    {
        LoadPlayers();
        gameTimer.Tick += GameTimer_Tick;
        hideTimer.Tick += HideTimer_Tick;
        InitializeGame(SelectedDifficulty);
    }

    [RelayCommand]
    private void AddPlayer()
    {
        var name = NewPlayerName.Trim();
        if (name.Length == 0 || Players.Any(player => string.Equals(player, name, StringComparison.OrdinalIgnoreCase)))
            return;

        Players.Add(name);
        SelectedPlayer = name;
        NewPlayerName = "";
        OnPropertyChanged(nameof(CanDeleteSelectedPlayer));
        SavePlayers();
    }

    [RelayCommand]
    private void DeletePlayer()
    {
        if (!CanDeleteSelectedPlayer)
            return;

        var playerToDelete = SelectedPlayer;
        var playerIndex = Players.IndexOf(playerToDelete);
        Players.Remove(playerToDelete);
        SelectedPlayer = Players[Math.Min(playerIndex, Players.Count - 1)];
        OnPropertyChanged(nameof(CanDeleteSelectedPlayer));
        SavePlayers();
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
        IsWinMessageVisible = false;
        IsHistoryVisible = false;
        IsProfileMenuVisible = false;
        IsStartScreenVisible = true;
    }

    [RelayCommand]
    private void ToggleProfileMenu()
    {
        IsProfileMenuVisible = !IsProfileMenuVisible;
    }

    [RelayCommand]
    private void ChangeProfile()
    {
        IsProfileMenuVisible = false;
        ReturnToStart();
    }

    [RelayCommand]
    private void ShowHistory()
    {
        IsProfileMenuVisible = false;
        try
        {
            var historyFilePath = GetHistoryFilePath(SelectedPlayer);
            HistoryText = File.Exists(historyFilePath)
                ? File.ReadAllText(historyFilePath)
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
            var historyFilePath = GetHistoryFilePath(SelectedPlayer);
            if (File.Exists(historyFilePath))
                File.Delete(historyFilePath);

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
            var historyFilePath = GetHistoryFilePath(SelectedPlayer);
            Directory.CreateDirectory(DataDirectory);

            if (!File.Exists(historyFilePath))
            {
                File.WriteAllText(historyFilePath, $"Historia gier Memory — {SelectedPlayer}\r\n====================\r\n");
            }

            var result = IsGameWon ? "WYGRANA" : "PRZEGRANA";
            var entry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | Poziom: {SelectedDifficulty.Name} | " +
                        $"Czas: {ElapsedText} | Ruchy: {MoveCount} | Wynik: {result}{Environment.NewLine}";
            File.AppendAllText(historyFilePath, entry);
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

    private void LoadPlayers()
    {
        try
        {
            if (File.Exists(AccountsFilePath))
            {
                var players = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(AccountsFilePath));
                foreach (var player in players?.Where(name => !string.IsNullOrWhiteSpace(name)) ?? [])
                    if (!Players.Contains(player, StringComparer.OrdinalIgnoreCase))
                        Players.Add(player);
            }
        }
        catch (JsonException)
        {
        }
        catch (IOException)
        {
        }

        if (Players.Count == 0)
        {
            Players.Add("Gość");
            SavePlayers();
        }
        else if (Players.Contains("Gracz 1", StringComparer.OrdinalIgnoreCase) &&
                 !Players.Contains("Gość", StringComparer.OrdinalIgnoreCase))
        {
            Players[Players.IndexOf(Players.First(player =>
                string.Equals(player, "Gracz 1", StringComparison.OrdinalIgnoreCase)))] = "Gość";
            SavePlayers();
        }

        if (!Players.Contains("Gość", StringComparer.OrdinalIgnoreCase))
        {
            Players.Insert(0, "Gość");
            SavePlayers();
        }

        SelectedPlayer = Players[0];
    }

    private void SavePlayers()
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            File.WriteAllText(AccountsFilePath, JsonSerializer.Serialize(Players.ToArray()));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static string GetHistoryFilePath(string player)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        var safeName = string.Concat(player.Select(character => invalidCharacters.Contains(character) ? '_' : character));
        return Path.Combine(DataDirectory, $"historia_{safeName}.txt");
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