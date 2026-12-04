using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Klondike;

public class KlondikeDealTests
{
    [Fact]
    public void Tableau_columns_hold_one_to_seven_cards_with_only_the_top_face_up()
    {
        var game = new KlondikeGame(seed: 1);

        for (int column = 0; column < 7; column++)
        {
            var cards = game.Tableau[column].Cards;
            Assert.Equal(column + 1, cards.Count);
            Assert.True(cards[^1].IsFaceUp);
            Assert.All(cards.Take(column), c => Assert.False(c.IsFaceUp));
        }
    }

    [Fact]
    public void Remaining_24_cards_go_to_the_stock_face_down()
    {
        var game = new KlondikeGame(seed: 1);

        Assert.Equal(24, game.Stock.Count);
        Assert.All(game.Stock.Cards, c => Assert.False(c.IsFaceUp));
        Assert.True(game.Waste.IsEmpty);
        Assert.All(game.Foundations, f => Assert.True(f.IsEmpty));
    }

    [Fact]
    public void Every_card_is_dealt_exactly_once()
    {
        var game = new KlondikeGame(seed: 99);

        var all = game.Piles.SelectMany(p => p.Cards).Select(c => c.Card).ToList();

        Assert.Equal(52, all.Count);
        Assert.Equal(52, all.Distinct().Count());
    }

    [Fact]
    public void Same_seed_deals_the_same_game()
    {
        var a = new KlondikeGame(seed: 2024);
        var b = new KlondikeGame(seed: 2024);

        Assert.Equal(a.ToString(), b.ToString());
        Assert.Equal(2024, a.Seed);
    }

    [Fact]
    public void New_game_starts_with_no_score_moves_or_undo()
    {
        var game = new KlondikeGame(seed: 1);

        Assert.Equal(0, game.Score);
        Assert.Equal(0, game.MoveCount);
        Assert.False(game.CanUndo);
        Assert.False(game.IsWon);
        Assert.Same(GameCatalog.Klondike, game.Definition);
    }

    [Fact]
    public void Piles_are_stock_waste_four_foundations_then_seven_tableau_columns()
    {
        var game = new KlondikeGame(seed: 1);

        PileId[] expected =
        [
            PileId.Stock, PileId.Waste,
            .. Enumerable.Range(0, 4).Select(PileId.Foundation),
            .. Enumerable.Range(0, 7).Select(PileId.Tableau),
        ];
        Assert.Equal(expected, game.Piles.Select(p => p.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void Draw_count_must_be_1_or_3(int drawCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new KlondikeGame(1, new KlondikeOptions(DrawCount: drawCount)));
    }

    [Fact]
    public void Max_passes_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new KlondikeGame(1, new KlondikeOptions(MaxPasses: 0)));
    }

    [Fact]
    public void GetPile_rejects_unknown_piles()
    {
        var game = new KlondikeGame(seed: 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => game.GetPile(PileId.Tableau(7)));
        Assert.Throws<ArgumentOutOfRangeException>(() => game.GetPile(PileId.Foundation(4)));
        Assert.Throws<ArgumentOutOfRangeException>(() => game.GetPile(new PileId(PileKind.Stock, 1)));
    }
}
