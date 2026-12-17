using System.Windows;

namespace MemoryGame.Views;

public partial class ProfileWindow : Window
{
    public ProfileWindow()
    {
        InitializeComponent();
    }

    private void SelectProfile_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
