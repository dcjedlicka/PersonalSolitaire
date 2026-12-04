using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Navigation;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// The Klondike game screen. For now (phase 3) it deals a game and shows a text dump of the piles;
/// the real board arrives in phase 4.
/// </summary>
public sealed partial class KlondikeViewModel : ObservableObject
{
    private readonly INavigator _navigator;

    public KlondikeViewModel(INavigator navigator, KlondikeOptions options)
    {
        _navigator = navigator;
        Options = options;
        Game = new KlondikeGame(Deck.NewSeed(), options);
    }

    public KlondikeOptions Options { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DealText), nameof(BoardText))]
    public partial KlondikeGame Game { get; private set; }

    public string Title => $"Klondike · Draw {Options.DrawCount}";

    public string DealText => $"Deal #{Game.Seed}";

    public string BoardText => Game.ToString();

    [RelayCommand]
    private void NewGame() => Game = new KlondikeGame(Deck.NewSeed(), Options);

    [RelayCommand]
    private void BackToMenu() => _navigator.ShowMenu();
}
