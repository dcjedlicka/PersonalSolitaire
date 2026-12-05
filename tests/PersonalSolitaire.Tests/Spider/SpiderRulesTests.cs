using PersonalSolitaire.Core.Games.Spider;
using PersonalSolitaire.Core.Piles;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.Spider;

public class SpiderRulesTests
{
    private static PileCard[] Column(params string[] cards) =>
        [.. cards.Select(c => ParsePileCard(c, faceUpByDefault: true))];

    [Theory]
    [InlineData("9H", "10S", true)]
    [InlineData("9H", "10H", true)]
    [InlineData("9H", "JS", false)]
    [InlineData("9H", "8S", false)]
    [InlineData("KS", "AS", false)]
    public void Builds_down_one_rank_in_any_suit(string card, string onto, bool expected)
    {
        Assert.Equal(expected, SpiderRules.CanPlaceOnTableau(Parse(card), Parse(onto)));
    }

    [Theory]
    [InlineData("KS")]
    [InlineData("AH")]
    [InlineData("7D")]
    public void Any_card_goes_into_an_empty_column(string card)
    {
        Assert.True(SpiderRules.CanPlaceOnTableau(Parse(card), null));
    }

    [Fact]
    public void A_same_suit_descending_run_is_movable()
    {
        var cards = Column("-3C", "9S", "8S", "7S");

        Assert.True(SpiderRules.IsMovableRun(cards, 1));
        Assert.True(SpiderRules.IsMovableRun(cards, 3));
    }

    [Fact]
    public void A_mixed_suit_run_is_movable_only_above_the_break()
    {
        var cards = Column("9H", "8S", "7S");

        Assert.False(SpiderRules.IsMovableRun(cards, 0));
        Assert.True(SpiderRules.IsMovableRun(cards, 1));
    }

    [Fact]
    public void Face_down_cards_and_out_of_range_indexes_are_not_movable()
    {
        var cards = Column("-9S", "8S");

        Assert.False(SpiderRules.IsMovableRun(cards, 0));
        Assert.False(SpiderRules.IsMovableRun(cards, -1));
        Assert.False(SpiderRules.IsMovableRun(cards, 2));
    }

    [Fact]
    public void A_gap_in_rank_breaks_a_run()
    {
        Assert.False(SpiderRules.IsMovableRun(Column("9S", "7S"), 0));
    }

    [Fact]
    public void King_to_ace_of_one_suit_is_a_complete_run()
    {
        Assert.True(SpiderRules.HasCompleteRunOnTop(Column(SpiderBuilder.Run('H', 13, 1))));
        Assert.True(SpiderRules.HasCompleteRunOnTop(Column(["-4C", "QD", .. SpiderBuilder.Run('H', 13, 1)])));
    }

    [Fact]
    public void Incomplete_or_mixed_runs_are_not_complete()
    {
        Assert.False(SpiderRules.HasCompleteRunOnTop(Column(SpiderBuilder.Run('H', 13, 2))));
        Assert.False(SpiderRules.HasCompleteRunOnTop(Column(SpiderBuilder.Run('H', 12, 1))));
        Assert.False(SpiderRules.HasCompleteRunOnTop(Column([.. SpiderBuilder.Run('H', 13, 2), "AS"])));
        Assert.False(SpiderRules.HasCompleteRunOnTop(Column(["-KH", .. SpiderBuilder.Run('H', 12, 1)])));
    }

    [Fact]
    public void Same_suit_parent_is_one_rank_higher_and_face_up()
    {
        var cards = Column("10H", "9H", "8S", "-9C", "8C");

        Assert.False(SpiderRules.SitsOnSameSuitParent(cards, 0));
        Assert.True(SpiderRules.SitsOnSameSuitParent(cards, 1));
        Assert.False(SpiderRules.SitsOnSameSuitParent(cards, 2));
        Assert.False(SpiderRules.SitsOnSameSuitParent(cards, 4));
    }
}
