using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MemoryGame.Models;
using MemoryGame.ViewModels;
using MemoryGame.Views;

namespace MemoryGame.Tests;

internal static class Program
{
    private static int passed;

    [STAThread]
    private static int Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        try
        {
            Run("Card change notifications", CardNotifications);
            Run("Boards, pairs and shuffle on all difficulties", BoardSetup);
            Run("Move counting, repeated clicks and matched cards", Matching);
            Run("Mismatch delay and rapid clicks on all difficulties", Mismatch);
            Run("Restart during mismatch on all difficulties", RestartDuringMismatch);
            Run("Clock starts at first flip and resets", Clock);
            Run("Win, frozen clock, dismiss and restart on all difficulties", Winning);
            Run("Real XAML bindings, card styles and window sizes", ViewBindings);
            Console.WriteLine($"PASS: {passed} test groups. No failures.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"FAIL: {error}");
            return 1;
        }
        finally
        {
            foreach (Window window in app.Windows.Cast<Window>().ToArray())
                window.Close();
            app.Shutdown();
        }
    }

    private static void Run(string name, Action test)
    {
        test();
        passed++;
        Console.WriteLine($"PASS: {name}");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    // Pump the real UI dispatcher so DispatcherTimer ticks can run.
    private static void Pump(int milliseconds = 30)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(milliseconds)
        };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static void CardNotifications()
    {
        var card = new CardModel(1, "A");
        var changes = new List<string?>();
        card.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        card.IsFlipped = true;
        card.IsMatched = true;
        Check(changes.SequenceEqual(new[] { "IsFlipped", "IsMatched" }), "Missing card notifications.");
    }

    private static void BoardSetup()
    {
        using var game = new GameViewModel();
        Check(game.Difficulties.Select(d => d.Name).SequenceEqual(new[] { "Łatwy", "Średni", "Trudny" }), "Difficulty names.");
        var sizes = new[] { (3, 4, 6), (4, 4, 8), (4, 6, 12) };
        for (int i = 0; i < sizes.Length; i++)
        {
            var difficulty = game.Difficulties[i];
            game.InitializeGame(difficulty);
            Check((game.Rows, game.Columns, game.PairCount) == sizes[i], "Wrong dimensions.");
            Check(game.Cards.Count == difficulty.PairCount * 2, "Wrong card count.");
            Check(game.Cards.All(c => !c.IsFlipped && !c.IsMatched), "Cards must start hidden.");
            Check(game.Cards.GroupBy(c => c.Id).All(g => g.Count() == 2 && g.Select(c => c.Symbol).Distinct().Count() == 1), "Invalid pair.");
            Check(game.Cards.Select(c => c.Symbol).Distinct().Count() == difficulty.PairCount, "Symbols must be distinct between pairs.");
            var layouts = new HashSet<string>();
            for (int round = 0; round < 10; round++)
            {
                game.NewGameCommand.Execute(null);
                layouts.Add(string.Join(",", game.Cards.Select(c => c.Id)));
            }
            Check(layouts.Count > 1, "Shuffle did not change the order.");
        }
    }

    private static void Matching()
    {
        using var game = new GameViewModel();
        var pair = game.Cards.GroupBy(c => c.Id).First().ToArray();
        game.FlipCardCommand.Execute(null);
        game.FlipCardCommand.Execute(new CardModel(100, "foreign"));
        Check(game.MoveCount == 0 && game.Cards.All(c => !c.IsFlipped), "Invalid card accepted.");
        game.FlipCardCommand.Execute(pair[0]);
        game.FlipCardCommand.Execute(pair[0]);
        Check(game.MoveCount == 0 && game.Cards.Count(c => c.IsFlipped) == 1, "Repeated click counted.");
        game.FlipCardCommand.Execute(pair[1]);
        Check(game.MoveCount == 1 && game.MatchedPairs == 1 && pair.All(c => c.IsMatched && c.IsFlipped), "Pair not matched.");
        game.FlipCardCommand.Execute(pair[0]);
        Check(game.MoveCount == 1, "Matched card counted again.");
    }

