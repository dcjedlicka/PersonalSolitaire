using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games;

/// <summary>
/// A suggestion for the player: either a card move, or clicking a pile (such as drawing from
/// Klondike's stock). Exactly one of <see cref="Move"/> and <see cref="PileToActivate"/> is set.
/// </summary>
public sealed record Hint
{
    private Hint(Move? move, PileId? pileToActivate)
    {
        Move = move;
        PileToActivate = pileToActivate;
    }

    public Move? Move { get; }

    public PileId? PileToActivate { get; }

    public static Hint ForMove(Move move) => new(move, null);

    public static Hint ForActivate(PileId pile) => new(null, pile);
}
