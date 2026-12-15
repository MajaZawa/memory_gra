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

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is GameViewModel game)
            game.Dispose();
        base.OnClosed(e);
    }
}