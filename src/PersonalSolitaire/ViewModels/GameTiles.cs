using PersonalSolitaire.Core.Games;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// Maps each game in <see cref="GameCatalog"/> to its menu tile. To add a game: add its definition
/// to the catalog, a tile view model, a game view model and view, and register the tile here.
/// </summary>
public static class GameTiles
{
    private static readonly Dictionary<string, Func<GameTileViewModel>> Factories = new()
    {
        [GameCatalog.Klondike.Id] = () => new KlondikeTileViewModel(),
    };

    /// <summary>One tile per catalog game that has a screen, in catalog order.</summary>
    public static IReadOnlyList<GameTileViewModel> CreateAll() =>
    [
        .. GameCatalog.All
            .Where(d => Factories.ContainsKey(d.Id))
            .Select(d => Factories[d.Id]()),
    ];
}
