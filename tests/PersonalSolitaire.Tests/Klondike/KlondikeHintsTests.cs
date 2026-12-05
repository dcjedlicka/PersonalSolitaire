using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikeHintsTests
{
    private static readonly PileId T0 = PileId.Tableau(0);
    private static readonly PileId T1 = PileId.Tableau(1);
    private static readonly PileId T2 = PileId.Tableau(2);

    [Fact]
    public void Prefers_playing_to_a_foundation()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "-5C", "QH").Tableau(2, "AD").Build();

        Assert.Equal(new Move(T2, 1, PileId.Foundation(0)), KlondikeHints.FindBestMove(game));
    }

    [Fact]
    public void Prefers_the_move_that_uncovers_the_most_buried_card()
    {
        var game = new KlondikeBuilder()
            .Tableau(0, "KS")
            .Tableau(1, "KC")
            .Tableau(2, "-2C", "QH")
            .Tableau(3, "-2D", "-3D", "-4D", "QD")
            .Build();

        Assert.Equal(new Move(PileId.Tableau(3), 1, T0), KlondikeHints.FindBestMove(game));
    }

    [Fact]
    public void Waste_to_tableau_beats_emptying_a_column()
    {
        var game = new KlondikeBuilder().Tableau(0, "KS").Tableau(1, "QH").Tableau(2, "KC").Waste("QD").Build();

        var hint = KlondikeHints.FindBestMove(game);

        Assert.Equal(PileId.Waste, hint?.From);
    }

    [Fact]
    public void Pointless_moves_are_not_suggested()
    {
        // QH could hop between KS and KC (no card uncovered); KD could move to an empty column.
        var game = new KlondikeBuilder()
            .Tableau(0, "KS", "QH")
            .Tableau(1, "KC")
            .Tableau(2, "KD")
            .Foundation(0, "AH")
            .Build();

        Assert.NotEmpty(game.GetLegalMoves());
        Assert.Null(KlondikeHints.FindBestMove(game));
    }

    [Fact]
    public void Stuck_when_nothing_on_the_board_or_in_the_stock_can_be_played()
    {
        var game = new KlondikeBuilder().Tableau(0, "-AH", "5C").Tableau(1, "-2H", "9D").Stock("7S").Build();

        Assert.True(KlondikeHints.IsStuck(game));
    }

    [Fact]
    public void Not_stuck_while_a_stock_card_can_still_be_played()
    {
        var game = new KlondikeBuilder().Tableau(0, "-AH", "5C").Stock("4D", "7S").Build();

        Assert.False(KlondikeHints.IsStuck(game));
    }

    [Fact]
    public void Draw_three_only_counts_cards_that_will_reach_the_top()
    {
        // Stock bottom→top: 4D 7S 8S. Drawing three leaves 4D on top, so it is reachable.
        var reachable = new KlondikeBuilder().Tableau(0, "-AH", "5C").Stock("4D", "7S", "8S")
            .Build(new KlondikeOptions(DrawCount: 3));
        // Here 4D is in the middle of every packet of three and never comes up.
        var buried = new KlondikeBuilder().Tableau(0, "-AH", "5C").Stock("7S", "4D", "8S")
            .Build(new KlondikeOptions(DrawCount: 3));

        Assert.False(KlondikeHints.IsStuck(reachable));
        Assert.True(KlondikeHints.IsStuck(buried));
    }

    [Fact]
    public void The_pass_limit_counts()
    {
        // 4D is under the waste's top card; reaching it needs a recycle.
        var unlimited = new KlondikeBuilder().Tableau(0, "-AH", "5C").Waste("4D", "7S").Build();
        var onePass = new KlondikeBuilder().Tableau(0, "-AH", "5C").Waste("4D", "7S").Build(new KlondikeOptions(MaxPasses: 1));

        Assert.False(KlondikeHints.IsStuck(unlimited));
        Assert.True(KlondikeHints.IsStuck(onePass));
    }

    [Fact]
    public void A_won_game_is_not_stuck()
    {
        var game = new KlondikeBuilder()
            .FoundationUpTo(0, Core.Cards.Suit.Clubs, Core.Cards.Rank.King)
            .FoundationUpTo(1, Core.Cards.Suit.Diamonds, Core.Cards.Rank.King)
            .FoundationUpTo(2, Core.Cards.Suit.Hearts, Core.Cards.Rank.King)
            .FoundationUpTo(3, Core.Cards.Suit.Spades, Core.Cards.Rank.King)
            .Build();

        Assert.False(KlondikeHints.IsStuck(game));
    }

    [Fact]
    public void A_fresh_deal_suggests_only_legal_moves()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var game = new KlondikeGame(seed);
            if (KlondikeHints.FindBestMove(game) is { } move)
            {
                Assert.True(game.CanMove(move.From, move.CardCount, move.To));
            }
        }
    }
}
