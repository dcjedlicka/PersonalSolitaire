using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Tests.Klondike;
using PersonalSolitaire.ViewModels;
using static PersonalSolitaire.Tests.TestCards;

namespace PersonalSolitaire.Tests.ViewModels;

public class KlondikeDragTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId T2 = PileId.Tableau(2);
    private const double Column = KlondikeLayout.CardWidth + KlondikeLayout.Gap;

    [Fact]
    public void Picking_up_a_run_hides_it_in_the_pile_and_shows_it_in_the_drag_layer()
    {
        var vm = Create(new KlondikeBuilder().Tableau(1, "-2C", "QH", "JC"));
        var pile = Pile(vm, T1);

        Assert.True(vm.BeginDrag(pile.Cards[1]));

        Assert.True(vm.IsDragging);
        Assert.Equal([false, true, true], Pile(vm, T1).Cards.Select(c => c.IsHidden));
        Assert.Equal([Parse("QH"), Parse("JC")], vm.DragCards.Select(c => c.Card));
        Assert.Equal(pile.X, vm.DragCards[0].X); // drag layer uses board coordinates
        Assert.Equal(pile.Y + pile.Cards[1].Y, vm.DragCards[0].Y);
    }

    [Theory]
    [InlineData(0)] // face-down card
    public void Face_down_cards_cannot_be_picked_up(int index)
    {
        var vm = Create(new KlondikeBuilder().Tableau(1, "-2C", "QH"));

        Assert.False(vm.BeginDrag(Pile(vm, T1).Cards[index]));
        Assert.False(vm.IsDragging);
        Assert.Empty(vm.DragCards);
    }

    [Fact]
    public void Stock_cards_cannot_be_picked_up()
    {
        var vm = Create(new KlondikeBuilder().Stock("AC"));

        Assert.False(vm.BeginDrag(Pile(vm, PileId.Stock).Cards[0]));
    }

    [Fact]
    public void Dragging_over_a_legal_pile_highlights_it_and_dropping_moves_there()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "-2C", "QH", "JC"));

        vm.BeginDrag(Pile(vm, T1).Cards[1]);
        vm.UpdateDrag(-Column, 0);

        Assert.True(Pile(vm, T0).IsDropTarget);
        Assert.False(Pile(vm, T1).IsDropTarget);

        Assert.True(vm.EndDrag());

        Assert.Equal(3, Pile(vm, T0).Cards.Count);
        Assert.True(Pile(vm, T1).Cards[0].IsFaceUp);
        Assert.False(vm.IsDragging);
        Assert.Empty(vm.DragCards);
        Assert.False(Pile(vm, T0).IsDropTarget);
    }

    [Fact]
    public void Dropping_away_from_any_legal_pile_puts_the_cards_back()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH"));

        vm.BeginDrag(Pile(vm, T1).Cards[0]);
        vm.UpdateDrag(0, 300); // down into empty felt
        Assert.DoesNotContain(vm.Piles, p => p.IsDropTarget);

        Assert.False(vm.EndDrag());

        Assert.Single(Pile(vm, T1).Cards);
        Assert.False(Pile(vm, T1).Cards[0].IsHidden);
        Assert.Equal(0, vm.MoveCount);
    }

    [Fact]
    public void Illegal_piles_are_never_targets_even_when_overlapped()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KH").Tableau(1, "QH"));

        vm.BeginDrag(Pile(vm, T1).Cards[0]);
        vm.UpdateDrag(-Column, 0); // right on top of KH, but same color

        Assert.False(Pile(vm, T0).IsDropTarget);
        Assert.False(vm.EndDrag());
    }

    [Fact]
    public void The_legal_pile_with_the_most_overlap_wins()
    {
        // Both KS (column 0) and KC (column 2) accept QH from column 1.
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH").Tableau(2, "KC"));

        vm.BeginDrag(Pile(vm, T1).Cards[0]);
        vm.UpdateDrag(Column * 0.7, 0); // mostly over column 2

        Assert.True(Pile(vm, T2).IsDropTarget);
        Assert.False(Pile(vm, T0).IsDropTarget);

        vm.EndDrag();
        Assert.Equal(2, Pile(vm, T2).Cards.Count);
    }

    [Fact]
    public void A_card_can_be_dragged_to_a_foundation()
    {
        var vm = Create(new KlondikeBuilder().Waste("AH"));
        var waste = Pile(vm, PileId.Waste);
        var foundation = Pile(vm, PileId.Foundation(0));

        vm.BeginDrag(waste.Cards[0]);
        vm.UpdateDrag(foundation.X - waste.X, 0);
        vm.EndDrag();

        Assert.Equal(Parse("AH"), Pile(vm, PileId.Foundation(0)).Cards[0].Card);
    }

    [Fact]
    public void Escape_cancels_a_drag()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH"));
        vm.BeginDrag(Pile(vm, T1).Cards[0]);
        vm.UpdateDrag(-Column, 0);

        vm.ClearSelectionCommand.Execute(null);

        Assert.False(vm.IsDragging);
        Assert.False(Pile(vm, T1).Cards[0].IsHidden);
        Assert.False(Pile(vm, T0).IsDropTarget);
        Assert.False(vm.EndDrag()); // the mouse-up that follows does nothing
        Assert.Single(Pile(vm, T1).Cards);
    }

    [Fact]
    public void Starting_a_drag_drops_any_click_selection()
    {
        var vm = Create(new KlondikeBuilder().Tableau(0, "QH").Tableau(1, "JS"));
        vm.ClickCard(Pile(vm, T0).Cards[0]);

        vm.BeginDrag(Pile(vm, T1).Cards[0]);

        Assert.DoesNotContain(Pile(vm, T0).Cards, c => c.IsSelected);
    }

    [Fact]
    public void Auto_finish_is_offered_only_when_everything_is_face_up_and_plays_to_the_end()
    {
        var notReady = Create(NearlyFinished().Stock("9C"));
        Assert.False(notReady.CanAutoFinish);
        Assert.False(notReady.AutoFinishCommand.CanExecute(null));

        var vm = Create(NearlyFinished());
        Assert.True(vm.AutoFinishCommand.CanExecute(null));

        vm.AutoFinishCommand.Execute(null);
        Assert.False(vm.CanAutoFinish); // running: the button hides

        int steps = 0;
        while (vm.AutoFinishStep())
        {
            steps++;
        }

        Assert.Equal(12, steps);
        Assert.True(vm.IsWon);
        Assert.False(vm.IsTimerRunning);
        Assert.False(vm.CanAutoFinish);
    }

    [Fact]
    public void Undo_stops_auto_finish()
    {
        var vm = Create(NearlyFinished());
        vm.AutoFinishCommand.Execute(null);
        vm.AutoFinishStep();

        vm.UndoCommand.Execute(null);

        Assert.True(vm.CanAutoFinish); // stopped, so it can be started again
    }

    private static KlondikeBuilder NearlyFinished() => new KlondikeBuilder()
        .FoundationUpTo(0, Suit.Clubs, Rank.Ten)
        .FoundationUpTo(1, Suit.Diamonds, Rank.Ten)
        .FoundationUpTo(2, Suit.Hearts, Rank.Ten)
        .FoundationUpTo(3, Suit.Spades, Rank.Ten)
        .Tableau(0, "KC", "QD", "JC")
        .Tableau(1, "KD", "QC", "JD")
        .Tableau(2, "KH", "QS", "JH")
        .Tableau(3, "KS", "QH", "JS");

    private static KlondikeViewModel Create(KlondikeBuilder builder) => new(new Navigator(), builder.Build());

    private static PileViewModel Pile(KlondikeViewModel vm, PileId id) => vm.Piles.Single(p => p.Id == id);
}
