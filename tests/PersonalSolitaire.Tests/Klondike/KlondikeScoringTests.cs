using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikeScoringTests
{
    [Fact]
    public void Waste_to_tableau_scores_5()
    {
        var game = new KlondikeBuilder().Waste("QH").Tableau(0, "KS").Build();

        game.TryMove(PileId.Waste, 1, PileId.Tableau(0));

        Assert.Equal(5, game.Score);
    }

    [Fact]
    public void Waste_to_foundation_scores_10()
    {
        var game = new KlondikeBuilder().Waste("AH").Build();

        game.TryMove(PileId.Waste, 1, PileId.Foundation(0));

        Assert.Equal(10, game.Score);
    }

    [Fact]
    public void Tableau_to_foundation_scores_10_plus_5_for_turning_a_card_over()
    {
        var game = new KlondikeBuilder().Tableau(0, "-5C", "AH").Tableau(1, "AS").Build();

        game.TryMove(PileId.Tableau(1), 1, PileId.Foundation(1));
        Assert.Equal(10, game.Score);

        game.TryMove(PileId.Tableau(0), 1, PileId.Foundation(0));
        Assert.Equal(25, game.Score);
    }

    [Fact]
    public void Tableau_to_tableau_scores_nothing_without_a_flip()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH").Build();

        game.TryMove(PileId.Tableau(1), 1, PileId.Tableau(0));

        Assert.Equal(0, game.Score);
    }

    [Fact]
    public void Foundation_to_tableau_costs_15()
    {
        var game = new KlondikeBuilder()
            .Waste("AH")
            .Tableau(0, "-5C", "2H")
            .Tableau(1, "3S")
            .Build();

        game.TryMove(PileId.Waste, 1, PileId.Foundation(0));     // +10
        game.TryMove(PileId.Tableau(0), 1, PileId.Foundation(0)); // +10, +5 flip
        Assert.Equal(25, game.Score);

        game.TryMove(PileId.Foundation(0), 1, PileId.Tableau(1)); // -15
        Assert.Equal(10, game.Score);
    }

    [Fact]
    public void Recycling_in_draw_one_costs_100_but_never_below_zero()
    {
        var game = new KlondikeBuilder().Waste("5C", "AH").Build();

        game.TryMove(PileId.Waste, 1, PileId.Foundation(0)); // +10
        game.TryActivate(PileId.Stock);                       // recycle, -100

        Assert.Equal(0, game.Score);
    }

    [Fact]
    public void Recycling_in_draw_three_is_free()
    {
        var game = new KlondikeBuilder().Waste("5C", "AH").Build(new KlondikeOptions(DrawCount: 3));

        game.TryMove(PileId.Waste, 1, PileId.Foundation(0));
        game.TryActivate(PileId.Stock);

        Assert.Equal(10, game.Score);
    }

    [Fact]
    public void No_scoring_mode_keeps_score_at_zero()
    {
        var game = new KlondikeBuilder().Waste("AH").Build(new KlondikeOptions(Scoring: ScoringMode.None));

        game.TryMove(PileId.Waste, 1, PileId.Foundation(0));

        Assert.Equal(0, game.Score);
    }

    [Theory]
    [InlineData(PileKind.Waste, PileKind.Tableau, 5)]
    [InlineData(PileKind.Waste, PileKind.Foundation, 10)]
    [InlineData(PileKind.Tableau, PileKind.Foundation, 10)]
    [InlineData(PileKind.Foundation, PileKind.Tableau, -15)]
    [InlineData(PileKind.Tableau, PileKind.Tableau, 0)]
    public void Move_score_table(PileKind from, PileKind to, int expected)
    {
        Assert.Equal(expected, KlondikeScoring.ForMove(from, to));
    }
}
