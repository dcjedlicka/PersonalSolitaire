namespace PersonalSolitaire.Core.Cards;

/// <summary>Card ranks. The numeric values (Ace = 1 … King = 13) make "one higher / one lower" checks simple.</summary>
public enum Rank
{
    Ace = 1,
    Two,
    Three,
    Four,
    Five,
    Six,
    Seven,
    Eight,
    Nine,
    Ten,
    Jack,
    Queen,
    King,
}

public static class RankExtensions
{
    /// <summary>The short label shown in a card's corner: A, 2–10, J, Q, K.</summary>
    public static string ShortName(this Rank rank) => rank switch
    {
        Rank.Ace => "A",
        Rank.Jack => "J",
        Rank.Queen => "Q",
        Rank.King => "K",
        >= Rank.Two and <= Rank.Ten => ((int)rank).ToString(),
        _ => throw new ArgumentOutOfRangeException(nameof(rank), rank, null),
    };
}
