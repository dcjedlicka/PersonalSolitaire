using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.Spider;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;
using PersonalSolitaire.Tests.Spider;
using PersonalSolitaire.ViewModels;

namespace PersonalSolitaire.Tests.ViewModels;

public class SpiderViewModelTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId T2 = PileId.Tableau(2);
    private static readonly PileId T9 = PileId.Tableau(9);
    private static readonly PileId F0 = PileId.Foundation(0);
    private static readonly PileId Stock = PileId.Stock;

    private static readonly int[] Rest = [2, 3, 4, 5, 6, 7, 8, 9];

    // ---------- Board ----------

    [Fact]
    public void Board_has_the_stock_and_eight_foundations_above_ten_columns()
    {
        var vm = new SpiderViewModel(new Navigator(), new SpiderOptions());

        Assert.Equal(1184, vm.BoardWidth);
        Assert.Equal(760, vm.BoardHeight);
        Assert.Equal(19, vm.Piles.Count);
        Assert.Equal(Pile(vm, T0).X, Pile(vm, Stock).X);
        Assert.Equal(Pile(vm, T2).X, Pile(vm, F0).X);
        Assert.Equal(Pile(vm, T9).X, Pile(vm, PileId.Foundation(7)).X);
        Assert.True(Pile(vm, Stock).Y < Pile(vm, T0).Y);
        Assert.Equal("Spider · 1 Suit", vm.Title);
        Assert.True(vm.ShowScore);
        Assert.Equal(500, vm.Score);
    }

    [Theory]
    [InlineData(2, "Spider · 2 Suits", "spider-2suit")]
    [InlineData(4, "Spider · 4 Suits", "spider-4suit")]
    public void Title_and_statistics_key_follow_the_suit_count(int suitCount, string title, string key)
    {
        var vm = new SpiderViewModel(new Navigator(), new SpiderOptions(suitCount));

        Assert.Equal(title, vm.Title);
        Assert.Equal(key, vm.StatisticsKey);
    }

    [Fact]
    public void The_stock_shows_one_packet_per_deal_left()
    {
        var vm = new SpiderViewModel(new Navigator(), new SpiderOptions());
        var stock = Pile(vm, Stock).Cards;

        Assert.Equal(0, stock[0].X);
        Assert.Equal(4 * SpiderLayout.StockPacketOffset, stock[^1].X);
        Assert.Equal(stock[^10].X, stock[^1].X);
        Assert.All(stock, c => Assert.False(c.IsFaceUp));
    }

    [Fact]
    public void A_new_deal_animates_from_the_stock_in_deal_order()
    {
        var vm = new SpiderViewModel(new Navigator(), new SpiderOptions());

        var first = Pile(vm, T0).Cards[0];
        var lastInRow = Pile(vm, T9).Cards[0];
        var nextRow = Pile(vm, T0).Cards[1];

        Assert.True(first.IsBeingDealt);
        Assert.True(first.IsMoving);
        Assert.True(first.AnimationDelay < lastInRow.AnimationDelay);
        Assert.True(lastInRow.AnimationDelay < nextRow.AnimationDelay);
    }

    [Fact]
    public void Long_columns_squeeze_to_stay_on_the_board()
    {
        string[] column = ["-KC", "-KC", "-KC", "-KC", "-KC", .. SpiderBuilder.Run('S', 13, 1), .. SpiderBuilder.Run('H', 13, 6)];
        var vm = Create(new SpiderBuilder().Tableau(0, column));

        var pile = Pile(vm, T0);
        Assert.True(pile.Y + pile.Cards[^1].Y + CardMetrics.CardHeight <= vm.BoardHeight);
    }

    [Fact]
    public void Slots_are_blank()
    {
        var vm = Create(new SpiderBuilder());

        Assert.All(vm.Piles, p => Assert.Equal("", p.SlotLabel));
    }

    // ---------- Clicks and drags ----------

    [Fact]
    public void Clicking_a_run_then_a_column_moves_the_run()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "KC", "9S", "8S").Tableau(1, "10H"));

        vm.ClickCard(Pile(vm, T0).Cards[1]);
        vm.ClickCard(Pile(vm, T1).Cards[0]);

        Assert.Equal(3, vm.Game.GetPile(T1).Count);
        Assert.Equal(1, vm.MoveCount);
        Assert.Equal(499, vm.Score);
    }

    [Fact]
    public void A_mixed_suit_group_cannot_be_dragged_from_below_the_break()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "9H", "8S"));

        Assert.False(vm.BeginDrag(Pile(vm, T0).Cards[0]));
        Assert.True(vm.BeginDrag(Pile(vm, T0).Cards[1]));
    }

    [Fact]
    public void Dragging_a_card_onto_one_rank_higher_moves_it()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "9H").Tableau(1, "10S"));
        var card = Pile(vm, T0).Cards[0];
        var from = Pile(vm, T0);
        var to = Pile(vm, T1);

        Assert.True(vm.BeginDrag(card));
        vm.UpdateDrag(to.X - from.X, to.Y + 28 - from.Y);
        Assert.True(to.IsDropTarget);

        Assert.True(vm.EndDrag());
        Assert.Equal(2, vm.Game.GetPile(T1).Count);
    }

    [Fact]
    public void Two_copies_of_a_card_animate_independently()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "9S").Tableau(1, "9S").Tableau(2, "10H"));

        vm.ClickCard(Pile(vm, T0).Cards[0]);
        vm.ClickCard(Pile(vm, T2).Cards[0]);

        Assert.True(Pile(vm, T2).Cards[1].IsMoving);
        Assert.False(Pile(vm, T1).Cards[0].IsMoving);
        Assert.NotEqual(Pile(vm, T2).Cards[1].Card, Pile(vm, T1).Cards[0].Card);
    }

    // ---------- Stock ----------

    [Fact]
    public void Clicking_the_stock_deals_a_card_to_every_column_left_to_right()
    {
        var vm = new SpiderViewModel(new Navigator(), new SpiderGame(5));

        vm.ClickPile(Pile(vm, Stock));

        Assert.Equal(1, vm.MoveCount);
        Assert.Equal(40, Pile(vm, Stock).Cards.Count);
        var firstDealt = Pile(vm, T0).Cards[^1];
        var lastDealt = Pile(vm, T9).Cards[^1];
        Assert.True(firstDealt.IsMoving);
        Assert.True(lastDealt.IsMoving);
        Assert.False(firstDealt.IsBeingDealt);
        Assert.Equal(TimeSpan.Zero, firstDealt.AnimationDelay);
        Assert.Equal(TimeSpan.FromMilliseconds(45 * 9), lastDealt.AnimationDelay);
        Assert.Equal(TimeSpan.Zero, Pile(vm, T0).Cards[0].AnimationDelay);
    }

    [Fact]
    public void Clicking_a_stock_card_deals_too()
    {
        var vm = new SpiderViewModel(new Navigator(), new SpiderGame(5));

        vm.ClickCard(Pile(vm, Stock).Cards[^1]);
        vm.DoubleClickCard(Pile(vm, Stock).Cards[^1]);

        Assert.Equal(2, vm.MoveCount);
    }

    [Fact]
    public void A_refused_deal_says_why_until_the_next_action()
    {
        var vm = Create(new SpiderBuilder()
            .Tableau(1, "KD", "QC", "JD")
            .FillColumns("KC", Rest)
            .Stock("2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D", "2D"));

        vm.ClickPile(Pile(vm, Stock));

        Assert.Equal(SpiderViewModel.FillColumnsMessage, vm.StatusMessage);
        Assert.Equal(0, vm.MoveCount);

        vm.ClickPile(Pile(vm, T0));
        Assert.Equal("", vm.StatusMessage);
    }

    [Fact]
    public void Clicking_an_empty_stock_says_nothing()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "7S").Tableau(1, "8S").FillColumns("KC", Rest));

        vm.ClickPile(Pile(vm, Stock));

        Assert.Equal("", vm.StatusMessage);
    }

    // ---------- Double-click ----------

    [Fact]
    public void Double_click_sends_a_card_to_the_same_suit_column_first()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "7S").Tableau(1, "8H").Tableau(2, "8S"));

        vm.DoubleClickCard(Pile(vm, T0).Cards[0]);

        Assert.Equal(2, vm.Game.GetPile(T2).Count);
        Assert.Single(vm.Game.GetPile(T1).Cards);
    }

    [Fact]
    public void Double_click_on_a_run_moves_the_whole_run()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "KC", "7S", "6S").Tableau(1, "8S"));

        vm.DoubleClickCard(Pile(vm, T0).Cards[1]);

        Assert.Equal(3, vm.Game.GetPile(T1).Count);
        Assert.Single(vm.Game.GetPile(T0).Cards);
    }

    [Fact]
    public void Double_click_below_a_suit_break_does_nothing()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "7H", "6S").Tableau(1, "8S"));

        vm.DoubleClickCard(Pile(vm, T0).Cards[0]);

        Assert.Equal(0, vm.MoveCount);
    }

    [Fact]
    public void Double_click_with_nowhere_to_go_does_nothing()
    {
        var vm = Create(new SpiderBuilder().FillColumns("KC", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9));

        vm.DoubleClickCard(Pile(vm, T0).Cards[0]);

        Assert.Equal(0, vm.MoveCount);
    }

    // ---------- Completed runs ----------

    [Fact]
    public void A_completed_run_slides_home_ace_first_and_undoes_in_one_step()
    {
        var vm = Create(new SpiderBuilder()
            .Tableau(0, ["-5C", .. SpiderBuilder.Run('S', 13, 2)])
            .Tableau(1, "AS"));

        vm.ClickCard(Pile(vm, T1).Cards[0]);
        vm.ClickCard(Pile(vm, T0).Cards[^1]);

        var home = Pile(vm, F0).Cards;
        Assert.Equal(13, home.Count);
        Assert.All(home, c => Assert.True(c.IsMoving));
        Assert.Equal(TimeSpan.Zero, home[0].AnimationDelay);
        Assert.True(home[12].AnimationDelay > home[0].AnimationDelay);
        Assert.Equal(599, vm.Score);
        Assert.Equal("No deals left  ·  1 of 8 runs complete", vm.InfoText);

        vm.UndoCommand.Execute(null);
        Assert.Empty(Pile(vm, F0).Cards);
        Assert.Equal(13, vm.Game.GetPile(T0).Count);
        Assert.False(vm.UndoCommand.CanExecute(null));
    }

    // ---------- Status and hints ----------

    [Fact]
    public void Status_bar_shows_deals_left_and_runs_complete()
    {
        var vm = new SpiderViewModel(new Navigator(), new SpiderOptions());

        Assert.Equal("5 deals left  ·  0 of 8 runs complete", vm.InfoText);
        Assert.Equal("", vm.StatusMessage);
        Assert.False(vm.CanAutoFinish);
    }

    [Fact]
    public void A_stuck_position_says_so()
    {
        var vm = Create(new SpiderBuilder().FillColumns("KC", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9));

        Assert.Equal(CardGameViewModel.StuckMessage, vm.StatusMessage);
    }

    [Fact]
    public void Hint_highlights_the_card_and_its_destination()
    {
        var vm = Create(new SpiderBuilder().Tableau(0, "7S").Tableau(1, "8S").FillColumns("KC", Rest).Stock("2D"));

        vm.HintCommand.Execute(null);

        Assert.True(Pile(vm, T0).Cards[0].IsSelected);
        Assert.True(Pile(vm, T1).IsDropTarget);
    }

    [Fact]
    public void Hint_points_at_the_stock_when_dealing_is_best()
    {
        var vm = Create(new SpiderBuilder().FillColumns("KC", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9).Stock("2D"));

        vm.HintCommand.Execute(null);

        Assert.True(Pile(vm, Stock).IsDropTarget);
    }

    // ---------- Statistics and restart ----------

    [Fact]
    public void A_win_is_recorded_under_the_suit_count_with_its_score()
    {
        using var temp = new TempFolder();
        var stats = new StatisticsService(new JsonFileStore<StatisticsData>(temp.File("statistics.json")));
        var builder = new SpiderBuilder();
        for (int i = 0; i < 7; i++)
        {
            builder.CompletedRun(i, Suit.Spades);
        }

        var vm = Create(builder.Tableau(0, SpiderBuilder.Run('S', 13, 2)).Tableau(1, "AS"), stats);

        vm.DoubleClickCard(Pile(vm, T1).Cards[0]);

        Assert.True(vm.IsWon);
        var record = stats.Get("spider-1suit");
        Assert.Equal(1, record.Played);
        Assert.Equal(1, record.Won);
        Assert.Equal(599, record.BestScore);
        Assert.Equal(1, record.FewestMoves);
        Assert.Equal("", vm.InfoText);
    }

    [Fact]
    public void Restart_redeals_the_same_seed_with_the_same_options()
    {
        var vm = new SpiderViewModel(new Navigator(), new SpiderGame(55, new SpiderOptions(2)));
        string? dealt = vm.Game.ToString();
        vm.ClickPile(Pile(vm, Stock));

        vm.RestartCommand.Execute(null);

        Assert.Equal(55, vm.Game.Seed);
        Assert.Equal(dealt, vm.Game.ToString());
        Assert.Equal(2, vm.Options.SuitCount);
        Assert.Equal(0, vm.MoveCount);
        Assert.Equal(500, vm.Score);
    }

    private static SpiderViewModel Create(SpiderBuilder builder, StatisticsService? stats = null) =>
        new(new Navigator(), builder.Build(), stats);

    private static PileViewModel Pile(SpiderViewModel vm, PileId id) => vm.Piles.Single(p => p.Id == id);
}

