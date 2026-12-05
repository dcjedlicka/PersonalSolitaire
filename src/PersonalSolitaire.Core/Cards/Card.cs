namespace PersonalSolitaire.Core.Cards;

/// <summary>
/// An immutable playing card. Whether it is face up is a property of where it sits,
/// so it is tracked by the pile, not the card.
/// </summary>
public readonly record struct Card(Suit Suit, Rank Rank)
{
    /// <summary>
    /// Tells apart cards with the same suit and rank in multi-deck games (Spider), so every card on the
    /// board is a distinct value. Always 0 in single-deck games. Rules never look at it; it takes part in
    /// equality only so that copies stay distinct.
    /// </summary>
    public byte Copy { get; init; }

    public CardColor Color => Suit.Color();

    /// <summary>A short label such as "Q♥" or "10♠".</summary>
    public override string ToString() => $"{Rank.ShortName()}{Suit.Symbol()}";
}
