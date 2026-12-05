using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.FreeCell;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;
using PersonalSolitaire.Tests.FreeCell;
using PersonalSolitaire.ViewModels;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.ViewModels;

public class FreeCellViewModelTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId C0 = PileId.Cell(0);
    private static readonly PileId C1 = PileId.Cell(1);
    private static readonly PileId F0 = PileId.Foundation(0);

    // ---------- Board ----------

    [Fact]
    public void Board_has_cells_and_foundations_above_eight_columns()
    {
        var vm = new FreeCellViewModel(new Navigator(), new FreeCellOptions());

        Assert.Equal(980, vm.BoardWidth);
        Assert.Equal(700, vm.BoardHeight);
        Assert.Equal(16, vm.Piles.Count);
        Assert.Equal(Pile(vm, T0).X, Pile(vm, C0).X);
        Assert.Equal(Pile(vm, PileId.Tableau(4)).X, Pile(vm, F0).X);
        Assert.True(Pile(vm, C0).Y < Pile(vm, T0).Y);
        Assert.Equal("FreeCell", vm.Title);
        Assert.False(vm.ShowScore);
    }

    [Fact]
    public void Foundations_show_an_a_and_other_slots_are_blank()
    {
        var vm = Create(new FreeCellBuilder());

        Assert.Equal("A", Pile(vm, F0).SlotLabel);
        Assert.Equal("", Pile(vm, C0).SlotLabel);
        Assert.Equal("", Pile(vm, T0).SlotLabel);
    }

    [Fact]
    public void A_new_deal_animates_from_the_middle_in_deal_order()
    {
        var vm = new FreeCellViewModel(new Navigator(), new FreeCellOptions(AutoPlaySafeCards: false));

        var first = Pile(vm, T0).Cards[0];
        var second = Pile(vm, T1).Cards[0];
        var nextRow = Pile(vm, T0).Cards[1];

        Assert.All(vm.Piles.SelectMany(p => p.Cards), c => Assert.True(c.IsMoving));
        Assert.True(first.AnimationDelay < second.AnimationDelay);
        Assert.True(Pile(vm, PileId.Tableau(7)).Cards[0].AnimationDelay < nextRow.AnimationDelay);
    }

    [Fact]
    public void Long_columns_squeeze_to_stay_on_the_board()
    {
        string[] column = ["KS", "QH", "JC", "10D", "9S", "8H", "7C", "6D", "5S", "4H", "3C", "2D", "AS", "KH", "QC", "JD", "10S", "9H", "8C"];
        var vm = Create(new FreeCellBuilder().Tableau(0, column));

        var pile = Pile(vm, T0);
        Assert.True(pile.Y + pile.Cards[^1].Y + CardMetrics.CardHeight <= vm.BoardHeight);
    }

    // ---------- Clicks and drags ----------

    [Fact]
    public void Clicking_a_card_then_an_empty_cell_parks_it_there()
    {
        var vm = Create(new FreeCellBuilder().Tableau(0, "KS", "7D"));

        vm.ClickCard(Pile(vm, T0).Cards[1]);
        vm.ClickPile(Pile(vm, C0));

        Assert.Equal(Parse("7D"), vm.Game.GetPile(C0).Top?.Card);
        Assert.Equal(1, vm.MoveCount);
    }

    [Fact]
    public void Dragging_a_card_onto_a_free_cell_moves_it_there()
    {
        var vm = Create(new FreeCellBuilder().Tableau(1, "KS", "7D"));
        var card = Pile(vm, T1).Cards[1];
        var from = Pile(vm, T1);
        var to = Pile(vm, C1);

        Assert.True(vm.BeginDrag(card));
        vm.UpdateDrag(to.X - from.X, to.Y - (from.Y + card.Y));
        Assert.True(to.IsDropTarget);

        Assert.True(vm.EndDrag());
        Assert.Equal(Parse("7D"), vm.Game.GetPile(C1).Top?.Card);
    }

    [Fact]
    public void Dragging_a_cell_card_onto_a_column_moves_it_there()
    {
        var vm = Create(new FreeCellBuilder().Cell(0, "7D").Tableau(0, "8S"));
        var from = Pile(vm, C0);
        var to = Pile(vm, T0);

        Assert.True(vm.BeginDrag(from.Cards[0]));
        vm.UpdateDrag(to.X - from.X, to.Y + to.Cards[0].Y + 28 - from.Y);

        Assert.True(vm.EndDrag());
        Assert.Equal(2, vm.Game.GetPile(T0).Count);
        Assert.True(vm.Game.GetPile(C0).IsEmpty);
    }

    [Fact]
    public void A_run_longer_than_the_free_space_allows_cannot_be_picked_up()
    {
        // Three cells full, no empty columns: two cards at most.
        var builder = new FreeCellBuilder().FillCells("2C", "3C", "4C").Tableau(0, "9D", "8S", "7H").Tableau(1, "10C");
        for (int i = 2; i < 8; i++)
        {
            builder.Tableau(i, "KH", "3H");
        }

        var vm = Create(builder);

        Assert.False(vm.BeginDrag(Pile(vm, T0).Cards[0]));
        Assert.True(vm.BeginDrag(Pile(vm, T0).Cards[1]));
    }

    [Fact]
    public void Foundation_cards_cannot_be_picked_up()
    {
        var vm = Create(new FreeCellBuilder().Foundation(0, "AH"));

        Assert.False(vm.BeginDrag(Pile(vm, F0).Cards[0]));
    }

    [Fact]
    public void Double_click_sends_a_card_to_a_foundation_when_it_fits()
    {
        var vm = Create(new FreeCellBuilder().Tableau(0, "KS", "AD"));

        vm.DoubleClickCard(Pile(vm, T0).Cards[1]);

        Assert.Equal(Parse("AD"), vm.Game.GetPile(F0).Top?.Card);
    }

    [Fact]
    public void Double_click_otherwise_parks_the_card_in_a_free_cell()
    {
        var vm = Create(new FreeCellBuilder().Cell(0, "2C").Tableau(0, "KS", "7D"));

        vm.DoubleClickCard(Pile(vm, T0).Cards[1]);

        Assert.Equal(Parse("7D"), vm.Game.GetPile(C1).Top?.Card);
    }

    [Fact]
    public void Double_click_on_a_covered_card_does_nothing()
    {
        var vm = Create(new FreeCellBuilder().Tableau(0, "KS", "7D"));

        vm.DoubleClickCard(Pile(vm, T0).Cards[0]);

        Assert.Equal(0, vm.MoveCount);
    }

    // ---------- Auto-play ----------

    [Fact]
    public void Auto_played_cards_slide_with_the_move_and_undo_in_one_step()
    {
        var vm = Create(new FreeCellBuilder().Tableau(0, "AH", "7S").Tableau(1, "8D"), new FreeCellOptions(AutoPlaySafeCards: true));

        vm.ClickCard(Pile(vm, T0).Cards[1]);
        vm.ClickCard(Pile(vm, T1).Cards[0]);

        Assert.True(Pile(vm, T1).Cards[1].IsMoving);
        Assert.True(Pile(vm, F0).Cards[0].IsMoving);
        Assert.Equal(1, vm.MoveCount);

        vm.UndoCommand.Execute(null);
        Assert.Equal(2, vm.Game.GetPile(T0).Count);
        Assert.True(vm.Game.GetPile(F0).IsEmpty);
        Assert.False(vm.UndoCommand.CanExecute(null));
    }

    [Fact]
    public void Cards_auto_played_together_land_one_after_another_and_wait_visibly()
    {
        // Moving the 9S uncovers the AH; the 2H in a cell follows it home.
        var vm = Create(
            new FreeCellBuilder().Cell(0, "2H").Tableau(0, "AH", "9S").Tableau(1, "10D"),
            new FreeCellOptions(AutoPlaySafeCards: true));

        vm.ClickCard(Pile(vm, T0).Cards[1]);
        vm.ClickCard(Pile(vm, T1).Cards[0]);

        var hearts = Pile(vm, F0).Cards;
        Assert.Equal(TimeSpan.Zero, hearts[0].AnimationDelay);
        Assert.True(hearts[1].AnimationDelay > hearts[0].AnimationDelay);
        Assert.All(hearts, c => Assert.False(c.IsBeingDealt));
        Assert.Equal(TimeSpan.Zero, Pile(vm, T1).Cards[1].AnimationDelay);
    }

    [Fact]
    public void Only_the_deal_marks_cards_as_being_dealt()
    {
        var vm = new FreeCellViewModel(new Navigator(), new FreeCellOptions());

        Assert.All(vm.Piles.SelectMany(p => p.Cards), c => Assert.True(c.IsBeingDealt));
        vm.DoubleClickCard(Pile(vm, T0).Cards[^1]);
        Assert.All(vm.Piles.SelectMany(p => p.Cards), c => Assert.False(c.IsBeingDealt));
    }

    // ---------- Status, hints, auto-finish ----------

    [Fact]
    public void Status_bar_says_how_many_cards_can_move()
    {
        // A 4S for the filler 3H to go on, so the position isn't stuck even with every cell full.
        var builder = new FreeCellBuilder().Tableau(0, "4S");
        for (int i = 1; i < 8; i++)
        {
            builder.Tableau(i, "KH", "3H");
        }

        Assert.Equal("Can move 5 cards at once", Create(builder).InfoText);
        Assert.Equal("Can move 1 card at a time", Create(builder.FillCells("2C", "3C", "4C", "5C")).InfoText);
    }

    [Fact]
    public void A_stuck_position_says_so()
    {
        // Nothing in the cells or on the columns fits anywhere.
        var builder = new FreeCellBuilder().FillCells("QC", "QS", "10C", "10S");
        for (int i = 0; i < 8; i++)
        {
            builder.Tableau(i, "KH", "3H");
        }

        Assert.Equal(CardGameViewModel.StuckMessage, Create(builder).StatusMessage);
    }

    [Fact]
    public void Hint_highlights_the_card_and_its_destination()
    {
        var vm = Create(new FreeCellBuilder().Tableau(0, "KS", "AD"));

        vm.HintCommand.Execute(null);

        Assert.True(Pile(vm, T0).Cards[1].IsSelected);
        Assert.False(Pile(vm, T0).Cards[0].IsSelected);
        Assert.True(Pile(vm, F0).IsDropTarget);
    }

    [Fact]
    public void Hint_with_nothing_useful_says_so()
    {
        // The 7C could be parked, but nothing under it could then go anywhere.
        var builder = new FreeCellBuilder().Tableau(0, "4D", "9H", "7C").Tableau(1, "QD", "5S");
        for (int i = 2; i < 8; i++)
        {
            builder.Tableau(i, "KH", "3H");
        }

        var vm = Create(builder);
        vm.HintCommand.Execute(null);

        Assert.Equal("No useful moves found.", vm.StatusMessage);
    }

    [Fact]
    public void Auto_finish_plays_out_a_sorted_position_and_wins()
    {
        var vm = Create(NearlyWon().Tableau(0, "KC", "KD", "KH", "KS", "QS"));

        Assert.True(vm.CanAutoFinish);
        vm.AutoFinishCommand.Execute(null);
        while (vm.AutoFinishStep())
        {
        }

        Assert.True(vm.IsWon);
        Assert.Equal("", vm.StatusMessage);
        Assert.Equal("", vm.InfoText);
    }

    // ---------- Statistics ----------

    [Fact]
    public void Games_are_recorded_under_freecell_without_a_score()
    {
        using var temp = new TempFolder();
        var stats = new StatisticsService(new JsonFileStore<StatisticsData>(temp.File("statistics.json")));
        var vm = Create(NearlyWon().Tableau(0, "KC", "KD", "KH", "KS", "QS"), stats: stats);

        Assert.Equal("freecell", vm.StatisticsKey);
        vm.AutoFinishCommand.Execute(null);
        while (vm.AutoFinishStep())
        {
        }

        var record = stats.Get("freecell");
        Assert.Equal(1, record.Played);
        Assert.Equal(1, record.Won);
        Assert.Null(record.BestScore);
        Assert.Equal(5, record.FewestMoves);
    }

    [Fact]
    public void Restart_redeals_the_same_seed_with_the_same_options()
    {
        var vm = new FreeCellViewModel(new Navigator(), new FreeCellGame(55, new FreeCellOptions(AutoPlaySafeCards: false)));
        string? dealt = vm.Game.ToString();
        vm.DoubleClickCard(Pile(vm, T0).Cards[^1]);

        vm.RestartCommand.Execute(null);

        Assert.Equal(55, vm.Game.Seed);
        Assert.Equal(dealt, vm.Game.ToString());
        Assert.False(vm.Options.AutoPlaySafeCards);
        Assert.Equal(0, vm.MoveCount);
    }

    private static FreeCellBuilder NearlyWon() => new FreeCellBuilder()
        .FoundationUpTo(0, Suit.Clubs, Rank.Queen)
        .FoundationUpTo(1, Suit.Diamonds, Rank.Queen)
        .FoundationUpTo(2, Suit.Hearts, Rank.Queen)
        .FoundationUpTo(3, Suit.Spades, Rank.Jack);

    private static FreeCellViewModel Create(FreeCellBuilder builder, FreeCellOptions? options = null, StatisticsService? stats = null) =>
        new(new Navigator(), builder.Build(options), stats);

    private static PileViewModel Pile(FreeCellViewModel vm, PileId id) => vm.Piles.Single(p => p.Id == id);
}

