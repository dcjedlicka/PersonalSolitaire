using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests;

/// <summary>
/// Short card notation for tests: rank (A, 2–10, J, Q, K) then suit letter (C, D, H, S),
/// e.g. "QH" or "10S". A leading '-' means face down, e.g. "-5C".
/// </summary>
internal static class TestCards
{
    public static Card Parse(string text)
    {
        Suit suit = text[^1] switch
        {
            'C' => Suit.Clubs,
            'D' => Suit.Diamonds,
            'H' => Suit.Hearts,
            'S' => Suit.Spades,
            _ => throw new FormatException($"Unknown suit in '{text}'."),
        };

        Rank rank = text[..^1] switch
        {
            "A" => Rank.Ace,
            "J" => Rank.Jack,
            "Q" => Rank.Queen,
            "K" => Rank.King,
            var number => (Rank)int.Parse(number),
        };

        return new Card(suit, rank);
    }

    public static PileCard ParsePileCard(string text, bool faceUpByDefault) =>
        text.StartsWith('-')
            ? new PileCard(Parse(text[1..]), IsFaceUp: false)
            : new PileCard(Parse(text), faceUpByDefault);
}
