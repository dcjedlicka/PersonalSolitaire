namespace PersonalSolitaire.Core.Games;

/// <summary>Every solitaire variant the app offers. The menu is built from <see cref="All"/>.</summary>
public static class GameCatalog
{
    public static GameDefinition Klondike { get; } = new(
        "klondike",
        "Klondike",
        "The classic. Build each suit from Ace to King, drawing from the stock and stacking the seven columns down in alternating colors.");

    public static IReadOnlyList<GameDefinition> All { get; } = [Klondike];

    public static GameDefinition? Find(string id) => All.FirstOrDefault(d => d.Id == id);
}
