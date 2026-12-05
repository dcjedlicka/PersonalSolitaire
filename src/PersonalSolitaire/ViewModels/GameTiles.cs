using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// Maps each game in <see cref="GameCatalog"/> to its menu tile. To add a game: add its definition
/// to the catalog, a tile view model, a game view model and view, and register the tile here.
/// </summary>
public static class GameTiles
{
    private static readonly Dictionary<string, Func<AppServices?, GameTileViewModel>> Factories = new()
    {
        [GameCatalog.Klondike.Id] = services => new KlondikeTileViewModel(services),
        [GameCatalog.FreeCell.Id] = services => new FreeCellTileViewModel(services),
        [GameCatalog.Spider.Id] = services => new SpiderTileViewModel(services),
    };

    /// <summary>One tile per catalog game that has a screen, in catalog order.</summary>
    public static IReadOnlyList<GameTileViewModel> CreateAll(AppServices? services = null) =>
    [
        .. GameCatalog.All
            .Where(d => Factories.ContainsKey(d.Id))
            .Select(d => Factories[d.Id](services)),
    ];
}
