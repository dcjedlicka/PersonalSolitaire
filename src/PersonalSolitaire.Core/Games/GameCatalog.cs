namespace PersonalSolitaire.Core.Games;

/// <summary>Every solitaire variant the app offers. The menu is built from <see cref="All"/>.</summary>
public static class GameCatalog
{
    public static GameDefinition Klondike { get; } = new(
        "klondike",
        "Klondike",
        "The classic. Build each suit from Ace to King, drawing from the stock and stacking the seven columns down in alternating colors.");

    public static GameDefinition FreeCell { get; } = new(
        "freecell",
        "FreeCell",
        "Every card is dealt face up. Use four free cells to untangle eight columns and build each suit from Ace to King.");

    public static GameDefinition Spider { get; } = new(
        "spider",
        "Spider",
        "Two decks, ten columns. Build runs from King down to Ace in one suit to clear them off the board. Choose 1, 2 or 4 suits.");

    public static IReadOnlyList<GameDefinition> All { get; } = [Klondike, FreeCell, Spider];

    public static GameDefinition? Find(string id) => All.FirstOrDefault(d => d.Id == id);
}
