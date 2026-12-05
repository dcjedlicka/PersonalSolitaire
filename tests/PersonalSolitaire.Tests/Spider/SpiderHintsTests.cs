using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Spider;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Spider;

public class SpiderHintsTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId T2 = PileId.Tableau(2);
    private static readonly PileId T9 = PileId.Tableau(9);

    private static readonly int[] Rest = [3, 4, 5, 6, 7, 8, 9];

    [Fact]
    public void Completing_a_run_comes_first()
    {
        var game = new SpiderBuilder()
            .Tableau(0, SpiderBuilder.Run('S', 13, 2))
            .Tableau(1, "-3D", "AS")
            .Tableau(2, "-4C", "9H")
            .Tableau(3, "10D")
            .Build();

        Assert.Equal(new Move(T1, 1, T0), SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void Uncovering_a_face_down_card_beats_joining_a_suit()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "-4C", "9H")
            .Tableau(1, "10D")
            .Tableau(2, "7S")
            .Tableau(3, "8S")
            .FillColumns("KC", 4, 5, 6, 7, 8, 9)
            .Build();

        Assert.Equal(new Move(T0, 1, T1), SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void The_deeper_face_down_column_is_uncovered_first()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "-2C", "-3C", "9H")
            .Tableau(1, "-4C", "9D")
            .Tableau(2, "10S")
            .Build();

        Assert.Equal(new Move(T0, 1, T2), SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void Joining_a_suit_beats_building_on_another_suit()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "7S")
            .Tableau(1, "8H")
            .Tableau(2, "8S")
            .FillColumns("KC", Rest)
            .Build();

        Assert.Equal(new Move(T0, 1, T2), SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void A_run_on_its_same_suit_parent_is_not_split()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "9S", "8S")
            .Tableau(1, "9H")
            .FillColumns("KC", 2, 3, 4, 5, 6, 7, 8, 9)
            .Build();

        Assert.Null(SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void Swapping_one_off_suit_parent_for_another_is_not_suggested()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "9S", "8H")
            .Tableau(1, "9D")
            .FillColumns("KC", 2, 3, 4, 5, 6, 7, 8, 9)
            .Build();

        Assert.Null(SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void A_whole_column_into_an_empty_column_is_not_suggested()
    {
        var game = new SpiderBuilder().Tableau(0, "5H").Build();

        Assert.Null(SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void Building_on_another_suit_is_suggested_when_the_uncovered_card_can_then_join_its_suit()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "5D", "9H")
            .Tableau(1, "10S")
            .Tableau(2, "6D")
            .FillColumns("KC", Rest)
            .Build();

        Assert.Equal(new Move(T0, 1, T1), SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void Building_on_another_suit_is_not_suggested_when_the_uncovered_card_cannot_join_its_suit()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "5D", "9H")
            .Tableau(1, "10S")
            .Tableau(2, "6C")
            .FillColumns("KC", Rest)
            .Build();

        Assert.Null(SpiderHints.FindBestMove(game));
        Assert.False(game.IsStuck); // but it is a real move, so the game isn't stuck
    }

    [Fact]
    public void A_card_is_not_split_into_an_empty_column_when_that_uncovers_nothing_useful()
    {
        // Otherwise the hint would bounce 9H between the empty column and 10S forever.
        var game = new SpiderBuilder()
            .Tableau(0, "10S", "9H")
            .FillColumns("KC", 2, 3, 4, 5, 6, 7, 8, 9)
            .Build();

        Assert.Null(SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void A_card_is_split_into_an_empty_column_when_a_same_suit_run_can_then_join()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "10S", "9H")
            .Tableau(2, "KC", "9S", "8S")
            .FillColumns("KC", 3, 4, 5, 6, 7, 8, 9)
            .Build();

        Assert.Equal(new Move(T0, 1, T1), SpiderHints.FindBestMove(game));
    }

    [Fact]
    public void With_no_useful_move_the_hint_is_to_deal()
    {
        var game = new SpiderBuilder()
            .FillColumns("KC", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9)
            .Stock("2D", "3D")
            .Build();

        Assert.Equal(Hint.ForActivate(PileId.Stock), game.GetHint());
        Assert.False(game.IsStuck);
    }

    [Fact]
    public void A_good_move_comes_before_dealing()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "7S")
            .Tableau(1, "8S")
            .FillColumns("KC", 2, 3, 4, 5, 6, 7, 8, 9)
            .Stock("2D")
            .Build();

        Assert.Equal(Hint.ForMove(new Move(T0, 1, T1)), game.GetHint());
    }

    [Fact]
    public void When_an_empty_column_blocks_the_deal_the_hint_fills_it()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "KC", "QC")
            .FillColumns("KC", 1, 2, 3, 4, 5, 6, 7, 8)
            .Stock("2D")
            .Build();

        Assert.False(game.CanDeal);
        Assert.Equal(Hint.ForMove(new Move(T0, 1, T9)), game.GetHint());
        Assert.False(game.IsStuck);
    }

    [Fact]
    public void A_hint_never_brings_back_an_earlier_position()
    {
        // QC was just joined onto KC, emptying column 10. Splitting it off again would fill the column so the
        // stock can deal, but that is exactly where the game just was.
        var game = new SpiderBuilder()
            .FillColumns("KC", 0, 1, 2, 3, 4, 5, 6, 7, 8)
            .Tableau(9, "QC")
            .Stock("2D")
            .Build();
        Assert.True(game.TryMove(T9, 1, T0));

        Assert.Null(game.GetHint());
    }

    [Fact]
    public void Position_keys_ignore_which_copy_is_where_but_not_facing()
    {
        var a = new SpiderBuilder().Tableau(0, "KC").Tableau(1, "KC").Build();
        var b = new SpiderBuilder().Tableau(1, "KC").Tableau(0, "KC").Build();
        var c = new SpiderBuilder().Tableau(0, "-KC").Tableau(1, "KC").Build();

        Assert.NotEqual(a.Tableau[0].Top!.Value.Card, b.Tableau[0].Top!.Value.Card);
        Assert.Equal(a.PositionKey(), b.PositionKey());
        Assert.NotEqual(a.PositionKey(), c.PositionKey());
    }

    [Fact]
    public void Position_key_after_a_move_matches_the_position_reached()
    {
        var game = new SpiderBuilder().Tableau(0, "-5C", "9H").Tableau(1, "10S").Build();
        var move = new Move(T0, 1, T1);
        string predicted = game.PositionKeyAfter(move);

        game.TryMove(move.From, move.CardCount, move.To);

        Assert.Equal(predicted, game.PositionKey());
    }

    [Fact]
    public void Stuck_when_the_stock_is_empty_and_nothing_can_move()
    {
        var game = new SpiderBuilder().FillColumns("KC", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9).Build();

        Assert.True(game.IsStuck);
        Assert.Null(game.GetHint());
    }

    [Fact]
    public void Stuck_when_only_pointless_moves_remain()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "9S", "8H")
            .Tableau(1, "9D")
            .FillColumns("KC", 2, 3, 4, 5, 6, 7, 8, 9)
            .Build();

        Assert.True(game.IsStuck);
    }

    [Fact]
    public void Not_stuck_while_the_stock_can_deal()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "9S", "8H")
            .Tableau(1, "9D")
            .FillColumns("KC", 2, 3, 4, 5, 6, 7, 8, 9)
            .Stock("2D")
            .Build();

        Assert.False(game.IsStuck);
    }

    [Fact]
    public void A_won_game_is_not_stuck()
    {
        var builder = new SpiderBuilder();
        for (int i = 0; i < 8; i++)
        {
            builder.CompletedRun(i, Suit.Spades);
        }

        Assert.False(builder.Build().IsStuck);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void Following_hints_makes_legal_moves_and_never_goes_round_in_circles(int suitCount)
    {
        for (int seed = 1; seed <= 15; seed++)
        {
            var game = new SpiderGame(seed, new SpiderOptions(suitCount));
            var seen = new HashSet<string>();
            var recent = new List<string>();
            for (int step = 0; step < 300 && game.GetHint() is { } hint; step++)
            {
                Assert.True(
                    seen.Add(game.ToString()),
                    $"Seed {seed}, step {step}: position repeated after {string.Join(", ", recent.TakeLast(6))}{Environment.NewLine}{game}");
                recent.Add(hint.Move?.ToString() ?? "deal");

                if (hint.Move is { } move)
                {
                    Assert.True(game.TryMove(move.From, move.CardCount, move.To), $"Seed {seed}, step {step}: {move}");
                }
                else
                {
                    Assert.Equal(PileId.Stock, hint.PileToActivate);
                    Assert.True(game.TryActivate(PileId.Stock));
                }
            }
        }
    }
}
