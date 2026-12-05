using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.Spider;

/// <summary>Spider's placement rules as pure functions, plus its fixed sizes and scoring.</summary>
public static class SpiderRules
{
    public const int TableauCount = 10;
    public const int FoundationCount = 8;

    /// <summary>Cards a stock deal puts out: one per column.</summary>
    public const int DealSize = TableauCount;

    /// <summary>Cards dealt to the columns at the start; the rest form the stock.</summary>
    public const int InitialTableauCards = 54;

    /// <summary>A completed run: King down to Ace of one suit.</summary>
    public const int RunLength = 13;

    public const int StartingScore = 500;
    public const int MovePenalty = -1;
    public const int CompletedRunBonus = 100;

    /// <summary>Any card goes into an empty column, or onto a card one rank higher of any suit.</summary>
    public static bool CanPlaceOnTableau(Card card, Card? top) =>
        top is not { } t || card.Rank == t.Rank - 1;

    /// <summary>Whether <paramref name="card"/> sits on its natural parent: one rank higher and the same suit.</summary>
    public static bool BuildsDownInSuit(Card card, Card parent) =>
        card.Suit == parent.Suit && card.Rank == parent.Rank - 1;

    /// <summary>
    /// Whether the cards from <paramref name="start"/> to the top may move together: all face up and
    /// descending one rank at a time in a single suit.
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

            if (i > start && !BuildsDownInSuit(cards[i].Card, cards[i - 1].Card))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether the top 13 cards are a complete King-to-Ace run of one suit, all face up.</summary>
    public static bool HasCompleteRunOnTop(IReadOnlyList<PileCard> cards)
    {
        int start = cards.Count - RunLength;
        return start >= 0 && cards[start].Card.Rank == Rank.King && IsMovableRun(cards, start);
    }

    /// <summary>Whether the card at <paramref name="index"/> sits on a face-up card one rank higher of its own suit.</summary>
    public static bool SitsOnSameSuitParent(IReadOnlyList<PileCard> cards, int index) =>
        index > 0 && cards[index - 1].IsFaceUp && BuildsDownInSuit(cards[index].Card, cards[index - 1].Card);
}
