using System.Windows;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;
using PersonalSolitaire.ViewModels;

namespace PersonalSolitaire;

/// <summary>Composition root: loads settings and statistics, builds the navigator, the menu and the main window.</summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settings = new SettingsService(new JsonFileStore<AppSettings>(AppPaths.File("settings.json")));
        var statistics = new StatisticsService(new JsonFileStore<StatisticsData>(AppPaths.File("statistics.json")));
        var services = new AppServices(settings, statistics);

        var navigator = new Navigator();
        var menu = new MenuViewModel(navigator, GameTiles.CreateAll(services), exit: Shutdown, settings);
        navigator.SetMenu(menu);
        navigator.ShowMenu();

        var window = new MainWindow { DataContext = new MainViewModel(navigator) };
        WindowPlacementHelper.Apply(window, settings.Current.Window);
        window.Closing += (_, _) =>
        {
            settings.Current.Window = WindowPlacementHelper.Capture(window);
            settings.Save();
        };

        MainWindow = window;
        window.Show();
    }
}