public class SpiderMenuTests
{
    [Fact]
    public void One_suit_is_the_default_and_the_choice_is_remembered()
    {
        using var temp = new TempFolder();
        var tile = new SpiderTileViewModel(CreateServices(temp));
        Assert.Equal(1, tile.SuitCount);
        Assert.True(tile.OneSuit);

        tile.FourSuits = true;

        Assert.Equal(4, tile.SuitCount);
        Assert.False(tile.OneSuit);
        Assert.Equal(4, tile.Options.SuitCount);
        var reloaded = CreateServices(temp);
        Assert.Equal(4, reloaded.Settings.Current.SpiderSuitCount);
        Assert.True(new SpiderTileViewModel(reloaded).FourSuits);
    }

    [Fact]
    public void Unchecking_a_radio_button_changes_nothing()
    {
        var tile = new SpiderTileViewModel { TwoSuits = true };

        tile.TwoSuits = false;

        Assert.Equal(2, tile.SuitCount);
    }

    [Fact]
    public void A_suit_count_spider_does_not_offer_falls_back_to_one()
    {
        using var temp = new TempFolder();
        var services = CreateServices(temp);
        services.Settings.Current.SpiderSuitCount = 3;
        services.Settings.Save();

        Assert.Equal(1, new SpiderTileViewModel(CreateServices(temp)).SuitCount);
    }

