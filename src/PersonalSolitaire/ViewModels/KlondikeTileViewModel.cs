using CommunityToolkit.Mvvm.ComponentModel;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Navigation;

namespace PersonalSolitaire.ViewModels;

public sealed partial class KlondikeTileViewModel() : GameTileViewModel(GameCatalog.Klondike)
{
    [ObservableProperty]
    public partial bool DrawThree { get; set; }

    public KlondikeOptions Options => new(DrawCount: DrawThree ? 3 : 1);

    public override ObservableObject CreateGame(INavigator navigator) => new KlondikeViewModel(navigator, Options);
}
