using PersonalSolitaire.Core.Cards;

namespace PersonalSolitaire.Tests.Cards;

public class DeckTests
{
    [Fact]
    public void Standard_deck_has_every_suit_and_rank_exactly_once()
    {
        var deck = Deck.CreateStandard();

        Assert.Equal(Deck.StandardSize, deck.Length);
        Assert.Equal(52, deck.Distinct().Count());
        foreach (var suit in Enum.GetValues<Suit>())
        {
            Assert.Equal(13, deck.Count(c => c.Suit == suit));
        }
    }

    [Fact]
    public void Standard_deck_is_ordered_by_suit_then_rank()
    {
        var deck = Deck.CreateStandard();

        Assert.Equal(new Card(Suit.Clubs, Rank.Ace), deck[0]);
        Assert.Equal(new Card(Suit.Clubs, Rank.King), deck[12]);
        Assert.Equal(new Card(Suit.Diamonds, Rank.Ace), deck[13]);
        Assert.Equal(new Card(Suit.Spades, Rank.King), deck[51]);
    }

    [Fact]
    public void Shuffled_deck_is_a_permutation_of_the_standard_deck()
    {
        var shuffled = Deck.CreateShuffled(12345);

        Assert.Equal(52, shuffled.Length);
        Assert.Equal(Deck.CreateStandard().ToHashSet(), shuffled.ToHashSet());
    }

    [Fact]
    public void Same_seed_gives_same_order()
    {
        Assert.Equal(Deck.CreateShuffled(42), Deck.CreateShuffled(42));
    }

    [Fact]
    public void Different_seeds_give_different_orders()
    {
        Assert.NotEqual(Deck.CreateShuffled(1), Deck.CreateShuffled(2));
    }

    [Fact]
    public void Shuffle_actually_changes_the_order()
    {
        Assert.NotEqual(Deck.CreateStandard(), Deck.CreateShuffled(7));
    }

    [Fact]
    public void Deal_numbers_are_stable_across_versions()
    {
        // Pins the exact order for one seed. If this fails, saved or shared deal numbers would
        // produce different deals, so only update it on purpose.
        var top = Deck.CreateShuffled(1).Take(5).Select(c => c.ToString());

        Assert.Equal(GoldenSeed1Top5, top);
    }

    private static readonly string[] GoldenSeed1Top5 = ["7♦", "9♣", "4♦", "8♥", "8♦"];

    [Fact]
    public void Every_card_can_land_on_top()
    {
        // Loose uniformity check: over many seeds, each card appears first at least once.
        var seen = new HashSet<Card>();
        for (int seed = 0; seed < 2000; seed++)
        {
            seen.Add(Deck.CreateShuffled(seed)[0]);
        }

        Assert.Equal(52, seen.Count);
    }

    [Fact]
    public void Shuffle_handles_empty_and_single_item_lists()
    {
        var empty = new List<int>();
        var single = new List<int> { 9 };

        Deck.Shuffle(empty, 3);
        Deck.Shuffle(single, 3);

        Assert.Empty(empty);
        Assert.Equal([9], single);
    }
}
