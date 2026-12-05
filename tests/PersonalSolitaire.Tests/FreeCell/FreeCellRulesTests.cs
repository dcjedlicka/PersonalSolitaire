using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.FreeCell;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.FreeCell;

public class FreeCellRulesTests
{
    [Theory]
    [InlineData("KS")]
    [InlineData("5H")]
    [InlineData("AC")]
    public void Any_card_starts_an_empty_column(string card) =>
        Assert.True(FreeCellRules.CanPlaceOnTableau(Parse(card), null));

    [Theory]
    [InlineData("9H", "10S", true)]
    [InlineData("9C", "10S", false)]
    [InlineData("8H", "10S", false)]
    [InlineData("10H", "9S", false)]
    public void Columns_build_down_in_alternating_colors(string card, string top, bool expected) =>
        Assert.Equal(expected, FreeCellRules.CanPlaceOnTableau(Parse(card), Parse(top)));

    [Theory]
    [InlineData(0, 0, false, 1)]
    [InlineData(1, 0, false, 2)]
    [InlineData(4, 0, false, 5)]
    [InlineData(0, 1, false, 2)]
    [InlineData(2, 1, false, 6)]
    [InlineData(4, 2, false, 20)]
    [InlineData(3, 1, true, 4)]
    [InlineData(1, 2, true, 4)]
    [InlineData(0, 1, true, 1)]
    public void Max_movable_cards_follows_the_supermove_formula(int cells, int columns, bool toEmpty, int expected) =>
        Assert.Equal(expected, FreeCellRules.MaxMovableCards(cells, columns, toEmpty));

    [Fact]
    public void Aces_and_twos_are_always_safe_when_they_fit()
    {
        Assert.True(FreeCellRules.IsSafeToAutoPlay(Parse("AH"), _ => 0));
        Assert.True(FreeCellRules.IsSafeToAutoPlay(Parse("2H"), s => s == Suit.Hearts ? 1 : 0));
    }

    [Fact]
    public void A_card_that_does_not_fit_is_not_safe() =>
        Assert.False(FreeCellRules.IsSafeToAutoPlay(Parse("3H"), _ => 1));

    [Fact]
    public void A_card_is_safe_once_both_opposite_color_foundations_are_one_below_it()
    {
        // 5H fits on 4H. Black 4s are home, so no black 4 could need the 5H.
        int Ranks(Suit s) => s switch { Suit.Hearts => 4, Suit.Clubs => 4, Suit.Spades => 4, _ => 0 };
        Assert.True(FreeCellRules.IsSafeToAutoPlay(Parse("5H"), Ranks));
    }

    [Fact]
    public void A_card_is_not_safe_while_an_opposite_color_card_could_still_need_it()
    {
        // The 4S is still in play and could go on the 5H.
        int Ranks(Suit s) => s switch { Suit.Hearts => 4, Suit.Clubs => 4, Suit.Spades => 3, _ => 0 };
        Assert.False(FreeCellRules.IsSafeToAutoPlay(Parse("5H"), Ranks));
    }
}
