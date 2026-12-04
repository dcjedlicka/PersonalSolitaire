namespace PersonalSolitaire.Core.Cards;

/// <summary>
/// An immutable playing card. Whether it is face up is a property of where it sits,
/// so it is tracked by the pile, not the card.
/// </summary>
public readonly record struct Card(Suit Suit, Rank Rank)
{
    public CardColor Color => Suit.Color();

    /// <summary>A short label such as "Q♥" or "10♠".</summary>
    public override string ToString() => $"{Rank.ShortName()}{Suit.Symbol()}";
}
