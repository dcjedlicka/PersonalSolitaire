using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikeUndoTests
{
    [Fact]
    public void Undo_reverts_a_move_and_its_card_flip_together()
    {
        var game = new KlondikeBuilder().Tableau(0, "-5C", "QH").Tableau(1, "KS").Build();
        string before = game.ToString();

        game.TryMove(PileId.Tableau(0), 1, PileId.Tableau(1));
        Assert.True(game.Undo());

        Assert.Equal(before, game.ToString());
        Assert.Equal(0, game.Score);
        Assert.Equal(0, game.MoveCount);
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void Undo_reverts_a_draw()
    {
        var game = new KlondikeBuilder().Stock("AC", "2C").Build();
        string before = game.ToString();

        game.TryActivate(PileId.Stock);
        game.Undo();

        Assert.Equal(before, game.ToString());
    }

    [Fact]
    public void Undo_reverts_a_recycle()
    {
        var game = new KlondikeBuilder().Waste("AC", "2C").Build();
        string before = game.ToString();

        game.TryActivate(PileId.Stock);
        game.Undo();

        Assert.Equal(before, game.ToString());
        Assert.Equal(0, game.RecycleCount);
    }

    [Fact]
    public void Undo_with_nothing_to_undo_returns_false()
    {
        var game = new KlondikeGame(seed: 1);

        Assert.False(game.Undo());
    }

    [Fact]
    public void Repeated_undo_returns_to_the_deal()
    {
        var game = new KlondikeGame(seed: 3);
        string dealt = game.ToString();

        for (int i = 0; i < 10; i++)
        {
            var move = game.GetLegalMoves().FirstOrDefault();
            if (move != default)
            {
                game.TryMove(move.From, move.CardCount, move.To);
            }
            else
            {
                game.TryActivate(PileId.Stock);
            }
        }

        while (game.Undo())
        {
        }

        Assert.Equal(dealt, game.ToString());
        Assert.Equal(0, game.MoveCount);
    }

    [Fact]
    public void Undo_raises_StateChanged()
    {
        var game = new KlondikeBuilder().Stock("AC").Build();
        game.TryActivate(PileId.Stock);
        int changes = 0;
        game.StateChanged += (_, _) => changes++;

        game.Undo();

        Assert.Equal(1, changes);
    }
}