    private static void Mismatch()
    {
        using var game = new GameViewModel();
        foreach (var difficulty in game.Difficulties)
        {
            game.InitializeGame(difficulty);
            var first = game.Cards[0];
            var second = game.Cards.First(c => c.Id != first.Id);
            game.FlipCardCommand.Execute(first);
            game.FlipCardCommand.Execute(second);
            foreach (var card in game.Cards)
                for (int i = 0; i < 20; i++) game.FlipCardCommand.Execute(card);
            Check(game.MoveCount == 1 && game.Cards.Count(c => c.IsFlipped) == 2, "Third card accepted.");
            Pump(400);
            Check(first.IsFlipped && second.IsFlipped, "Mismatch hidden too soon.");
            Pump(850);
            Check(game.Cards.All(c => !c.IsFlipped && !c.IsMatched), "Mismatch was not hidden.");
            game.FlipCardCommand.Execute(first);
            Pump(1150);
            Check(first.IsFlipped && game.MoveCount == 1, "Hide timer repeated or blocked next turn.");
        }
    }

    private static void RestartDuringMismatch()
    {
        using var game = new GameViewModel();
        foreach (var difficulty in game.Difficulties)
        {
            var first = game.Cards[0];
            game.FlipCardCommand.Execute(first);
            game.FlipCardCommand.Execute(game.Cards.First(c => c.Id != first.Id));
            var oldCards = game.Cards.ToArray();
            game.SelectedDifficulty = difficulty;
            game.NewGameCommand.Execute(null);
            Check(game.MoveCount == 0 && game.ElapsedTime == TimeSpan.Zero && game.MatchedPairs == 0, "Restart did not reset state.");
            Check(game.Rows == difficulty.Rows && game.Columns == difficulty.Columns, "Restart did not apply difficulty.");
            Check(game.Cards.All(c => !c.IsFlipped && !c.IsMatched), "Restart did not hide cards.");
            game.FlipCardCommand.Execute(oldCards[0]);
            Check(game.Cards.All(c => !c.IsFlipped), "Old card accepted after restart.");
            var newFirst = game.Cards[0];
            game.FlipCardCommand.Execute(newFirst);
            Pump(1250);
            Check(newFirst.IsFlipped && game.MoveCount == 0, "Old mismatch timer affected the new board.");
        }
    }

    private static void Clock()
    {
        using var game = new GameViewModel();
        Pump(1100);
        Check(game.ElapsedText == "00:00", "Clock started before first card.");
        game.FlipCardCommand.Execute(game.Cards[0]);
        Pump(1250);
        Check(game.ElapsedTime.TotalSeconds >= 1 && game.ElapsedText != "00:00", "Clock did not tick.");
        game.NewGameCommand.Execute(null);
        Check(game.ElapsedTime == TimeSpan.Zero && game.ElapsedText == "00:00", "Clock did not reset.");
        Pump(1100);
        Check(game.ElapsedTime == TimeSpan.Zero, "Clock did not stop on restart.");
    }

    private static void Winning()
    {
        using var game = new GameViewModel();
        foreach (var difficulty in game.Difficulties)
        {
            game.InitializeGame(difficulty);
            game.FlipCardCommand.Execute(game.Cards[0]);
            Pump(1100);
            foreach (var card in game.Cards.GroupBy(c => c.Id).SelectMany(g => g))
                game.FlipCardCommand.Execute(card);
            Check(game.IsGameWon && game.IsWinMessageVisible && game.Cards.All(c => c.IsMatched), "Win not detected.");
            Check(game.MoveCount == difficulty.PairCount && game.MatchedPairs == difficulty.PairCount, "Wrong win count.");
            Check(game.WinMessage.Contains(game.ElapsedText) && game.WinMessage.Contains($"ruchy: {game.MoveCount}"), "Win result missing.");
            var finalTime = game.ElapsedTime;
            Pump(1150);
            Check(game.ElapsedTime == finalTime, "Clock changed after winning.");
            game.DismissWinMessageCommand.Execute(null);
            Check(!game.IsWinMessageVisible && game.IsGameWon, "Dismiss changed game state.");
            game.NewGameCommand.Execute(null);
            Check(!game.IsGameWon && !game.IsWinMessageVisible && game.MoveCount == 0, "Cannot restart after win.");
        }
    }

