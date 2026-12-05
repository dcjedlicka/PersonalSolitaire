using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;
using PersonalSolitaire.Tests.Klondike;
using PersonalSolitaire.ViewModels;

namespace PersonalSolitaire.Tests.ViewModels;

public class KlondikeHintViewModelTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);

    [Fact]
    public void Hint_highlights_the_cards_to_move_and_their_destination()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "-2C", "QH"));

        vm.HintCommand.Execute(null);

        Assert.True(Pile(vm, T1).Cards[1].IsSelected);
        Assert.False(Pile(vm, T1).Cards[0].IsSelected);
        Assert.True(Pile(vm, T0).IsDropTarget);
    }

    [Fact]
    public void Hint_points_at_the_stock_when_drawing_is_the_only_option()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "-AH", "5C").Stock("4D"));

        vm.HintCommand.Execute(null);

        Assert.True(Pile(vm, PileId.Stock).IsDropTarget);
    }

    [Fact]
    public void Any_click_clears_the_hint()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "-2C", "QH"));
        vm.HintCommand.Execute(null);

        vm.ClickPile(Pile(vm, PileId.Tableau(4)));

        Assert.False(Pile(vm, T0).IsDropTarget);
        Assert.DoesNotContain(Pile(vm, T1).Cards, c => c.IsSelected);
    }

    [Fact]
    public void A_stuck_position_says_so_in_the_status_bar()
    {
        var stuck = Create(new KlondikeBuilder().Tableau(0, "-AH", "5C").Tableau(1, "-2H", "9D"));
        var fine = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH"));

        Assert.Equal(KlondikeViewModel.StuckMessage, stuck.StatusMessage);
        Assert.Equal("", fine.StatusMessage);
    }

    private static KlondikeViewModel Create(KlondikeBuilder builder) => new(new Navigator(), builder.Build());

    private static PileViewModel Pile(KlondikeViewModel vm, PileId id) => vm.Piles.Single(p => p.Id == id);
}

public class KlondikeStatisticsViewModelTests
{
    [Fact]
    public void A_game_counts_as_played_on_its_first_move_only()
    {
        using var temp = new TempFolder();
        var stats = CreateStats(temp);
        var vm = new KlondikeViewModel(new Navigator(), new KlondikeBuilder().Stock("AC", "2C", "3C").Build(), stats);

        Assert.Equal(0, stats.Get(vm.StatisticsKey).Played);
        Draw(vm);
        Draw(vm);

        Assert.Equal(1, stats.Get("klondike-draw1").Played);
    }

    [Fact]
    public void A_win_is_recorded_once_even_if_undone_and_won_again()
    {
        using var temp = new TempFolder();
        var stats = CreateStats(temp);
        var vm = new KlondikeViewModel(new Navigator(), NearlyWon().Build(), stats);

        vm.DoubleClickCard(Pile(vm, PileId.Tableau(0)).Cards[0]);
        Assert.True(vm.IsWon);
        vm.UndoCommand.Execute(null);
        vm.DoubleClickCard(Pile(vm, PileId.Tableau(0)).Cards[0]);

        var record = stats.Get(vm.StatisticsKey);
        Assert.Equal(1, record.Played);
        Assert.Equal(1, record.Won);
        Assert.Equal(1, record.CurrentStreak);
    }

    [Fact]
    public void Beating_a_previous_best_shows_a_note_on_the_win_screen()
    {
        using var temp = new TempFolder();
        var stats = CreateStats(temp);
        stats.RecordStart("klondike-draw1");
        stats.RecordWin("klondike-draw1", score: 5, TimeSpan.FromMinutes(10), moves: 200);

        var vm = new KlondikeViewModel(new Navigator(), NearlyWon().Build(), stats);
        vm.DoubleClickCard(Pile(vm, PileId.Tableau(0)).Cards[0]);

        Assert.True(vm.HasWinNote);
        Assert.Contains("best time", vm.WinNote);
        Assert.Contains("best score", vm.WinNote);
        Assert.Contains("Fewest moves", vm.WinNote);
    }

    [Fact]
    public void Draw_three_is_tracked_separately()
    {
        var vm = new KlondikeViewModel(new Navigator(), new KlondikeBuilder().Build(new KlondikeOptions(DrawCount: 3)));

        Assert.Equal("klondike-draw3", vm.StatisticsKey);
    }

    [Fact]
    public void The_menu_tile_summarises_results_for_its_options()
    {
        var empty = new GameRecord();
        var some = new GameRecord { Played = 4, Won = 1, CurrentStreak = 1, BestStreak = 1, BestTimeSeconds = 185, BestScore = 640 };

        Assert.Equal("No Draw 1 games played yet.", KlondikeTileViewModel.Describe(empty, 1));
        Assert.Equal(
            "Draw 3: played 4  ·  won 1 (25%)  ·  streak 1 (best 1)  ·  best time 3:05  ·  best score 640",
            KlondikeTileViewModel.Describe(some, 3));
    }

