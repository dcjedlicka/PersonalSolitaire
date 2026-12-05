using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.FreeCell;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.FreeCell;

public class FreeCellHintsTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId T2 = PileId.Tableau(2);
    private static readonly PileId C0 = PileId.Cell(0);

    /// <summary>
    /// Fills the columns from <paramref name="first"/> on with filler (KH under 3H) so none are empty.
    /// The filler can't usefully move anywhere in these tests.
    /// </summary>
    private static FreeCellBuilder NoEmptyColumnsFrom(FreeCellBuilder builder, int first)
    {
        for (int i = first; i < 8; i++)
        {
            builder.Tableau(i, "KH", "3H");
        }

        return builder;
    }

    [Fact]
    public void Prefers_playing_to_a_foundation()
    {
        var game = NoEmptyColumnsFrom(new FreeCellBuilder().Tableau(0, "9H", "AD").Tableau(1, "10S").Tableau(2, "9D"), 3).Build();

        Assert.Equal(new Move(T0, 1, PileId.Foundation(0)), FreeCellHints.FindBestMove(game));
    }

    [Fact]
    public void Prefers_uncovering_a_low_card()
    {
        // 9H could go from T0 (uncovering a 2C) or from T1 (uncovering a QC) onto the 10S.
        var game = NoEmptyColumnsFrom(new FreeCellBuilder()
            .Tableau(0, "2C", "9H")
            .Tableau(1, "QC", "9D")
            .Tableau(2, "10S"), 3).Build();

        Assert.Equal(new Move(T0, 1, T2), FreeCellHints.FindBestMove(game));
    }

    [Fact]
    public void Cell_card_back_onto_a_column_beats_moves_into_empty_columns()
    {
        var game = new FreeCellBuilder()
            .Cell(0, "9H")
            .Tableau(0, "10S")
            .Tableau(1, "2C", "5D")
            .Build();

        Assert.Equal(new Move(C0, 1, T0), FreeCellHints.FindBestMove(game));
    }

    [Fact]
    public void Runs_already_on_their_natural_parent_are_not_moved_around()
    {
        // 9H sits on 10S; moving it to the 10C gains nothing.
        var game = NoEmptyColumnsFrom(new FreeCellBuilder()
            .FillCells("3C", "4C", "5C", "6C")
            .Tableau(0, "10S", "9H")
            .Tableau(1, "10C"), 2).Build();

        Assert.Null(FreeCellHints.FindBestMove(game));
        Assert.True(FreeCellHints.IsStuck(game));
        Assert.True(game.IsStuck);
    }

    [Fact]
    public void Whole_columns_and_cell_cards_are_not_moved_into_empty_columns()
    {
        var game = new FreeCellBuilder()
            .FillCells("3C", "4C", "5C", "6C")
            .Tableau(0, "10S", "9H")
            .Build();

        Assert.Null(FreeCellHints.FindBestMove(game));
        Assert.True(game.IsStuck);
    }

    [Fact]
    public void Part_of_a_column_into_an_empty_column_is_suggested()
    {
        var game = new FreeCellBuilder()
            .FillCells("3C", "4C", "5C", "6C")
            .Tableau(0, "2D", "10S", "9H")
            .Build();

        var hint = FreeCellHints.FindBestMove(game);

        Assert.Equal(T0, hint?.From);
        Assert.Equal(2, hint?.CardCount);
        Assert.Equal(PileKind.Tableau, hint?.To.Kind);
    }

    [Fact]
    public void Column_to_cell_is_suggested_when_it_frees_a_useful_card()
    {
        // Parking the 7C lets the 9H underneath go onto the 10S.
        var game = NoEmptyColumnsFrom(new FreeCellBuilder()
            .Tableau(0, "4D", "9H", "7C")
            .Tableau(1, "10S"), 2).Build();

        var hint = FreeCellHints.FindBestMove(game);

        Assert.Equal(T0, hint?.From);
        Assert.Equal(PileKind.Cell, hint?.To.Kind);
    }

    [Fact]
    public void Column_to_cell_is_not_suggested_when_nothing_follows_but_the_game_is_not_stuck()
    {
        // The 7C could be parked, but nothing under it (or under the 5S) could then go anywhere.
        var game = NoEmptyColumnsFrom(new FreeCellBuilder()
            .Tableau(0, "4D", "9H", "7C")
            .Tableau(1, "QD", "5S"), 2).Build();

        Assert.Null(FreeCellHints.FindBestMove(game));
        Assert.Null(game.GetHint());
        Assert.False(game.IsStuck);
    }

    [Fact]
    public void Stuck_when_cells_are_full_and_nothing_fits()
    {
        var game = NoEmptyColumnsFrom(new FreeCellBuilder()
            .FillCells("3C", "4C", "5C", "6C")
            .Tableau(0, "4D", "9H", "7C")
            .Tableau(1, "QD", "5S"), 2).Build();

        Assert.True(game.IsStuck);
    }

    [Fact]
    public void A_won_game_is_not_stuck()
    {
        var game = new FreeCellBuilder()
            .FoundationUpTo(0, Suit.Clubs, Rank.King)
            .FoundationUpTo(1, Suit.Diamonds, Rank.King)
            .FoundationUpTo(2, Suit.Hearts, Rank.King)
            .FoundationUpTo(3, Suit.Spades, Rank.King)
            .Build();

        Assert.True(game.IsWon);
        Assert.False(game.IsStuck);
    }

    [Fact]
    public void Get_hint_wraps_the_best_move()
    {
        var game = new FreeCellBuilder().Cell(0, "AS").Build();

        var hint = game.GetHint();

        Assert.Equal(new Move(C0, 1, PileId.Foundation(0)), hint?.Move);
        Assert.Null(hint?.PileToActivate);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(17)]
    [InlineData(99)]
    public void Hints_are_always_legal_and_following_them_never_loops_quickly(int seed)
    {
        var game = new FreeCellGame(seed);
        var seen = new HashSet<string>();

        for (int step = 0; step < 300 && game.GetHint() is { Move: { } move }; step++)
        {
            Assert.True(game.CanMove(move.From, move.CardCount, move.To), $"Illegal hint {move} at step {step}");
            Assert.True(seen.Add(game.ToString()), $"Position repeated at step {step}");
            game.TryMove(move.From, move.CardCount, move.To);
        }
    }
}
