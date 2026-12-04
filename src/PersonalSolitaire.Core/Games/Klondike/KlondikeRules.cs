using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.Klondike;

/// <summary>The pure card-placement rules of Klondike, independent of any game state.</summary>
public static class KlondikeRules
{
    public const int FoundationCount = 4;
    public const int TableauCount = 7;

    /// <summary>Foundations build up by suit: an Ace on an empty foundation, then the next rank of the same suit.</summary>
    public static bool CanPlaceOnFoundation(Card card, Card? top) =>
        top is not { } t
            ? card.Rank == Rank.Ace
            : card.Suit == t.Suit && card.Rank == t.Rank + 1;

    /// <summary>Tableau columns build down in alternating colors; only a King may start an empty column.</summary>
    public static bool CanPlaceOnTableau(Card card, Card? top) =>
        top is not { } t
            ? card.Rank == Rank.King
            : card.Color != t.Color && card.Rank == t.Rank - 1;

    /// <summary>
    /// Whether the cards from <paramref name="start"/> to the top are all face up and form a
    /// descending, alternating-color run, so they can move together.
    /// </summary>
    public static bool IsMovableRun(IReadOnlyList<PileCard> cards, int start)
    {
        if (start < 0 || start >= cards.Count)
        {
            return false;
        }

        for (int i = start; i < cards.Count; i++)
        {
            if (!cards[i].IsFaceUp)
            {
                return false;
            }

            if (i > start && !CanPlaceOnTableau(cards[i].Card, cards[i - 1].Card))
            {
                return false;
            }
        }

        return true;
    }
}
