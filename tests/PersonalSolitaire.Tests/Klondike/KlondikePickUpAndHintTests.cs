using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikePickUpAndHintTests
{
    [Fact]
    public void Face_up_runs_can_be_picked_up_but_not_face_down_cards_or_broken_runs()
    {
        var game = new KlondikeBuilder().Tableau(0, "-5C", "9H", "8S", "6D").Tableau(1, "-2C", "QH", "JS").Build();

        Assert.False(game.CanPickUp(PileId.Tableau(0), 0));
        Assert.False(game.CanPickUp(PileId.Tableau(0), 1));
        Assert.True(game.CanPickUp(PileId.Tableau(0), 3));
        Assert.True(game.CanPickUp(PileId.Tableau(1), 1));
        Assert.False(game.CanPickUp(PileId.Tableau(1), 5));
    }

    [Fact]
    public void Only_the_top_card_of_the_waste_or_a_foundation_can_be_picked_up()
    {
        var game = new KlondikeBuilder().Waste("3D", "4C").Foundation(0, "AH", "2H").Stock("KS").Build();

        Assert.True(game.CanPickUp(PileId.Waste, 1));
        Assert.False(game.CanPickUp(PileId.Waste, 0));
        Assert.True(game.CanPickUp(PileId.Foundation(0), 1));
        Assert.False(game.CanPickUp(PileId.Stock, 0));
    }

    [Fact]
    public void Hint_is_a_move_when_one_is_useful()
    {
        var game = new KlondikeBuilder().Tableau(0, "AD").Stock("KS").Build();

        Assert.Equal(new Move(PileId.Tableau(0), 1, PileId.Foundation(0)), game.GetHint()?.Move);
    }

    [Fact]
    public void Hint_is_the_stock_when_no_card_move_is_useful()
    {
        // The QH in the stock will fit on the KS once drawn.
        var game = new KlondikeBuilder().Tableau(0, "KS").Stock("QH").Build();

        var hint = game.GetHint();

        Assert.Null(hint?.Move);
        Assert.Equal(PileId.Stock, hint?.PileToActivate);
        Assert.False(game.IsStuck);
    }

    [Fact]
    public void No_hint_and_stuck_when_nothing_can_ever_be_played()
    {
        // Every column is full and the stock is empty.
        var game = new KlondikeBuilder()
            .Tableau(0, "KS").Tableau(1, "KS").Tableau(2, "KS").Tableau(3, "KS")
            .Tableau(4, "KS").Tableau(5, "KS").Tableau(6, "-2C", "KS")
            .Build();

        Assert.Null(game.GetHint());
        Assert.True(game.IsStuck);
    }

    [Fact]
    public void Stuck_even_though_the_stock_can_still_be_clicked_when_its_cards_fit_nowhere()
    {
        var game = new KlondikeBuilder()
            .Tableau(0, "KS").Tableau(1, "KS").Tableau(2, "KS").Tableau(3, "KS")
            .Tableau(4, "KS").Tableau(5, "KS").Tableau(6, "-2C", "KS")
            .Stock("5D")
            .Build();

        Assert.Equal(PileId.Stock, game.GetHint()?.PileToActivate);
        Assert.True(game.IsStuck);
    }
}
