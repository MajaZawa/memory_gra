using System;
using System.Windows;
using MemoryGame.ViewModels;

namespace MemoryGame.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void ChangeProfile_Click(object sender, RoutedEventArgs e)
    {
        var profileWindow = new ProfileWindow
        {
            Owner = this,
            DataContext = DataContext
        };

        Hide();
        profileWindow.ShowDialog();
        Show();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is GameViewModel game)
            game.Dispose();
        base.OnClosed(e);
    }
}