using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.FreeCell;
using PersonalSolitaire.Core.Piles;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.FreeCell;

public class FreeCellGameTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId T2 = PileId.Tableau(2);
    private static readonly PileId C0 = PileId.Cell(0);
    private static readonly PileId C1 = PileId.Cell(1);
    private static readonly PileId F0 = PileId.Foundation(0);

    private static readonly FreeCellOptions AutoPlay = new(AutoPlaySafeCards: true);
    private static readonly FreeCellOptions NoAutoPlay = new(AutoPlaySafeCards: false);

    // ---------- Deal ----------

    [Fact]
    public void Deal_fills_eight_columns_of_seven_and_six()
    {
        var game = new FreeCellGame(1, NoAutoPlay);

        Assert.Equal([7, 7, 7, 7, 6, 6, 6, 6], game.Tableau.Select(c => c.Count));
        Assert.All(game.Cells, c => Assert.True(c.IsEmpty));
        Assert.All(game.Foundations, f => Assert.True(f.IsEmpty));
    }

    [Fact]
    public void Deal_is_all_face_up_and_uses_every_card_once()
    {
        var game = new FreeCellGame(42, NoAutoPlay);
        var cards = game.Tableau.SelectMany(c => c.Cards).ToList();

        Assert.All(cards, c => Assert.True(c.IsFaceUp));
        Assert.Equal(52, cards.Select(c => c.Card).Distinct().Count());
    }

    [Fact]
    public void Deal_goes_left_to_right_row_by_row_from_the_shuffled_deck()
    {
        var deck = Deck.CreateShuffled(7);
        var game = new FreeCellGame(7, NoAutoPlay);

        Assert.Equal(deck[0], game.Tableau[0].Cards[0].Card);
        Assert.Equal(deck[7], game.Tableau[7].Cards[0].Card);
        Assert.Equal(deck[8], game.Tableau[0].Cards[1].Card);
        Assert.Equal(deck[51], game.Tableau[3].Cards[6].Card);
    }

    [Fact]
    public void Same_seed_gives_the_same_deal()
    {
        var a = new FreeCellGame(123);
        var b = new FreeCellGame(123);

        Assert.Equal(a.ToString(), b.ToString());
        Assert.Equal(123, a.Seed);
    }

    [Fact]
    public void With_auto_play_no_safe_card_is_left_on_top_after_the_deal()
    {
        for (int seed = 1; seed <= 50; seed++)
        {
            var game = new FreeCellGame(seed, AutoPlay);
            Assert.DoesNotContain(game.Tableau, c => c.Top is { } top && top.Card.Rank == Rank.Ace);
            Assert.Equal(52, game.Piles.Sum(p => p.Count));
            Assert.Equal(0, game.MoveCount);
            Assert.False(game.CanUndo);
        }
    }

    [Fact]
    public void Definition_is_freecell_and_listed_in_the_catalog()
    {
        var game = new FreeCellGame(1);

        Assert.Same(GameCatalog.FreeCell, game.Definition);
        Assert.Contains(GameCatalog.FreeCell, GameCatalog.All);
        Assert.Equal(0, game.Score);
    }

    // ---------- Free cells ----------

    [Fact]
    public void Any_card_goes_into_an_empty_cell()
    {
        var game = new FreeCellBuilder().Tableau(0, "KS", "7D").Build();

        Assert.True(game.TryMove(T0, 1, C0));
        Assert.Equal(Parse("7D"), game.GetPile(C0).Top?.Card);
        Assert.Equal(1, game.MoveCount);
    }

    [Fact]
    public void A_cell_holds_only_one_card()
    {
        var game = new FreeCellBuilder().Cell(0, "2C").Tableau(0, "KS", "7D").Build();

        Assert.False(game.CanMove(T0, 1, C0));
    }

    [Fact]
    public void Runs_do_not_go_into_a_cell()
    {
        var game = new FreeCellBuilder().Tableau(0, "8S", "7D").Build();

        Assert.False(game.CanMove(T0, 2, C0));
    }

    [Fact]
    public void A_cell_card_moves_onto_a_column()
    {
        var game = new FreeCellBuilder().Cell(1, "7D").Tableau(0, "8S").Build();

        Assert.True(game.TryMove(C1, 1, T0));
        Assert.True(game.GetPile(C1).IsEmpty);
        Assert.Equal(2, game.GetPile(T0).Count);
    }

    [Fact]
    public void Double_click_style_move_goes_to_the_first_empty_cell()
    {
        var game = new FreeCellBuilder().Cell(0, "2C").Tableau(0, "KS", "7D").Build();

        Assert.True(game.TryMoveToFreeCell(T0));
        Assert.Equal(Parse("7D"), game.GetPile(C1).Top?.Card);
    }

    [Fact]
    public void Move_to_free_cell_fails_when_all_cells_are_full()
    {
        var game = new FreeCellBuilder().FillCells("2C", "3C", "4C", "5C").Tableau(0, "KS", "7D").Build();

        Assert.False(game.TryMoveToFreeCell(T0));
        Assert.False(game.CanUndo);
    }

    // ---------- Foundations ----------

    [Fact]
    public void Foundations_take_an_ace_then_the_same_suit_in_order()
    {
        var game = new FreeCellBuilder().Tableau(0, "2H", "AH").Tableau(1, "2S").Build();

        Assert.False(game.CanMove(T1, 1, F0));
        Assert.True(game.TryMove(T0, 1, F0));
        Assert.False(game.CanMove(T1, 1, F0));
        Assert.True(game.TryMove(T0, 1, F0));
    }

    [Fact]
    public void Cards_never_come_back_off_a_foundation()
    {
        var game = new FreeCellBuilder().Foundation(0, "AH", "2H").Tableau(0, "3S").Build();

        Assert.False(game.CanMove(F0, 1, T0));
        Assert.False(game.CanMove(F0, 1, C0));
        Assert.False(game.CanPickUp(F0, 1));
    }

    [Fact]
    public void Double_click_sends_a_card_to_its_foundation()
    {
        var game = new FreeCellBuilder().Foundation(2, "AD").Cell(0, "2D").Build();

        Assert.True(game.TryAutoMoveToFoundation(C0));
        Assert.Equal(2, game.GetPile(PileId.Foundation(2)).Count);
    }

    // ---------- Tableau and supermoves ----------

    [Fact]
    public void Any_card_goes_into_an_empty_column()
    {
        var game = new FreeCellBuilder().Tableau(0, "KS", "7D").Build();

        Assert.True(game.TryMove(T0, 1, T1));
    }

    [Fact]
    public void Columns_reject_wrong_color_or_rank()
    {
        var game = new FreeCellBuilder().Tableau(0, "8S").Tableau(1, "7C").Tableau(2, "6D").Build();

        Assert.False(game.CanMove(T1, 1, T0));
        Assert.False(game.CanMove(T2, 1, T0));
    }

    [Fact]
    public void Broken_runs_cannot_move_together()
    {
        var game = new FreeCellBuilder().Tableau(0, "9H", "7S").Build();

        Assert.False(game.CanMove(T0, 2, T1));
        Assert.False(game.CanPickUp(T0, 0));
        Assert.True(game.CanPickUp(T0, 1));
    }

    [Fact]
    public void A_run_moves_when_enough_free_space_exists()
    {
        // Run of 3 onto a 10C. All four cells are free: up to 5 cards may move.
        var game = new FreeCellBuilder()
            .Tableau(0, "9D", "8S", "7H")
            .Tableau(1, "10C")
            .Tableau(2, "KS").Tableau(3, "KS").Tableau(4, "KS").Tableau(5, "KS").Tableau(6, "KS").Tableau(7, "KS")
            .Build();

        Assert.True(game.TryMove(T0, 3, T1));
        Assert.Equal(4, game.GetPile(T1).Count);
        Assert.Equal(1, game.MoveCount);
    }

    [Fact]
    public void A_run_longer_than_the_free_space_allows_is_refused()
    {
        // Three cells full, no empty columns: (1 + 1) × 1 = 2 cards at most.
        var game = new FreeCellBuilder()
            .FillCells("2C", "3C", "4C")
            .Tableau(0, "9D", "8S", "7H")
            .Tableau(1, "10C")
            .Tableau(2, "KS").Tableau(3, "KS").Tableau(4, "KS").Tableau(5, "KS").Tableau(6, "KS").Tableau(7, "KS")
            .Build();

        Assert.False(game.CanMove(T0, 3, T1));
        Assert.False(game.CanPickUp(T0, 0));
        Assert.True(game.CanPickUp(T0, 1));
        Assert.Equal(2, game.MaxMovableCards(toEmptyColumn: false));
    }

    [Fact]
    public void Empty_columns_double_the_limit_but_not_the_destination()
    {
        // All cells full, two empty columns (T6, T7). Onto a card: 1 × 2² = 4. Into an empty column: 1 × 2¹ = 2.
        var game = new FreeCellBuilder()
            .FillCells("2C", "3C", "4C", "5C")
            .Tableau(0, "QD", "JS", "10H", "9C")
            .Tableau(1, "KC")
            .Tableau(2, "KS").Tableau(3, "KS").Tableau(4, "KS").Tableau(5, "KS")
            .Build();

        Assert.Equal(4, game.MaxMovableCards(toEmptyColumn: false));
        Assert.Equal(2, game.MaxMovableCards(toEmptyColumn: true));
        Assert.True(game.CanMove(T0, 4, T1));
        Assert.False(game.CanMove(T0, 3, PileId.Tableau(6)));
        Assert.True(game.CanMove(T0, 2, PileId.Tableau(6)));
    }

    [Fact]
    public void Nothing_to_activate_in_freecell()
    {
        var game = new FreeCellGame(1);

        Assert.All(game.Piles, p => Assert.False(game.CanActivate(p.Id)));
        Assert.False(game.TryActivate(T0));
    }

    [Fact]
    public void Illegal_moves_change_nothing()
    {
        var game = new FreeCellBuilder().Tableau(0, "8S").Tableau(1, "7C").Build();
        int changes = 0;
        game.StateChanged += (_, _) => changes++;

        Assert.False(game.TryMove(T1, 1, T0));
        Assert.False(game.TryMove(T0, 1, T0));
        Assert.False(game.TryMove(T0, 2, T1));
        Assert.Equal(0, changes);
        Assert.Equal(0, game.MoveCount);
    }

    // ---------- Safe auto-play ----------

    [Fact]
    public void Auto_play_sends_an_uncovered_ace_home_in_the_same_move()
    {
        var game = new FreeCellBuilder().Tableau(0, "AH", "7S").Tableau(1, "8D").Build(AutoPlay);

        Assert.True(game.TryMove(T0, 1, T1));

        Assert.True(game.GetPile(T0).IsEmpty);
        Assert.Equal(Parse("AH"), game.Foundations[0].Top?.Card);
        Assert.Equal(1, game.MoveCount);
    }

    [Fact]
    public void Auto_play_chains_through_cells_and_columns()
    {
        // Moving the 9S away uncovers the AH. Then the 2H in a cell follows, then the 3H (safe: both black 2s are home).
        var game = new FreeCellBuilder()
            .Foundation(1, "AC", "2C")
            .Foundation(2, "AS", "2S")
            .Cell(0, "2H")
            .Tableau(0, "3H", "AH", "9S")
            .Tableau(1, "10D")
            .Build(AutoPlay);

        Assert.True(game.TryMove(T0, 1, T1));

        var hearts = game.Foundations.Single(f => f.Top?.Card.Suit == Suit.Hearts);
        Assert.Equal(3, hearts.Count);
        Assert.True(game.GetPile(C0).IsEmpty);
        Assert.True(game.GetPile(T0).IsEmpty);
    }

    [Fact]
    public void Auto_play_holds_back_a_card_an_opposite_color_card_may_still_need()
    {
        // 3H fits, but the 2S is not home yet and could still go on it.
        var game = new FreeCellBuilder()
            .Foundation(0, "AH", "2H")
            .Foundation(1, "AC", "2C")
            .Foundation(2, "AS")
            .Tableau(0, "3H", "9S")
            .Tableau(1, "10D")
            .Build(AutoPlay);

        Assert.True(game.TryMove(T0, 1, T1));

        Assert.Equal(Parse("3H"), game.GetPile(T0).Top?.Card);
        Assert.Equal(2, game.Foundations[0].Count);
    }

    [Fact]
    public void Auto_play_is_off_when_the_option_is_off()
    {
        var game = new FreeCellBuilder().Tableau(0, "AH", "7S").Tableau(1, "8D").Build(NoAutoPlay);

        Assert.True(game.TryMove(T0, 1, T1));

        Assert.Equal(Parse("AH"), game.GetPile(T0).Top?.Card);
        Assert.All(game.Foundations, f => Assert.True(f.IsEmpty));
    }

    [Fact]
    public void One_undo_reverts_a_move_and_everything_it_auto_played()
    {
        var game = new FreeCellBuilder()
            .Cell(0, "2H")
            .Tableau(0, "AH", "7S")
            .Tableau(1, "8D")
            .Build(AutoPlay);
        string before = game.ToString();

        Assert.True(game.TryMove(T0, 1, T1));
        Assert.Equal(2, game.Foundations[0].Count);

        Assert.True(game.Undo());
        Assert.Equal(before, game.ToString());
        Assert.False(game.CanUndo);
        Assert.Equal(0, game.MoveCount);
    }

    // ---------- Undo ----------

    [Fact]
    public void Undo_restores_piles_and_move_count_one_step_at_a_time()
    {
        var game = new FreeCellBuilder().Tableau(0, "KS", "QH", "JC").Build();
        string start = game.ToString();

        game.TryMove(T0, 1, C0);
        string afterFirst = game.ToString();
        game.TryMove(T0, 1, C1);

        Assert.True(game.Undo());
        Assert.Equal(afterFirst, game.ToString());
        Assert.Equal(1, game.MoveCount);
        Assert.True(game.Undo());
        Assert.Equal(start, game.ToString());
        Assert.False(game.Undo());
    }

    [Fact]
    public void Undo_raises_state_changed()
    {
        var game = new FreeCellBuilder().Tableau(0, "KS", "QH").Build();
        game.TryMove(T0, 1, C0);
        int changes = 0;
        game.StateChanged += (_, _) => changes++;

        game.Undo();

        Assert.Equal(1, changes);
    }

    // ---------- Win and auto-complete ----------

    private static FreeCellBuilder NearlyWon() => new FreeCellBuilder()
        .FoundationUpTo(0, Suit.Clubs, Rank.Queen)
        .FoundationUpTo(1, Suit.Diamonds, Rank.Queen)
        .FoundationUpTo(2, Suit.Hearts, Rank.Queen)
        .FoundationUpTo(3, Suit.Spades, Rank.Jack);

    [Fact]
    public void Playing_the_last_card_wins_and_raises_won_once()
    {
        var game = NearlyWon().Tableau(0, "KC", "KD", "KH", "KS", "QS").Build();
        int wins = 0;
        game.Won += (_, _) => wins++;

        Assert.Equal(5, game.AutoComplete());

        Assert.True(game.IsWon);
        Assert.Equal(1, wins);
        Assert.False(game.CanAutoComplete);
    }

    [Fact]
    public void Won_fires_again_after_undo_and_replay()
    {
        var game = NearlyWon().FoundationUpTo(3, Suit.Spades, Rank.Queen)
            .Tableau(0, "KC", "KD", "KH").Cell(0, "KS").Build();
        int wins = 0;
        game.Won += (_, _) => wins++;

        game.AutoComplete();
        game.Undo();
        game.AutoComplete();

        Assert.Equal(2, wins);
    }

    [Fact]
    public void Auto_complete_needs_every_column_in_descending_order()
    {
        var sorted = NearlyWon().Tableau(0, "KC", "QS").Tableau(1, "KD").Cell(0, "KH").Tableau(2, "KS").Build();
        var unsorted = NearlyWon().Tableau(0, "QS", "KC").Tableau(1, "KD").Cell(0, "KH").Tableau(2, "KS").Build();

        Assert.True(sorted.CanAutoComplete);
        Assert.False(unsorted.CanAutoComplete);
        Assert.False(unsorted.AutoCompleteStep());
    }

    [Fact]
    public void Auto_complete_plays_the_lowest_card_first_one_step_at_a_time()
    {
        var game = NearlyWon().Tableau(0, "KC", "QS").Tableau(1, "KD").Cell(0, "KH").Tableau(2, "KS").Build(AutoPlay);

        Assert.True(game.AutoCompleteStep());

        Assert.Equal(Rank.Queen, game.Foundations[3].Top?.Card.Rank);
        Assert.Equal(1, game.Foundations.Sum(f => f.Count) - 47);
    }

    [Fact]
    public void Auto_complete_works_from_a_sorted_mixed_position()
    {
        // Columns descend in rank with mixed suits; everything must still play home.
        var game = new FreeCellBuilder()
            .FoundationUpTo(0, Suit.Clubs, Rank.Nine)
            .FoundationUpTo(1, Suit.Diamonds, Rank.Nine)
            .FoundationUpTo(2, Suit.Hearts, Rank.Nine)
            .FoundationUpTo(3, Suit.Spades, Rank.Nine)
            .Tableau(0, "KC", "KD", "QH", "JS", "10C")
            .Tableau(1, "KS", "QC", "QD", "JH", "10D")
            .Tableau(2, "KH", "QS", "JC", "JD", "10H", "10S")
            .Build();

        Assert.True(game.CanAutoComplete);
        Assert.Equal(16, game.AutoComplete());
        Assert.True(game.IsWon);
    }

    // ---------- Legal moves ----------

    [Fact]
    public void Legal_moves_include_cells_foundations_and_columns_but_never_from_foundations()
    {
        var game = new FreeCellBuilder()
            .Foundation(0, "AH")
            .Cell(0, "2H")
            .Tableau(0, "8S")
            .Tableau(1, "7D")
            .Build();

        var moves = game.GetLegalMoves().ToList();

        Assert.Contains(new Move(C0, 1, F0), moves);
        Assert.Contains(new Move(T1, 1, T0), moves);
        Assert.Contains(new Move(T0, 1, C1), moves);
        Assert.DoesNotContain(moves, m => m.From.Kind == PileKind.Foundation);
        Assert.All(moves, m => Assert.True(game.CanMove(m.From, m.CardCount, m.To)));
    }
}
