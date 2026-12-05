using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.FreeCell;

/// <summary>The pure card-placement rules of FreeCell, independent of any game state.</summary>
public static class FreeCellRules
{
    public const int CellCount = 4;
    public const int FoundationCount = 4;
    public const int TableauCount = 8;

    /// <summary>Foundations build up by suit from Ace to King.</summary>
    public static bool CanPlaceOnFoundation(Card card, Card? top) => StandardRules.CanPlaceOnFoundation(card, top);

    /// <summary>Columns build down in alternating colors; any card may start an empty column.</summary>
    public static bool CanPlaceOnTableau(Card card, Card? top) =>
        top is not { } t || StandardRules.BuildsDownAlternating(card, t);

    /// <summary>Whether the cards from <paramref name="start"/> to the top form a descending, alternating-color run.</summary>
    public static bool IsMovableRun(IReadOnlyList<PileCard> cards, int start)
    {
        if (start < 0 || start >= cards.Count)
        {
            return false;
        }

        for (int i = start + 1; i < cards.Count; i++)
        {
            if (!StandardRules.BuildsDownAlternating(cards[i].Card, cards[i - 1].Card))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The longest run that can move at once: as many cards as could be moved one at a time using the
    /// empty free cells and empty columns as temporary space. An empty destination column can't also
    /// serve as temporary space, so it is left out of the count.
    /// </summary>
    public static int MaxMovableCards(int emptyCells, int emptyColumns, bool toEmptyColumn)
    {
        int usableColumns = toEmptyColumn ? Math.Max(0, emptyColumns - 1) : emptyColumns;
        return (1 + emptyCells) << usableColumns;
    }

    /// <summary>
    /// Whether a card that fits on its foundation can go there without any risk: no card still in play
    /// could ever need to be placed on it. True for Aces and Twos, and for any card whose two
    /// opposite-color foundations have reached at least one rank below it.
    /// </summary>
    /// <param name="foundationRank">The rank on top of each suit's foundation, 0 when it is empty.</param>
    public static bool IsSafeToAutoPlay(Card card, Func<Suit, int> foundationRank)
    {
        if (foundationRank(card.Suit) != (int)card.Rank - 1)
        {
            return false;
        }

        if (card.Rank <= Rank.Two)
        {
            return true;
        }

        return Enum.GetValues<Suit>()
            .Where(s => s.Color() != card.Color)
            .All(s => foundationRank(s) >= (int)card.Rank - 1);
    }

    /// <summary>Whether <paramref name="card"/> sits on the card it would naturally build on (so moving it gains nothing by itself).</summary>
    internal static bool SitsOnNaturalParent(IReadOnlyList<PileCard> cards, int index) =>
        index > 0 && StandardRules.BuildsDownAlternating(cards[index].Card, cards[index - 1].Card);
}