    [Fact]
    public void Playing_spider_opens_its_screen_with_the_chosen_suits_and_is_remembered()
    {
        using var temp = new TempFolder();
        var services = CreateServices(temp);
        var navigator = new Navigator();
        var menu = new MenuViewModel(navigator, GameTiles.CreateAll(services), exit: () => { }, services.Settings);
        var tile = (SpiderTileViewModel)menu.Tiles.Single(t => t.Definition.Id == "spider");
        tile.TwoSuits = true;
        menu.SelectedTile = tile;

        menu.PlayCommand.Execute(null);

        var screen = Assert.IsType<SpiderViewModel>(navigator.CurrentViewModel);
        Assert.Equal(2, screen.Options.SuitCount);
        Assert.Equal("spider", CreateServices(temp).Settings.Current.LastGameId);
    }

    [Fact]
    public void The_tile_summarises_results_for_the_chosen_suit_count()
    {
        var empty = new GameRecord();
        var some = new GameRecord { Played = 4, Won = 1, CurrentStreak = 0, BestStreak = 1, BestTimeSeconds = 605, BestScore = 1123 };

        Assert.Equal("No 2 suits games played yet.", SpiderTileViewModel.Describe(empty, 2));
        Assert.Equal("No 1 suit games played yet.", SpiderTileViewModel.Describe(empty, 1));
        Assert.Equal(
            "1 suit: played 4  ·  won 1 (25%)  ·  streak 0 (best 1)  ·  best time 10:05  ·  best score 1123",
            SpiderTileViewModel.Describe(some, 1));
    }

    [Fact]
    public void Statistics_text_follows_the_suit_count()
    {
        using var temp = new TempFolder();
        var tile = new SpiderTileViewModel(CreateServices(temp));
        var changed = new List<string?>();
        tile.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        tile.TwoSuits = true;

        Assert.Contains(nameof(SpiderTileViewModel.StatisticsText), changed);
        Assert.Equal("No 2 suits games played yet.", tile.StatisticsText);
    }

    private static AppServices CreateServices(TempFolder temp) => new(
        new SettingsService(new JsonFileStore<AppSettings>(temp.File("settings.json"))),
        new StatisticsService(new JsonFileStore<StatisticsData>(temp.File("statistics.json"))));
}
