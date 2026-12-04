using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Piles;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikeMoveTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId F0 = PileId.Foundation(0);
    private static readonly PileId F1 = PileId.Foundation(1);

    [Fact]
    public void Tableau_card_moves_onto_opposite_color_one_rank_higher()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH").Build();

        Assert.True(game.TryMove(T1, 1, T0));

        Assert.Equal([Parse("KS"), Parse("QH")], game.Tableau[0].Cards.Select(c => c.Card));
        Assert.True(game.Tableau[1].IsEmpty);
        Assert.Equal(1, game.MoveCount);
    }

    [Theory]
    [InlineData("QC")] // same color
    [InlineData("JH")] // wrong rank
    [InlineData("KH")] // higher rank
    public void Tableau_rejects_illegal_cards(string card)
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, card).Build();

        Assert.False(game.TryMove(T1, 1, T0));
        Assert.Single(game.Tableau[1].Cards);
    }

    [Fact]
    public void Empty_column_accepts_only_a_king()
    {
        var queen = new KlondikeBuilder().Tableau(1, "-5C", "QH").Build();
        var king = new KlondikeBuilder().Tableau(1, "-5C", "KH").Build();

        Assert.False(queen.CanMove(T1, 1, T0));
        Assert.True(king.TryMove(T1, 1, T0));
    }

    [Fact]
    public void A_valid_run_moves_as_a_unit()
    {
        var game = new KlondikeBuilder()
            .Tableau(0, "KS")
            .Tableau(1, "-2C", "QH", "JC", "10D")
            .Build();

        Assert.True(game.TryMove(T1, 3, T0));

        Assert.Equal(4, game.Tableau[0].Count);
        Assert.Equal(Parse("10D"), game.Tableau[0].Top!.Value.Card);
    }

    [Fact]
    public void An_invalid_run_cannot_move()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH", "JH").Build();

        Assert.False(game.CanMove(T1, 2, T0));
    }

    [Fact]
    public void Face_down_cards_cannot_move()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "-QH", "JC").Build();

        Assert.False(game.CanMove(T1, 2, T0));
    }

    [Fact]
    public void Cards_cannot_be_placed_on_a_face_down_card()
    {
        var game = new KlondikeBuilder().Tableau(0, "-KS").Tableau(1, "QH").Build();

        Assert.False(game.CanMove(T1, 1, T0));
    }

    [Fact]
    public void Moving_off_a_face_down_card_turns_it_over()
    {
        var game = new KlondikeBuilder().Tableau(0, "-5C", "QH").Tableau(1, "KS").Build();

        Assert.True(game.TryMove(T0, 1, T1));

        Assert.Equal(new PileCard(Parse("5C"), IsFaceUp: true), game.Tableau[0].Top);
    }

    [Fact]
    public void Only_the_top_waste_card_can_move()
    {
        var game = new KlondikeBuilder().Waste("AD", "AH").Build();

        Assert.False(game.CanMove(PileId.Waste, 2, F0));
        Assert.True(game.TryMove(PileId.Waste, 1, F0));
        Assert.Equal(Parse("AH"), game.Foundations[0].Top!.Value.Card);
    }

    [Fact]
    public void Foundation_accepts_ace_then_same_suit_in_order()
    {
        var game = new KlondikeBuilder().Tableau(0, "AH").Tableau(1, "2D").Build();

        Assert.False(game.CanMove(T1, 1, F0));
        Assert.True(game.TryMove(T0, 1, F0));
        Assert.False(game.CanMove(T1, 1, F0));
        Assert.False(game.CanMove(T1, 1, F1)); // 2D needs its own Ace first
    }

    [Fact]
    public void Foundation_takes_one_card_at_a_time()
    {
        var game = new KlondikeBuilder().Foundation(0, "AH").Tableau(0, "3C", "2H").Build();

        Assert.False(game.CanMove(T0, 2, F0));
        Assert.True(game.CanMove(T0, 1, F0));
    }

    [Fact]
    public void Foundation_card_can_move_back_to_the_tableau()
    {
        var game = new KlondikeBuilder().Foundation(0, "AH", "2H").Tableau(0, "3S").Build();

        Assert.True(game.TryMove(F0, 1, T0));
        Assert.Equal(Parse("2H"), game.Tableau[0].Top!.Value.Card);
    }

    [Fact]
    public void Stock_is_never_a_move_source_and_waste_or_stock_never_a_target()
    {
        var game = new KlondikeBuilder().Stock("KS").Waste("QH").Tableau(0, "KC").Build();

        Assert.False(game.CanMove(PileId.Stock, 1, PileId.Tableau(1)));
        Assert.False(game.CanMove(T0, 1, PileId.Waste));
        Assert.False(game.CanMove(PileId.Waste, 1, PileId.Stock));
    }

    [Fact]
    public void Degenerate_moves_are_rejected()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH").Build();

        Assert.False(game.CanMove(T1, 1, T1));
        Assert.False(game.CanMove(T1, 0, T0));
        Assert.False(game.CanMove(T1, 2, T0));
        Assert.False(game.CanMove(T1, 1, PileId.Tableau(9)));
    }

    [Fact]
    public void A_failed_move_changes_nothing()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QC").Build();
        int changes = 0;
        game.StateChanged += (_, _) => changes++;
        string before = game.ToString();

        Assert.False(game.TryMove(T1, 1, T0));

        Assert.Equal(before, game.ToString());
        Assert.Equal(0, changes);
        Assert.False(game.CanUndo);
        Assert.Equal(0, game.MoveCount);
    }

    [Fact]
    public void A_successful_move_raises_StateChanged()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH").Build();
        int changes = 0;
        game.StateChanged += (_, _) => changes++;

        game.TryMove(T1, 1, T0);

        Assert.Equal(1, changes);
    }

    [Fact]
    public void Double_click_sends_a_card_to_a_foundation_that_accepts_it()
    {
        var game = new KlondikeBuilder().Foundation(0, "AS").Tableau(0, "2H").Tableau(1, "2S").Build();

        Assert.True(game.TryAutoMoveToFoundation(T1));
        Assert.Equal(Parse("2S"), game.Foundations[0].Top!.Value.Card);

        Assert.False(game.TryAutoMoveToFoundation(PileId.Tableau(0)));
    }

    [Fact]
    public void Double_click_puts_an_ace_on_an_empty_foundation()
    {
        var game = new KlondikeBuilder().Foundation(0, "AS").Waste("AD").Build();

        Assert.True(game.TryAutoMoveToFoundation(PileId.Waste));
        Assert.Equal(Parse("AD"), game.Foundations[1].Top!.Value.Card);
    }

    [Fact]
    public void Legal_moves_include_tableau_waste_and_foundation_options()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH").Waste("AD").Build();

        var moves = game.GetLegalMoves().ToList();

        Assert.Contains(new Move(T1, 1, T0), moves);
        Assert.Contains(new Move(PileId.Waste, 1, F0), moves);
        Assert.DoesNotContain(moves, m => m.From == T0 && m.To == T1);
        Assert.All(moves, m => Assert.True(game.CanMove(m.From, m.CardCount, m.To)));
    }

    [Fact]
    public void A_fresh_deal_has_legal_moves_listed_consistently()
    {
        var game = new Core.Games.Klondike.KlondikeGame(seed: 5);

        Assert.All(game.GetLegalMoves(), m => Assert.True(game.CanMove(m.From, m.CardCount, m.To)));
    }
}