    private static KlondikeBuilder NearlyWon() => new KlondikeBuilder()
        .FoundationUpTo(0, Suit.Clubs, Rank.King)
        .FoundationUpTo(1, Suit.Diamonds, Rank.King)
        .FoundationUpTo(2, Suit.Hearts, Rank.King)
        .FoundationUpTo(3, Suit.Spades, Rank.Queen)
        .Tableau(0, "KS");

    private static void Draw(KlondikeViewModel vm) => vm.ClickPile(Pile(vm, PileId.Stock));

    private static StatisticsService CreateStats(TempFolder temp) =>
        new(new JsonFileStore<StatisticsData>(temp.File("statistics.json")));

    private static PileViewModel Pile(KlondikeViewModel vm, PileId id) => vm.Piles.Single(p => p.Id == id);
}

public class MenuSettingsTests
{
    [Fact]
    public void Draw_three_choice_is_remembered()
    {
        using var temp = new TempFolder();
        var services = CreateServices(temp);

        var tile = new KlondikeTileViewModel(services) { DrawThree = true };

        var reloaded = CreateServices(temp);
        Assert.True(reloaded.Settings.Current.KlondikeDrawThree);
        Assert.True(new KlondikeTileViewModel(reloaded).DrawThree);
        Assert.Equal(3, tile.Options.DrawCount);
    }

    [Fact]
    public void Playing_remembers_the_game_and_the_menu_reselects_it()
    {
        using var temp = new TempFolder();
        var services = CreateServices(temp);
        var navigator = new Navigator();
        var menu = new MenuViewModel(navigator, GameTiles.CreateAll(services), exit: () => { }, services.Settings);

        menu.PlayCommand.Execute(null);

        Assert.IsType<KlondikeViewModel>(navigator.CurrentViewModel);
        var reloaded = CreateServices(temp);
        Assert.Equal("klondike", reloaded.Settings.Current.LastGameId);
        var newMenu = new MenuViewModel(navigator, GameTiles.CreateAll(reloaded), exit: () => { }, reloaded.Settings);
        Assert.Equal("klondike", newMenu.SelectedTile?.Definition.Id);
    }

    private static AppServices CreateServices(TempFolder temp) => new(
        new SettingsService(new JsonFileStore<AppSettings>(temp.File("settings.json"))),
        new StatisticsService(new JsonFileStore<StatisticsData>(temp.File("statistics.json"))));
}

public class KlondikeAnimationTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private const double Column = KlondikeLayout.CardWidth + KlondikeLayout.Gap;

    [Fact]
    public void A_new_deal_slides_tableau_cards_out_from_the_stock_in_deal_order()
    {
        var vm = new KlondikeViewModel(new Navigator(), new KlondikeGame(seed: 9));
        var stock = KlondikeLayout.PilePosition(PileId.Stock);

        var first = Pile(vm, T0).Cards[0];
        var last = Pile(vm, PileId.Tableau(6)).Cards[6];

        Assert.Equal(stock.X - (Pile(vm, T0).X + first.X), first.FromX);
        Assert.Equal(TimeSpan.Zero, first.AnimationDelay);
        Assert.True(last.AnimationDelay > first.AnimationDelay);
        Assert.All(Pile(vm, PileId.Stock).Cards, c => Assert.False(c.IsMoving));
    }

    [Fact]
    public void A_moved_card_slides_from_its_old_spot_and_nothing_else_moves()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH").Tableau(2, "5D"));
        vm.ClickCard(Pile(vm, T1).Cards[0]);
        vm.ClickCard(Pile(vm, T0).Cards[0]);

        var moved = Pile(vm, T0).Cards[1];
        Assert.Equal(Column, moved.FromX);                           // came from one column to the right
        Assert.Equal(-KlondikeLayout.FaceUpOffset, moved.FromY);     // and one fan step higher
        Assert.False(Pile(vm, T0).Cards[0].IsMoving);
        Assert.False(Pile(vm, PileId.Tableau(2)).Cards[0].IsMoving);
        Assert.True(Pile(vm, T0).ZIndex > Pile(vm, PileId.Tableau(2)).ZIndex); // drawn above while it slides
    }

    [Fact]
    public void Selecting_a_card_does_not_animate_anything()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH"));
        vm.ClickCard(Pile(vm, T1).Cards[0]);

        Assert.DoesNotContain(vm.Piles.SelectMany(p => p.Cards), c => c.IsMoving);
    }

    [Fact]
    public void A_rejected_drop_slides_back_from_where_it_was_let_go()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH"));
        vm.BeginDrag(Pile(vm, T1).Cards[0]);
        vm.UpdateDrag(10, 300);
        vm.EndDrag();

        var card = Pile(vm, T1).Cards[0];
        Assert.Equal(10, card.FromX);
        Assert.Equal(300, card.FromY);
    }

    private static KlondikeViewModel Create(KlondikeBuilder builder) => new(new Navigator(), builder.Build());


    private static PileViewModel Pile(KlondikeViewModel vm, PileId id) => vm.Piles.Single(p => p.Id == id);
}
