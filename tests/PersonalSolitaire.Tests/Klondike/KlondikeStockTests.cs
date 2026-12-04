using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikeStockTests
{
    [Fact]
    public void Draw_one_turns_the_top_stock_card_onto_the_waste()
    {
        var game = new KlondikeBuilder().Stock("AC", "2C").Build();

        Assert.True(game.TryActivate(PileId.Stock));

        Assert.Equal(new PileCard(Parse("2C"), IsFaceUp: true), game.Waste.Top);
        Assert.Equal(1, game.Stock.Count);
        Assert.Equal(1, game.MoveCount);
    }

    [Fact]
    public void Draw_three_turns_three_cards_leaving_the_third_on_top()
    {
        var game = new KlondikeBuilder().Stock("AC", "2C", "3C", "4C").Build(new KlondikeOptions(DrawCount: 3));

        game.TryActivate(PileId.Stock);

        Assert.Equal([Parse("4C"), Parse("3C"), Parse("2C")], game.Waste.Cards.Select(c => c.Card));
        Assert.All(game.Waste.Cards, c => Assert.True(c.IsFaceUp));
        Assert.Equal(1, game.Stock.Count);
    }

    [Fact]
    public void Draw_three_takes_what_is_left_when_fewer_remain()
    {
        var game = new KlondikeBuilder().Stock("AC", "2C").Build(new KlondikeOptions(DrawCount: 3));

        game.TryActivate(PileId.Stock);

        Assert.Equal(2, game.Waste.Count);
        Assert.True(game.Stock.IsEmpty);
    }

    [Fact]
    public void Empty_stock_recycles_the_waste_face_down()
    {
        var game = new KlondikeBuilder().Waste("AC", "2C", "3C").Build();

        Assert.True(game.CanRecycle);
        Assert.True(game.TryActivate(PileId.Stock));

        Assert.True(game.Waste.IsEmpty);
        Assert.Equal(3, game.Stock.Count);
        Assert.All(game.Stock.Cards, c => Assert.False(c.IsFaceUp));
        Assert.Equal(1, game.RecycleCount);
    }

    [Fact]
    public void After_recycling_the_cards_come_out_in_the_same_order()
    {
        var game = new KlondikeBuilder().Stock("AC", "2C", "3C").Build();
        var firstPass = DrawAll(game);

        game.TryActivate(PileId.Stock); // recycle
        var secondPass = DrawAll(game);

        Assert.Equal(["3C", "2C", "AC"], firstPass);
        Assert.Equal(firstPass, secondPass);
    }

    [Fact]
    public void Max_passes_limits_recycling()
    {
        var onePass = new KlondikeBuilder().Waste("AC").Build(new KlondikeOptions(MaxPasses: 1));
        var twoPasses = new KlondikeBuilder().Waste("AC").Build(new KlondikeOptions(MaxPasses: 2));

        Assert.False(onePass.CanActivate(PileId.Stock));
        Assert.False(onePass.TryActivate(PileId.Stock));

        Assert.True(twoPasses.TryActivate(PileId.Stock)); // recycle
        Assert.True(twoPasses.TryActivate(PileId.Stock)); // draw
        Assert.False(twoPasses.CanActivate(PileId.Stock));
    }

    [Fact]
    public void Stock_does_nothing_when_stock_and_waste_are_empty()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Build();

        Assert.False(game.CanActivate(PileId.Stock));
        Assert.False(game.TryActivate(PileId.Stock));
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void Only_the_stock_can_be_activated()
    {
        var game = new KlondikeBuilder().Stock("AC").Waste("2C").Tableau(0, "KS").Build();

        Assert.False(game.TryActivate(PileId.Waste));
        Assert.False(game.TryActivate(PileId.Tableau(0)));
        Assert.True(game.CanActivate(PileId.Stock));
    }

    private static List<string> DrawAll(KlondikeGame game)
    {
        var drawn = new List<string>();
        while (!game.Stock.IsEmpty)
        {
            game.TryActivate(PileId.Stock);
            drawn.Add(game.Waste.Top!.Value.Card.ToString().Replace("♣", "C"));
        }

        return drawn;
    }
}
