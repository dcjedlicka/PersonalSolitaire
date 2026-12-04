using PersonalSolitaire.Core.Cards;

namespace PersonalSolitaire.Tests.Cards;

public class CardTests
{
    [Theory]
    [InlineData(Suit.Hearts, CardColor.Red)]
    [InlineData(Suit.Diamonds, CardColor.Red)]
    [InlineData(Suit.Clubs, CardColor.Black)]
    [InlineData(Suit.Spades, CardColor.Black)]
    public void Suit_has_expected_color(Suit suit, CardColor expected)
    {
        Assert.Equal(expected, suit.Color());
        Assert.Equal(expected, new Card(suit, Rank.Seven).Color);
    }

    [Fact]
    public void Ranks_run_from_ace_1_to_king_13()
    {
        var ranks = Enum.GetValues<Rank>();

        Assert.Equal(13, ranks.Length);
        Assert.Equal(Enumerable.Range(1, 13), ranks.Select(r => (int)r));
    }

    [Theory]
    [InlineData(Rank.Ace, "A")]
    [InlineData(Rank.Two, "2")]
    [InlineData(Rank.Ten, "10")]
    [InlineData(Rank.Jack, "J")]
    [InlineData(Rank.Queen, "Q")]
    [InlineData(Rank.King, "K")]
    public void Rank_short_name(Rank rank, string expected)
    {
        Assert.Equal(expected, rank.ShortName());
    }

    [Theory]
    [InlineData(Suit.Hearts, Rank.Queen, "Q♥")]
    [InlineData(Suit.Spades, Rank.Ten, "10♠")]
    [InlineData(Suit.Clubs, Rank.Ace, "A♣")]
    [InlineData(Suit.Diamonds, Rank.Seven, "7♦")]
    public void ToString_is_rank_then_suit_symbol(Suit suit, Rank rank, string expected)
    {
        Assert.Equal(expected, new Card(suit, rank).ToString());
    }

    [Fact]
    public void Cards_with_same_suit_and_rank_are_equal()
    {
        Assert.Equal(new Card(Suit.Hearts, Rank.King), new Card(Suit.Hearts, Rank.King));
        Assert.NotEqual(new Card(Suit.Hearts, Rank.King), new Card(Suit.Diamonds, Rank.King));
    }
}
