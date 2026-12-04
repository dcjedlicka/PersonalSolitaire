using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikeWinTests
{
    [Fact]
    public void Playing_the_last_king_wins_and_raises_Won_once()
    {
        var game = new KlondikeBuilder()
            .FoundationUpTo(0, Suit.Clubs, Rank.King)
            .FoundationUpTo(1, Suit.Diamonds, Rank.King)
            .FoundationUpTo(2, Suit.Hearts, Rank.King)
            .FoundationUpTo(3, Suit.Spades, Rank.Queen)
            .Tableau(0, "KS")
            .Build();
        int wins = 0;
        game.Won += (_, _) => wins++;

        Assert.False(game.IsWon);
        Assert.True(game.TryAutoMoveToFoundation(PileId.Tableau(0)));

        Assert.True(game.IsWon);
        Assert.Equal(1, wins);
        Assert.False(game.CanAutoComplete);
    }

    [Fact]
    public void Undoing_and_replaying_the_winning_move_raises_Won_again()
    {
        var game = new KlondikeBuilder()
            .FoundationUpTo(0, Suit.Clubs, Rank.King)
            .FoundationUpTo(1, Suit.Diamonds, Rank.King)
            .FoundationUpTo(2, Suit.Hearts, Rank.King)
            .FoundationUpTo(3, Suit.Spades, Rank.Queen)
            .Tableau(0, "KS")
            .Build();
        int wins = 0;
        game.Won += (_, _) => wins++;

        game.TryAutoMoveToFoundation(PileId.Tableau(0));
        game.Undo();
        Assert.False(game.IsWon);
        game.TryAutoMoveToFoundation(PileId.Tableau(0));

        Assert.Equal(2, wins);
    }

    [Fact]
    public void Auto_complete_is_available_once_everything_is_face_up_and_the_stock_is_gone()
    {
        var ready = NearlyFinished().Build();
        var faceDown = NearlyFinished().Tableau(4, "-9C").Build();
        var stockLeft = NearlyFinished().Stock("9C").Build();
        var wasteLeft = NearlyFinished().Waste("9C").Build();

        Assert.True(ready.CanAutoComplete);
        Assert.False(faceDown.CanAutoComplete);
        Assert.False(stockLeft.CanAutoComplete);
        Assert.False(wasteLeft.CanAutoComplete);
    }

    [Fact]
    public void Auto_complete_plays_every_card_to_the_foundations()
    {
        var game = NearlyFinished().Build();
        int wins = 0;
        game.Won += (_, _) => wins++;

        int moved = game.AutoComplete();

        Assert.Equal(12, moved);
        Assert.True(game.IsWon);
        Assert.Equal(1, wins);
        Assert.All(game.Tableau, column => Assert.True(column.IsEmpty));
    }

    [Fact]
    public void Auto_complete_step_does_nothing_when_not_available()
    {
        var game = new KlondikeBuilder().Stock("AC").Tableau(0, "AH").Build();

        Assert.False(game.AutoCompleteStep());
        Assert.False(game.CanUndo);
    }

    /// <summary>Every suit on its foundation up to 10; the J, Q and K of each suit in four valid tableau runs.</summary>
    private static KlondikeBuilder NearlyFinished() => new KlondikeBuilder()
        .FoundationUpTo(0, Suit.Clubs, Rank.Ten)
        .FoundationUpTo(1, Suit.Diamonds, Rank.Ten)
        .FoundationUpTo(2, Suit.Hearts, Rank.Ten)
        .FoundationUpTo(3, Suit.Spades, Rank.Ten)
        .Tableau(0, "KC", "QD", "JC")
        .Tableau(1, "KD", "QC", "JD")
        .Tableau(2, "KH", "QS", "JH")
        .Tableau(3, "KS", "QH", "JS");
}
