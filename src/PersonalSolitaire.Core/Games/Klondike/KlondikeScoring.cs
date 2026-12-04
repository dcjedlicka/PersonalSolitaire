using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.Klondike;

/// <summary>Standard (Windows-style) Klondike scoring. The game keeps the total at 0 or above.</summary>
public static class KlondikeScoring
{
    public const int WasteToTableau = 5;
    public const int WasteToFoundation = 10;
    public const int TableauToFoundation = 10;
    public const int TurnOverTableauCard = 5;
    public const int FoundationToTableau = -15;
    public const int RecycleWasteDrawOne = -100;

    public static int ForMove(PileKind from, PileKind to) => (from, to) switch
    {
        (PileKind.Waste, PileKind.Tableau) => WasteToTableau,
        (PileKind.Waste, PileKind.Foundation) => WasteToFoundation,
        (PileKind.Tableau, PileKind.Foundation) => TableauToFoundation,
        (PileKind.Foundation, PileKind.Tableau) => FoundationToTableau,
        _ => 0,
    };

    /// <summary>Turning the waste back into the stock costs points only in Draw 1.</summary>
    public static int ForRecycle(int drawCount) => drawCount == 1 ? RecycleWasteDrawOne : 0;
}
