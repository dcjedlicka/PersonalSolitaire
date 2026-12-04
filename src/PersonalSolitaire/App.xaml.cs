using System.Windows;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.ViewModels;

namespace PersonalSolitaire;

/// <summary>Composition root: builds the navigator, the menu and the main window.</summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var navigator = new Navigator();
        var menu = new MenuViewModel(navigator, GameTiles.CreateAll(), exit: Shutdown);
        navigator.SetMenu(menu);
        navigator.ShowMenu();

        MainWindow = new MainWindow { DataContext = new MainViewModel(navigator) };
        MainWindow.Show();
    }
}
