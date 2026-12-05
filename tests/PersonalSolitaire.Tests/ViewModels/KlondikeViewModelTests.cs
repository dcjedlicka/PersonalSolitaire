using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Tests.Klondike;
using PersonalSolitaire.ViewModels;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.ViewModels;

public class KlondikeViewModelTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId T2 = PileId.Tableau(2);

    [Fact]
    public void Clicking_a_face_up_card_selects_it_and_the_run_above()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "-5C", "QH", "JC"));

        vm.ClickCard(CardAt(vm, T0, 1));

        Assert.Equal([false, true, true], Pile(vm, T0).Cards.Select(c => c.IsSelected));
    }

    [Fact]
    public void Clicking_a_face_down_card_selects_nothing()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "-5C", "QH"));

        vm.ClickCard(CardAt(vm, T0, 0));

        Assert.DoesNotContain(Pile(vm, T0).Cards, c => c.IsSelected);
    }

    [Fact]
    public void Clicking_the_selected_card_again_deselects_it()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "QH"));

        vm.ClickCard(CardAt(vm, T0, 0));
        vm.ClickCard(CardAt(vm, T0, 0));

        Assert.False(CardAt(vm, T0, 0).IsSelected);
    }

    [Fact]
    public void Select_then_click_a_target_card_moves_the_selection()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "-2C", "QH", "JC"));

        vm.ClickCard(CardAt(vm, T1, 1));
        vm.ClickCard(CardAt(vm, T0, 0));

        Assert.Equal(3, Pile(vm, T0).Cards.Count);
        Assert.Single(Pile(vm, T1).Cards);
        Assert.True(CardAt(vm, T1, 0).IsFaceUp); // exposed card turned over
        Assert.DoesNotContain(vm.Piles.SelectMany(p => p.Cards), c => c.IsSelected);
        Assert.Equal(1, vm.MoveCount);
    }

    [Fact]
    public void A_king_moves_to_an_empty_column_by_clicking_the_slot()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "-3D", "KH"));

        vm.ClickCard(CardAt(vm, T0, 1));
        vm.ClickPile(Pile(vm, T2));

        Assert.Equal(Parse("KH"), CardAt(vm, T2, 0).Card);
    }

    [Fact]
    public void Clicking_an_illegal_target_card_selects_that_card_instead()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QC"));

        vm.ClickCard(CardAt(vm, T1, 0));
        vm.ClickCard(CardAt(vm, T0, 0));

        Assert.True(CardAt(vm, T0, 0).IsSelected);
        Assert.False(CardAt(vm, T1, 0).IsSelected);
        Assert.Equal(0, vm.MoveCount);
    }

    [Fact]
    public void Clicking_an_illegal_empty_slot_clears_the_selection()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "QH"));

        vm.ClickCard(CardAt(vm, T0, 0));
        vm.ClickPile(Pile(vm, T1));

        Assert.False(CardAt(vm, T0, 0).IsSelected);
        Assert.Single(Pile(vm, T0).Cards);
    }

    [Fact]
    public void Only_the_top_waste_card_is_selectable()
    {
        var vm = Create(new KlondikeBuilder().Waste("2C", "AH"), new KlondikeOptions(DrawCount: 3));

        vm.ClickCard(CardAt(vm, PileId.Waste, 0));
        Assert.DoesNotContain(Pile(vm, PileId.Waste).Cards, c => c.IsSelected);

        vm.ClickCard(CardAt(vm, PileId.Waste, 1));
        Assert.True(CardAt(vm, PileId.Waste, 1).IsSelected);
    }

    [Fact]
    public void Clicking_the_stock_draws_and_clicking_the_empty_stock_recycles()
    {
        var vm = Create(new KlondikeBuilder().Stock("AC"));

        vm.ClickCard(CardAt(vm, PileId.Stock, 0));
        Assert.Single(Pile(vm, PileId.Waste).Cards);
        Assert.Equal("↻", Pile(vm, PileId.Stock).SlotLabel);

        vm.ClickPile(Pile(vm, PileId.Stock));
        Assert.Single(Pile(vm, PileId.Stock).Cards);
        Assert.Empty(Pile(vm, PileId.Waste).Cards);
    }

    [Fact]
    public void Double_clicking_the_stock_draws_each_time()
    {
        var vm = Create(new KlondikeBuilder().Stock("AC", "2C"));

        vm.ClickCard(CardAt(vm, PileId.Stock, 1));
        vm.DoubleClickCard(CardAt(vm, PileId.Stock, 0));

        Assert.Equal(2, Pile(vm, PileId.Waste).Cards.Count);
    }

    [Fact]
    public void Double_clicking_a_top_card_sends_it_to_a_foundation()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "-4D", "AS"));

        vm.DoubleClickCard(CardAt(vm, T0, 1));

        Assert.Equal(Parse("AS"), CardAt(vm, PileId.Foundation(0), 0).Card);
        Assert.Equal(15, vm.Score); // +10 to foundation, +5 for turning 4D over
    }

    [Fact]
    public void Double_clicking_a_card_that_is_not_on_top_does_nothing()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "AS", "KH"));

        vm.DoubleClickCard(CardAt(vm, T0, 0));

        Assert.Equal(0, vm.MoveCount);
    }

    [Fact]
    public void Undo_reverts_and_is_only_enabled_after_a_move()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH"));
        Assert.False(vm.UndoCommand.CanExecute(null));

        vm.ClickCard(CardAt(vm, T1, 0));
        vm.ClickCard(CardAt(vm, T0, 0));
        Assert.True(vm.UndoCommand.CanExecute(null));

        vm.UndoCommand.Execute(null);

        Assert.Single(Pile(vm, T0).Cards);
        Assert.Single(Pile(vm, T1).Cards);
        Assert.False(vm.UndoCommand.CanExecute(null));
    }

    [Fact]
    public void Restart_redeals_the_same_seed_and_resets_the_counters()
    {
        var vm = new KlondikeViewModel(new Navigator(), new KlondikeGame(seed: 77));
        string? dealt = vm.Game.ToString();
        vm.ClickCard(CardAt(vm, PileId.Stock, 23));
        Assert.Equal(1, vm.MoveCount);

        vm.RestartCommand.Execute(null);

        Assert.Equal(77, vm.Game.Seed);
        Assert.Equal(dealt, vm.Game.ToString());
        Assert.Equal(0, vm.MoveCount);
        Assert.Equal(TimeSpan.Zero, vm.Elapsed);
        Assert.False(vm.IsTimerRunning);
    }

    [Fact]
    public void The_timer_starts_on_the_first_move()
    {
        var vm = Create(new KlondikeBuilder().Stock("AC"));
        Assert.False(vm.IsTimerRunning);

        vm.ClickCard(CardAt(vm, PileId.Stock, 0));

        Assert.True(vm.IsTimerRunning);
        Assert.Equal("0:00", vm.ElapsedText);
    }

    [Fact]
    public void New_game_deals_a_fresh_game_and_rewires_events()
    {
        var vm = new KlondikeViewModel(new Navigator(), new KlondikeGame(seed: 1));

        vm.NewGameCommand.Execute(null);
        vm.ClickCard(CardAt(vm, PileId.Stock, 23));

        Assert.Single(Pile(vm, PileId.Waste).Cards); // the view updated from the new game's events
    }

    [Fact]
    public void Board_piles_mirror_the_game()
    {
        var vm = new KlondikeViewModel(new Navigator(), new KlondikeGame(seed: 5));

        foreach (var pileVm in vm.Piles)
        {
            var pile = vm.Game.GetPile(pileVm.Id);
            Assert.Equal(pile.Cards.Select(c => c.Card), pileVm.Cards.Select(c => c.Card));
            Assert.Equal(pile.Cards.Select(c => c.IsFaceUp), pileVm.Cards.Select(c => c.IsFaceUp));
        }
    }

    private static KlondikeViewModel Create(KlondikeBuilder builder, KlondikeOptions? options = null) =>
        new(new Navigator(), builder.Build(options));

    private static PileViewModel Pile(KlondikeViewModel vm, PileId id) => vm.Piles.Single(p => p.Id == id);

    private static CardViewModel CardAt(KlondikeViewModel vm, PileId id, int index) => Pile(vm, id).Cards[index];
}
