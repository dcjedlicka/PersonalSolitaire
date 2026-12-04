namespace PersonalSolitaire.Core.Cards;

/// <summary>The four suits of a standard deck.</summary>
public enum Suit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades,
}

public static class SuitExtensions
{
    /// <summary>Hearts and diamonds are red; clubs and spades are black.</summary>
    public static CardColor Color(this Suit suit) => suit switch
    {
        Suit.Hearts or Suit.Diamonds => CardColor.Red,
        Suit.Clubs or Suit.Spades => CardColor.Black,
        _ => throw new ArgumentOutOfRangeException(nameof(suit), suit, null),
    };

    /// <summary>The suit's symbol: ♣ ♦ ♥ ♠.</summary>
    public static char Symbol(this Suit suit) => suit switch
    {
        Suit.Clubs => '♣',
        Suit.Diamonds => '♦',
        Suit.Hearts => '♥',
        Suit.Spades => '♠',
        _ => throw new ArgumentOutOfRangeException(nameof(suit), suit, null),
    };
}