public class FreeCellMenuTests
{
    [Fact]
    public void The_menu_lists_klondike_then_freecell_then_spider()
    {
        var tiles = GameTiles.CreateAll();

        Assert.Equal(["klondike", "freecell", "spider"], tiles.Select(t => t.Definition.Id));
        Assert.IsType<FreeCellTileViewModel>(tiles[1]);
    }

    [Fact]
    public void Auto_play_is_on_by_default_and_the_choice_is_remembered()
    {
        using var temp = new TempFolder();
        var services = CreateServices(temp);
        var tile = new FreeCellTileViewModel(services);
        Assert.True(tile.AutoPlay);

        tile.AutoPlay = false;

        var reloaded = CreateServices(temp);
        Assert.False(reloaded.Settings.Current.FreeCellAutoPlay);
        Assert.False(new FreeCellTileViewModel(reloaded).AutoPlay);
        Assert.False(tile.Options.AutoPlaySafeCards);
    }

    [Fact]
    public void Playing_freecell_opens_its_screen_with_the_chosen_options_and_is_remembered()
    {
        using var temp = new TempFolder();
        var services = CreateServices(temp);
        var navigator = new Navigator();
        var menu = new MenuViewModel(navigator, GameTiles.CreateAll(services), exit: () => { }, services.Settings);
        var tile = (FreeCellTileViewModel)menu.Tiles.Single(t => t.Definition.Id == "freecell");
        tile.AutoPlay = false;
        menu.SelectedTile = tile;

        menu.PlayCommand.Execute(null);

        var screen = Assert.IsType<FreeCellViewModel>(navigator.CurrentViewModel);
        Assert.False(screen.Options.AutoPlaySafeCards);
        Assert.Equal("freecell", CreateServices(temp).Settings.Current.LastGameId);
    }

    [Fact]
    public void The_tile_summarises_results_with_time_and_fewest_moves()
    {
        var empty = new GameRecord();
        var some = new GameRecord { Played = 3, Won = 2, CurrentStreak = 2, BestStreak = 2, BestTimeSeconds = 245, FewestMoves = 87 };

        Assert.Equal("No FreeCell games played yet.", FreeCellTileViewModel.Describe(empty));
        Assert.Equal(
            "Played 3  ·  won 2 (67%)  ·  streak 2 (best 2)  ·  best time 4:05  ·  fewest moves 87",
            FreeCellTileViewModel.Describe(some));
    }

    private static AppServices CreateServices(TempFolder temp) => new(
        new SettingsService(new JsonFileStore<AppSettings>(temp.File("settings.json"))),
        new StatisticsService(new JsonFileStore<StatisticsData>(temp.File("statistics.json"))));
}

