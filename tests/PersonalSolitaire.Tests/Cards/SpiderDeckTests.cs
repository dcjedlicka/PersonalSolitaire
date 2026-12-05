using PersonalSolitaire.Core.Cards;

namespace PersonalSolitaire.Tests.Cards;

public class SpiderDeckTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void Spider_deck_has_104_distinct_cards(int suitCount)
    {
        var deck = Deck.CreateSpider(suitCount);

        Assert.Equal(Deck.SpiderSize, deck.Length);
        Assert.Equal(104, deck.Distinct().Count());
    }

    [Theory]
    [InlineData(1, new[] { Suit.Spades })]
    [InlineData(2, new[] { Suit.Spades, Suit.Hearts })]
    [InlineData(4, new[] { Suit.Clubs, Suit.Diamonds, Suit.Hearts, Suit.Spades })]
    public void Spider_deck_uses_the_right_suits_in_full_sets(int suitCount, Suit[] suits)
    {
        var deck = Deck.CreateSpider(suitCount);
        int setsPerSuit = 8 / suitCount;

        Assert.Equal(suits.ToHashSet(), deck.Select(c => c.Suit).ToHashSet());
        foreach (var suit in suits)
        {
            foreach (var rank in Enum.GetValues<Rank>())
            {
                var copies = deck.Where(c => c.Suit == suit && c.Rank == rank).Select(c => (int)c.Copy).Order();
                Assert.Equal(Enumerable.Range(0, setsPerSuit), copies);
            }
        }
    }

    [Fact]
    public void Spider_deck_is_ordered_by_copy_then_suit_then_rank()
    {
        var deck = Deck.CreateSpider(2);

        Assert.Equal(new Card(Suit.Spades, Rank.Ace), deck[0]);
        Assert.Equal(new Card(Suit.Spades, Rank.King), deck[12]);
        Assert.Equal(new Card(Suit.Hearts, Rank.Ace), deck[13]);
        Assert.Equal(new Card(Suit.Spades, Rank.Ace) { Copy = 1 }, deck[26]);
        Assert.Equal(new Card(Suit.Hearts, Rank.King) { Copy = 3 }, deck[103]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(5)]
    public void Spider_deck_rejects_other_suit_counts(int suitCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Deck.CreateSpider(suitCount));
    }

    [Fact]
    public void Shuffled_spider_deck_is_a_permutation()
    {
        var shuffled = Deck.CreateSpiderShuffled(4, 12345);

        Assert.Equal(Deck.CreateSpider(4).ToHashSet(), shuffled.ToHashSet());
        Assert.NotEqual(Deck.CreateSpider(4), shuffled);
    }

    [Fact]
    public void Same_seed_gives_same_spider_order()
    {
        Assert.Equal(Deck.CreateSpiderShuffled(2, 42), Deck.CreateSpiderShuffled(2, 42));
        Assert.NotEqual(Deck.CreateSpiderShuffled(2, 1), Deck.CreateSpiderShuffled(2, 2));
    }

    [Theory]
    [InlineData(1, new[] { "6♠#2", "7♠#6", "J♠#0", "8♠#0", "K♠#3" })]
    [InlineData(2, new[] { "6♠#1", "7♠#3", "J♠#0", "8♠#0", "K♥#1" })]
    [InlineData(4, new[] { "6♥#0", "7♥#1", "J♣#0", "8♣#0", "K♠#0" })]
    public void Spider_deal_numbers_are_stable_across_versions(int suitCount, string[] expectedTop5)
    {
        // Pins the exact order for seed 1 at each suit count. If this fails, saved or shared Spider deal
        // numbers would produce different deals, so only update it on purpose.
        var top = Deck.CreateSpiderShuffled(suitCount, 1).Take(5).Select(c => $"{c}#{c.Copy}");

        Assert.Equal(expectedTop5, top);
    }

    [Fact]
    public void Copies_are_distinct_but_look_the_same()
    {
        var first = new Card(Suit.Spades, Rank.King);
        var second = first with { Copy = 1 };

        Assert.NotEqual(first, second);
        Assert.Equal(first.ToString(), second.ToString());
        Assert.Equal(first.Color, second.Color);
    }

    [Fact]
    public void Single_deck_cards_have_copy_zero()
    {
        Assert.All(Deck.CreateStandard(), c => Assert.Equal(0, c.Copy));
        Assert.Equal(new Card(Suit.Hearts, Rank.Queen), Deck.CreateStandard().Single(c => c.Suit == Suit.Hearts && c.Rank == Rank.Queen));
    }
}
