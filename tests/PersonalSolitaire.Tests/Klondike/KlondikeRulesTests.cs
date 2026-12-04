using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikeRulesTests
{
    [Theory]
    [InlineData("AH", null, true)]
    [InlineData("2H", null, false)]
    [InlineData("2H", "AH", true)]
    [InlineData("2D", "AH", false)]
    [InlineData("3H", "AH", false)]
    [InlineData("AH", "AH", false)]
    public void Foundation_builds_up_by_suit_from_ace(string card, string? top, bool expected)
    {
        Assert.Equal(expected, KlondikeRules.CanPlaceOnFoundation(Parse(card), top is null ? null : Parse(top)));
    }

    [Theory]
    [InlineData("KH", null, true)]
    [InlineData("QH", null, false)]
    [InlineData("QH", "KS", true)]
    [InlineData("QD", "KC", true)]
    [InlineData("QH", "KD", false)]
    [InlineData("JH", "KS", false)]
    [InlineData("KH", "QS", false)]
    public void Tableau_builds_down_in_alternating_colors(string card, string? top, bool expected)
    {
        Assert.Equal(expected, KlondikeRules.CanPlaceOnTableau(Parse(card), top is null ? null : Parse(top)));
    }

    [Fact]
    public void Movable_run_must_alternate_and_descend()
    {
        PileCard[] good = [Up("KS"), Up("QH"), Up("JC")];
        PileCard[] sameColor = [Up("KS"), Up("QH"), Up("JH")];

        Assert.True(KlondikeRules.IsMovableRun(good, 0));
        Assert.True(KlondikeRules.IsMovableRun(good, 2));
        Assert.False(KlondikeRules.IsMovableRun(sameColor, 0));
        Assert.True(KlondikeRules.IsMovableRun(sameColor, 2));
    }

    [Fact]
    public void Movable_run_cannot_include_face_down_cards()
    {
        PileCard[] cards = [ParsePileCard("-KS", true), Up("QH")];

        Assert.False(KlondikeRules.IsMovableRun(cards, 0));
        Assert.True(KlondikeRules.IsMovableRun(cards, 1));
    }

    [Fact]
    public void Movable_run_rejects_out_of_range_start()
    {
        PileCard[] cards = [Up("KS")];

        Assert.False(KlondikeRules.IsMovableRun(cards, 1));
        Assert.False(KlondikeRules.IsMovableRun(cards, -1));
        Assert.False(KlondikeRules.IsMovableRun([], 0));
    }

    private static PileCard Up(string card) => new(Parse(card), IsFaceUp: true);
}
