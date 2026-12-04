namespace PersonalSolitaire.Core.Cards;

/// <summary>Creates and shuffles decks of cards.</summary>
public static class Deck
{
    public const int StandardSize = 52;

    /// <summary>A new, unshuffled 52-card deck, ordered by suit (Clubs, Diamonds, Hearts, Spades) then rank (Ace to King).</summary>
    public static Card[] CreateStandard()
    {
        var cards = new Card[StandardSize];
        int i = 0;
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            foreach (Rank rank in Enum.GetValues<Rank>())
            {
                cards[i++] = new Card(suit, rank);
            }
        }
        return cards;
    }

    /// <summary>A standard deck shuffled with <paramref name="seed"/>. The same seed always gives the same order.</summary>
    public static Card[] CreateShuffled(int seed)
    {
        var cards = CreateStandard();
        Shuffle(cards, seed);
        return cards;
    }

    /// <summary>Shuffles <paramref name="items"/> in place (Fisher–Yates), deterministically for a given seed.</summary>
    public static void Shuffle<T>(IList<T> items, int seed)
    {
        ArgumentNullException.ThrowIfNull(items);

        var random = new DeckRandom(seed);
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = random.NextInt(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    /// <summary>Picks a new random seed (deal number) for a fresh game.</summary>
    public static int NewSeed() => Random.Shared.Next();
}