    private static IEnumerable<T> Children<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T result) yield return result;
            foreach (var nested in Children<T>(child)) yield return nested;
        }
    }

    private static void Execute(Button button)
    {
        Check(button.IsEnabled && button.Command != null, "Button disabled or missing command.");
        button.Command!.Execute(button.CommandParameter);
        Pump();
    }

    private static void SaveImage(Window window, string name)
    {
        var root = (FrameworkElement)window.Content;
        var image = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth), (int)Math.Ceiling(root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            var bounds = new Rect(0, 0, root.ActualWidth, root.ActualHeight);
            context.DrawRectangle(window.Background, null, bounds);
            context.DrawRectangle(new VisualBrush(root), null, bounds);
        }
        image.Render(drawing);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        string folder = Path.Combine(AppContext.BaseDirectory, "screenshots");
        Directory.CreateDirectory(folder);
        using var output = File.Create(Path.Combine(folder, name + ".png"));
        encoder.Save(output);
    }

    private static void ViewBindings()
    {
        var errors = new StringWriter();
        var listener = new TextWriterTraceListener(errors);
        PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var window = new MainWindow();
        try
        {
            window.Show();
            Pump(100);
            var game = (GameViewModel)window.DataContext;
            var combo = (ComboBox)window.FindName("DifficultyPicker");
            var board = (ItemsControl)window.FindName("Board");
            var newGame = Children<Button>(window).Single(b => b.Command == game.NewGameCommand);
            foreach (var difficulty in game.Difficulties)
            {
                var previousCards = game.Cards.ToArray();
                combo.SelectedItem = difficulty;
                Pump();
                Check(game.SelectedDifficulty == difficulty, "ComboBox did not update ViewModel.");
                Check(game.Cards.SequenceEqual(previousCards), "Selection must wait for New Game.");
                Execute(newGame);
                var grid = Children<UniformGrid>(board).Single();
                var buttons = Children<Button>(board).ToArray();
                Check(grid.Rows == difficulty.Rows && grid.Columns == difficulty.Columns, "UniformGrid bindings failed.");
                Check(buttons.Length == difficulty.PairCount * 2 && buttons.All(b => Equals(b.Content, "?") && b.IsEnabled), "Hidden card template failed.");
                Check(buttons.All(b => b.Command == game.FlipCardCommand && b.CommandParameter == b.DataContext), "Card command binding failed.");
                SaveImage(window, $"board-{game.Rows}x{game.Columns}");
                var first = buttons[0];
                var firstCard = (CardModel)first.DataContext;
                Execute(first);
                Check(Equals(first.Content, firstCard.Symbol) && !first.IsEnabled, "Flipped template failed.");
                var mate = buttons.Single(b => b.DataContext is CardModel c && c != firstCard && c.Id == firstCard.Id);
                Execute(mate);
                Check(!mate.IsEnabled && firstCard.IsMatched, "Matched template failed.");
                Check(((SolidColorBrush)first.Background).Color == (Color)ColorConverter.ConvertFromString("#DFF2E5"), "Matched color failed.");
                foreach (var pair in game.Cards.Where(c => !c.IsMatched).GroupBy(c => c.Id).ToArray())
                    foreach (var card in pair)
                        Execute(buttons.Single(b => b.DataContext == card));
                Check(game.IsWinMessageVisible && Children<TextBlock>(window).Any(t => t.IsVisible && t.Text == game.WinMessage), "Win panel not displayed.");
                SaveImage(window, $"win-{game.Rows}x{game.Columns}");
                Execute(Children<Button>(window).Single(b => b.Command == game.DismissWinMessageCommand));
                Check(!game.IsWinMessageVisible, "Dismiss button binding failed.");
                Execute(newGame);
                window.Width = window.MinWidth;
                window.Height = window.MinHeight;
                window.UpdateLayout();
                Pump();
                var resized = Children<Button>(board).ToArray();
                Check(resized.All(b => b.ActualWidth > 30 && b.ActualHeight > 30), "Cards collapsed on resize.");
                Check(resized.All(b => Math.Abs(b.ActualWidth - resized[0].ActualWidth) < 1 && Math.Abs(b.ActualHeight - resized[0].ActualHeight) < 1), "Cards are not equally sized.");
                SaveImage(window, $"minimum-{game.Rows}x{game.Columns}");
                window.Width = 900;
                window.Height = 680;
                Pump();
            }
            listener.Flush();
            Check(string.IsNullOrWhiteSpace(errors.ToString()), "XAML binding errors: " + errors);
        }
        finally
        {
            window.Close();
            PresentationTraceSources.DataBindingSource.Listeners.Remove(listener);
            listener.Dispose();
        }
    }
}
