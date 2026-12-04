using PersonalSolitaire.Core.Cards;

namespace PersonalSolitaire.Core.Piles;

/// <summary>A card as it sits in a pile: the card itself plus whether it is face up.</summary>
public readonly record struct PileCard(Card Card, bool IsFaceUp)
{
    /// <summary>"Q♥" when face up, "(Q♥)" when face down (useful when debugging).</summary>
    public override string ToString() => IsFaceUp ? Card.ToString() : $"({Card})";
}
