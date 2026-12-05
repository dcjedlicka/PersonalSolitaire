using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

/// <summary>The start screen: pick a game, set its options, play. Remembers the last game played.</summary>
public sealed partial class MenuViewModel : ObservableObject
{
    private readonly INavigator _navigator;
    private readonly Action _exit;
    private readonly SettingsService? _settings;

    public MenuViewModel(INavigator navigator, IReadOnlyList<GameTileViewModel> tiles, Action exit, SettingsService? settings = null)
    {
        _navigator = navigator;
        _exit = exit;
        _settings = settings;
        Tiles = tiles;
        SelectedTile = tiles.FirstOrDefault(t => t.Definition.Id == settings?.Current.LastGameId) ?? tiles.FirstOrDefault();
    }

    public IReadOnlyList<GameTileViewModel> Tiles { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PlayCommand))]
    public partial GameTileViewModel? SelectedTile { get; set; }

    private bool CanPlay => SelectedTile is not null;

    [RelayCommand(CanExecute = nameof(CanPlay))]
    private void Play()
    {
        if (SelectedTile is not { } tile)
        {
            return;
        }

        if (_settings is not null && _settings.Current.LastGameId != tile.Definition.Id)
        {
            _settings.Current.LastGameId = tile.Definition.Id;
            _settings.Save();
        }

        _navigator.NavigateTo(tile.CreateGame(_navigator));
    }

    [RelayCommand]
    private void Exit() => _exit();
}
