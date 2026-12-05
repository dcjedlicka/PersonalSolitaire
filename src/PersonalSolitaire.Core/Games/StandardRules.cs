using PersonalSolitaire.Core.Cards;

namespace PersonalSolitaire.Core.Games;

/// <summary>Card-placement rules shared by several variants.</summary>
public static class StandardRules
{
    /// <summary>Foundations build up by suit: an Ace on an empty foundation, then the next rank of the same suit.</summary>
    public static bool CanPlaceOnFoundation(Card card, Card? top) =>
        top is not { } t
            ? card.Rank == Rank.Ace
            : card.Suit == t.Suit && card.Rank == t.Rank + 1;

    /// <summary>Whether <paramref name="card"/> goes on <paramref name="parent"/> when building down in alternating colors.</summary>
    public static bool BuildsDownAlternating(Card card, Card parent) =>
        card.Color != parent.Color && card.Rank == parent.Rank - 1;
}
