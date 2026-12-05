using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Spider;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Spider;

public class SpiderGameTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId T2 = PileId.Tableau(2);
    private static readonly PileId T3 = PileId.Tableau(3);
    private static readonly PileId F0 = PileId.Foundation(0);

    private static readonly string[] TenFillers = ["2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D"];

    // ---------- Deal ----------

    [Fact]
    public void Deal_fills_ten_columns_of_six_and_five_and_leaves_fifty_in_the_stock()
    {
        var game = new SpiderGame(1);

        Assert.Equal([6, 6, 6, 6, 5, 5, 5, 5, 5, 5], game.Tableau.Select(c => c.Count));
        Assert.Equal(50, game.Stock.Count);
        Assert.Equal(5, game.DealsLeft);
        Assert.All(game.Foundations, f => Assert.True(f.IsEmpty));
    }

    [Fact]
    public void Only_the_top_card_of_each_column_is_face_up()
    {
        var game = new SpiderGame(3);

        foreach (var column in game.Tableau)
        {
            Assert.True(column.Top!.Value.IsFaceUp);
            Assert.All(column.Cards.SkipLast(1), c => Assert.False(c.IsFaceUp));
        }

        Assert.All(game.Stock.Cards, c => Assert.False(c.IsFaceUp));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void Deal_uses_every_card_of_the_spider_deck_once(int suitCount)
    {
        var game = new SpiderGame(9, new SpiderOptions(suitCount));
        var cards = game.Piles.SelectMany(p => p.Cards).Select(c => c.Card).ToList();

        Assert.Equal(104, cards.Distinct().Count());
        Assert.Equal(Deck.CreateSpider(suitCount).ToHashSet(), cards.ToHashSet());
    }

    [Fact]
    public void Deal_goes_left_to_right_row_by_row_and_the_rest_becomes_the_stock()
    {
        var deck = Deck.CreateSpiderShuffled(2, 7);
        var game = new SpiderGame(7, new SpiderOptions(2));

        Assert.Equal(deck[0], game.Tableau[0].Cards[0].Card);
        Assert.Equal(deck[9], game.Tableau[9].Cards[0].Card);
        Assert.Equal(deck[10], game.Tableau[0].Cards[1].Card);
        Assert.Equal(deck[53], game.Tableau[3].Cards[5].Card);
        Assert.Equal(deck[54], game.Stock.Cards[0].Card);
        Assert.Equal(deck[103], game.Stock.Top!.Value.Card);
    }

    [Fact]
    public void Same_seed_gives_the_same_deal()
    {
        var a = new SpiderGame(123, new SpiderOptions(4));
        var b = new SpiderGame(123, new SpiderOptions(4));

        Assert.Equal(a.ToString(), b.ToString());
        Assert.Equal(123, a.Seed);
    }

    [Fact]
    public void New_game_starts_at_500_with_no_moves()
    {
        var game = new SpiderGame(1);

        Assert.Equal(500, game.Score);
        Assert.Equal(0, game.MoveCount);
        Assert.False(game.CanUndo);
        Assert.False(game.IsWon);
        Assert.Equal(GameCatalog.Spider, game.Definition);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Other_suit_counts_are_rejected(int suitCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpiderGame(1, new SpiderOptions(suitCount)));
    }

    [Fact]
    public void Spider_is_in_the_catalog()
    {
        Assert.Contains(GameCatalog.Spider, GameCatalog.All);
        Assert.Equal(GameCatalog.Spider, GameCatalog.Find("spider"));
    }

    // ---------- Moves ----------

    [Fact]
    public void A_card_goes_onto_one_rank_higher_of_another_suit()
    {
        var game = new SpiderBuilder().Tableau(0, "9H").Tableau(1, "10S").Build();

        Assert.True(game.TryMove(T0, 1, T1));
        Assert.Equal("9♥", game.Tableau[1].Top!.Value.Card.ToString());
        Assert.True(game.Tableau[0].IsEmpty);
    }

    [Fact]
    public void A_same_suit_run_moves_as_a_unit()
    {
        var game = new SpiderBuilder().Tableau(0, "KC", "9S", "8S", "7S").Tableau(1, "10H").Build();

        Assert.True(game.CanPickUp(T0, 1));
        Assert.True(game.TryMove(T0, 3, T1));
        Assert.Equal(4, game.Tableau[1].Count);
        Assert.Single(game.Tableau[0].Cards);
    }

    [Fact]
    public void A_mixed_suit_group_cannot_be_picked_up_or_moved()
    {
        var game = new SpiderBuilder().Tableau(0, "9H", "8S").Tableau(1, "10D").Build();

        Assert.False(game.CanPickUp(T0, 0));
        Assert.True(game.CanPickUp(T0, 1));
        Assert.False(game.CanMove(T0, 2, T1));
        Assert.False(game.TryMove(T0, 2, T1));
    }

    [Fact]
    public void Any_card_or_run_goes_into_an_empty_column()
    {
        var game = new SpiderBuilder().Tableau(0, "KC", "5H", "4H").Build();

        Assert.True(game.CanMove(T0, 2, T1));
        Assert.True(game.CanMove(T0, 1, T1));
    }

    [Fact]
    public void Wrong_rank_and_face_down_targets_are_refused()
    {
        var game = new SpiderBuilder().Tableau(0, "9H").Tableau(1, "JS").Tableau(2, "-10S").Build();

        Assert.False(game.CanMove(T0, 1, T1));
        Assert.False(game.CanMove(T0, 1, T2));
    }

    [Fact]
    public void Face_down_cards_cannot_be_picked_up()
    {
        var game = new SpiderBuilder().Tableau(0, "-9H", "8S").Build();

        Assert.False(game.CanPickUp(T0, 0));
        Assert.False(game.CanPickUp(PileId.Stock, 0));
    }

    [Fact]
    public void Cards_never_move_to_or_from_the_stock_or_foundations()
    {
        var game = new SpiderBuilder()
            .Tableau(0, "AS")
            .CompletedRun(1, Suit.Hearts)
            .Stock("5C")
            .Build();

        Assert.False(game.CanMove(T0, 1, F0));
        Assert.False(game.CanMove(PileId.Foundation(1), 1, T1));
        Assert.False(game.CanMove(PileId.Stock, 1, T1));
        Assert.False(game.TryAutoMoveToFoundation(T0));
    }

    [Fact]
    public void An_exposed_face_down_card_turns_over_and_undo_turns_it_back()
    {
        var game = new SpiderBuilder().Tableau(0, "-5C", "9H").Tableau(1, "10S").Build();

        game.TryMove(T0, 1, T1);
        Assert.True(game.Tableau[0].Top!.Value.IsFaceUp);

        Assert.True(game.Undo());
        Assert.False(game.Tableau[0].Cards[0].IsFaceUp);
        Assert.Equal(2, game.Tableau[0].Count);
    }

    [Fact]
    public void A_move_costs_a_point_and_counts_as_a_move()
    {
        var game = new SpiderBuilder().Tableau(0, "9H").Tableau(1, "10S").Build();

        game.TryMove(T0, 1, T1);

        Assert.Equal(499, game.Score);
        Assert.Equal(1, game.MoveCount);
    }

    [Fact]
    public void Score_never_goes_below_zero()
    {
        var game = new SpiderBuilder().Tableau(0, "9H").Tableau(1, "10S").Score(0).Build();

        game.TryMove(T0, 1, T1);

        Assert.Equal(0, game.Score);
    }

    [Fact]
    public void Undo_restores_score_and_move_count()
    {
        var game = new SpiderBuilder().Tableau(0, "9H").Tableau(1, "10S").Build();
        game.TryMove(T0, 1, T1);

        game.Undo();

        Assert.Equal(500, game.Score);
        Assert.Equal(0, game.MoveCount);
        Assert.False(game.CanUndo);
        Assert.False(game.Undo());
    }

    [Fact]
    public void Failed_moves_change_nothing_and_raise_no_event()
    {
        var game = new SpiderBuilder().Tableau(0, "9H").Tableau(1, "JS").Build();
        int changes = 0;
        game.StateChanged += (_, _) => changes++;

        Assert.False(game.TryMove(T0, 1, T1));
        Assert.False(game.TryMove(T0, 1, T0));
        Assert.False(game.TryMove(T0, 2, T2));

        Assert.Equal(0, changes);
        Assert.False(game.CanUndo);
    }

    // ---------- Stock ----------

    [Fact]
    public void Dealing_puts_one_card_face_up_on_every_column()
    {
        var deck = Deck.CreateSpiderShuffled(1, 5);
        var game = new SpiderGame(5);
        int changes = 0;
        game.StateChanged += (_, _) => changes++;

        Assert.True(game.CanActivate(PileId.Stock));
        Assert.True(game.TryActivate(PileId.Stock));

        Assert.Equal([7, 7, 7, 7, 6, 6, 6, 6, 6, 6], game.Tableau.Select(c => c.Count));
        Assert.All(game.Tableau, c => Assert.True(c.Top!.Value.IsFaceUp));
        Assert.Equal(deck[103], game.Tableau[0].Top!.Value.Card);
        Assert.Equal(deck[102], game.Tableau[1].Top!.Value.Card);
        Assert.Equal(40, game.Stock.Count);
        Assert.Equal(4, game.DealsLeft);
        Assert.Equal(1, game.MoveCount);
        Assert.Equal(499, game.Score);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Dealing_is_undoable()
    {
        var game = new SpiderGame(5);
        string before = game.ToString();

        game.TryActivate(PileId.Stock);
        game.Undo();

        Assert.Equal(before, game.ToString());
        Assert.Equal(500, game.Score);
    }

    [Fact]
    public void No_deal_while_a_column_is_empty()
    {
        var game = new SpiderBuilder()
            .Tableau(1, "KD", "QC", "JD")
            .FillColumns("KC", 2, 3, 4, 5, 6, 7, 8, 9)
            .Stock(TenFillers)
            .Build();

        Assert.True(game.HasEmptyColumn);
        Assert.False(game.CanDeal);
        Assert.False(game.TryActivate(PileId.Stock));
        Assert.Equal(10, game.Stock.Count);
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void Dealing_is_allowed_when_too_few_cards_are_left_to_fill_every_column()
    {
        var game = new SpiderBuilder().Tableau(0, "5H").Stock(TenFillers).Build();

        Assert.True(game.TryActivate(PileId.Stock));
        Assert.Equal(2, game.Tableau[0].Count);
        Assert.All(game.Tableau.Skip(1), c => Assert.Single(c.Cards));
    }

    [Fact]
    public void No_deal_from_an_empty_stock()
    {
        var game = new SpiderBuilder().FillColumns("KC", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9).Build();

        Assert.False(game.CanActivate(PileId.Stock));
        Assert.False(game.TryActivate(PileId.Stock));
        Assert.Equal(0, game.DealsLeft);
    }

    [Fact]
    public void Only_the_stock_can_be_activated()
    {
        var game = new SpiderGame(1);

        Assert.False(game.CanActivate(T0));
        Assert.False(game.TryActivate(T0));
    }

    // ---------- Completed runs ----------

    [Fact]
    public void Completing_a_run_moves_it_to_a_foundation_with_the_king_on_top()
    {
        var game = new SpiderBuilder()
            .Tableau(0, ["-5C", .. SpiderBuilder.Run('S', 13, 2)])
            .Tableau(1, "AS")
            .Build();

        Assert.True(game.TryMove(T1, 1, T0));

        var foundation = game.Foundations[0];
        Assert.Equal(13, foundation.Count);
        Assert.Equal(Rank.Ace, foundation.Cards[0].Card.Rank);
        Assert.Equal(Rank.King, foundation.Top!.Value.Card.Rank);
        Assert.Equal(1, game.CompletedRuns);
        Assert.Single(game.Tableau[0].Cards);
        Assert.True(game.Tableau[0].Top!.Value.IsFaceUp);
        Assert.Equal(599, game.Score);
    }

    [Fact]
    public void Undo_reverts_the_move_the_flip_and_the_completed_run_together()
    {
        var game = new SpiderBuilder()
            .Tableau(0, ["-5C", .. SpiderBuilder.Run('S', 13, 2)])
            .Tableau(1, "AS")
            .Build();
        game.TryMove(T1, 1, T0);

        Assert.True(game.Undo());

        Assert.True(game.Foundations[0].IsEmpty);
        Assert.Equal(13, game.Tableau[0].Count);
        Assert.False(game.Tableau[0].Cards[0].IsFaceUp);
        Assert.Equal("A♠", game.Tableau[1].Top!.Value.Card.ToString());
        Assert.Equal(500, game.Score);
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void A_completed_run_goes_to_the_next_empty_foundation()
    {
        var game = new SpiderBuilder()
            .CompletedRun(0, Suit.Hearts)
            .Tableau(0, SpiderBuilder.Run('S', 13, 2))
            .Tableau(1, "AS")
            .Build();

        game.TryMove(T1, 1, T0);

        Assert.Equal(13, game.Foundations[1].Count);
        Assert.Equal(Suit.Spades, game.Foundations[1].Top!.Value.Card.Suit);
    }

    [Fact]
    public void A_run_completed_by_a_deal_is_cleared()
    {
        var game = new SpiderBuilder()
            .Tableau(0, SpiderBuilder.Run('S', 13, 2))
            .FillColumns("KC", 1, 2, 3, 4, 5, 6, 7, 8, 9)
            .Stock("2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D", "AS")
            .Build();

        Assert.True(game.TryActivate(PileId.Stock));

        Assert.Equal(13, game.Foundations[0].Count);
        Assert.True(game.Tableau[0].IsEmpty);
        Assert.Equal(599, game.Score);
    }

    [Fact]
    public void One_deal_can_complete_two_runs()
    {
        var game = new SpiderBuilder()
            .Tableau(0, SpiderBuilder.Run('S', 13, 2))
            .Tableau(1, SpiderBuilder.Run('S', 13, 2))
            .FillColumns("KC", 2, 3, 4, 5, 6, 7, 8, 9)
            .Stock("2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D", "AS", "AS")
            .Build();

        game.TryActivate(PileId.Stock);

        Assert.Equal(2, game.CompletedRuns);
        Assert.True(game.Tableau[0].IsEmpty);
        Assert.True(game.Tableau[1].IsEmpty);
        Assert.Equal(699, game.Score);
    }

    [Fact]
    public void A_complete_run_is_only_cleared_when_its_column_changes()
    {
        var game = new SpiderBuilder()
            .Tableau(0, SpiderBuilder.Run('S', 13, 1))
            .Tableau(1, "9H")
            .Tableau(2, "10D")
            .Build();

        game.TryMove(T1, 1, T2);

        // Only the columns a move touches are checked, and this one wasn't touched.
        Assert.Equal(13, game.Tableau[0].Count);
    }

    // ---------- Win ----------

    [Fact]
    public void Completing_the_eighth_run_wins_and_won_fires_once_per_win()
    {
        var builder = new SpiderBuilder();
        for (int i = 0; i < 7; i++)
        {
            builder.CompletedRun(i, Suit.Spades);
        }

        var game = builder.Tableau(0, SpiderBuilder.Run('S', 13, 2)).Tableau(1, "AS").Build();
        int wins = 0;
        game.Won += (_, _) => wins++;

        game.TryMove(T1, 1, T0);
        Assert.True(game.IsWon);
        Assert.Equal(1, wins);

        game.Undo();
        Assert.False(game.IsWon);

        game.TryMove(T1, 1, T0);
        Assert.Equal(2, wins);
    }

    // ---------- Double-click destination ----------

    [Fact]
    public void Best_column_prefers_same_suit_then_any_suit_then_empty()
    {
        var sameSuit = new SpiderBuilder().Tableau(0, "7S").Tableau(1, "8H").Tableau(2, "8S").Build();
        Assert.Equal(T2, sameSuit.FindBestColumn(T0, 1));

        var anySuit = new SpiderBuilder().Tableau(0, "7S").Tableau(1, "KC").Tableau(2, "8H").Build();
        Assert.Equal(T2, anySuit.FindBestColumn(T0, 1));

        var emptyOnly = new SpiderBuilder().Tableau(0, "7S").Tableau(1, "KC").Build();
        Assert.Equal(T2, emptyOnly.FindBestColumn(T0, 1));
    }

    [Fact]
    public void Best_column_is_null_when_nothing_fits()
    {
        var game = new SpiderBuilder().FillColumns("KC", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9).Build();

        Assert.Null(game.FindBestColumn(T0, 1));
        Assert.False(game.TryMoveToBestColumn(T0, 1));
        Assert.Null(game.FindBestColumn(T0, 5));
    }

    [Fact]
    public void Try_move_to_best_column_moves_the_run()
    {
        var game = new SpiderBuilder().Tableau(0, "KC", "7S", "6S").Tableau(1, "8H").Tableau(3, "8S").Build();

        Assert.True(game.TryMoveToBestColumn(T0, 2));

        Assert.Equal(3, game.Tableau[3].Count);
    }

    // ---------- Legal moves and the interface ----------

    [Fact]
    public void Every_listed_move_is_legal_and_every_legal_move_is_listed()
    {
        for (int seed = 1; seed <= 10; seed++)
        {
            var game = new SpiderGame(seed, new SpiderOptions(seed % 2 == 0 ? 1 : 4));
            game.TryActivate(PileId.Stock);
            var moves = game.GetLegalMoves().ToHashSet();

            Assert.All(moves, m => Assert.True(game.CanMove(m.From, m.CardCount, m.To)));
            foreach (var from in game.Tableau)
            {
                foreach (var to in game.Tableau)
                {
                    for (int count = 1; count <= from.Count; count++)
                    {
                        Assert.Equal(game.CanMove(from.Id, count, to.Id), moves.Contains(new Move(from.Id, count, to.Id)));
                    }
                }
            }
        }
    }

    [Fact]
    public void Spider_has_no_auto_finish()
    {
        var game = new SpiderGame(1);

        Assert.False(game.CanAutoComplete);
        Assert.False(game.AutoCompleteStep());
    }

    [Fact]
    public void Unknown_piles_are_rejected()
    {
        var game = new SpiderGame(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => game.GetPile(PileId.Waste));
        Assert.Throws<ArgumentOutOfRangeException>(() => game.GetPile(PileId.Tableau(10)));
        Assert.Throws<ArgumentOutOfRangeException>(() => game.GetPile(PileId.Cell(0)));
        Assert.False(game.CanMove(PileId.Waste, 1, T3));
    }
}
