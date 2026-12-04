using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PersonalSolitaire.Navigation;

namespace PersonalSolitaire.ViewModels;

/// <summary>The start screen: pick a game, set its options, play.</summary>
public sealed partial class MenuViewModel : ObservableObject
{
    private readonly INavigator _navigator;
    private readonly Action _exit;

    public MenuViewModel(INavigator navigator, IReadOnlyList<GameTileViewModel> tiles, Action exit)
    {
        _navigator = navigator;
        _exit = exit;
        Tiles = tiles;
        SelectedTile = tiles.FirstOrDefault();
    }

    public IReadOnlyList<GameTileViewModel> Tiles { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PlayCommand))]
    public partial GameTileViewModel? SelectedTile { get; set; }

    private bool CanPlay => SelectedTile is not null;

    [RelayCommand(CanExecute = nameof(CanPlay))]
    private void Play()
    {
        if (SelectedTile is { } tile)
        {
            _navigator.NavigateTo(tile.CreateGame(_navigator));
        }
    }

    [RelayCommand]
    private void Exit() => _exit();
}
