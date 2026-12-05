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

    /// <summary>The number of cards in a Spider deck: two decks' worth.</summary>
    public const int SpiderSize = 2 * StandardSize;

    /// <summary>
    /// The suits a Spider deck of <paramref name="suitCount"/> suits uses: Spades for 1; Spades and Hearts
    /// for 2; all four (in <see cref="Suit"/> order) for 4.
    /// </summary>
    public static IReadOnlyList<Suit> SpiderSuits(int suitCount) => suitCount switch
    {
        1 => [Suit.Spades],
        2 => [Suit.Spades, Suit.Hearts],
        4 => Enum.GetValues<Suit>(),
        _ => throw new ArgumentOutOfRangeException(nameof(suitCount), suitCount, "Spider uses 1, 2 or 4 suits."),
    };

    /// <summary>
    /// A new, unshuffled 104-card Spider deck of <paramref name="suitCount"/> suits (1, 2 or 4): as many
    /// Ace-to-King sets of each suit as make 104 cards. Ordered by copy, then suit, then rank. Each card's
    /// <see cref="Card.Copy"/> numbers its set, so every card is distinct.
    /// </summary>
    public static Card[] CreateSpider(int suitCount)
    {
        var suits = SpiderSuits(suitCount);
        int setsPerSuit = SpiderSize / (suits.Count * 13);
        var cards = new Card[SpiderSize];
        int i = 0;
        for (int copy = 0; copy < setsPerSuit; copy++)
        {
            foreach (Suit suit in suits)
            {
                foreach (Rank rank in Enum.GetValues<Rank>())
                {
                    cards[i++] = new Card(suit, rank) { Copy = (byte)copy };
                }
            }
        }

        return cards;
    }

    /// <summary>A Spider deck shuffled with <paramref name="seed"/>. The same suit count and seed always give the same order.</summary>
    public static Card[] CreateSpiderShuffled(int suitCount, int seed)
    {
        var cards = CreateSpider(suitCount);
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
