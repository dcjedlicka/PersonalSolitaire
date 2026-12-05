using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.FreeCell;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.FreeCell;

/// <summary>
/// Builds a FreeCell position for a test. Cards are listed bottom to top in <see cref="TestCards"/> notation
/// and are always face up. Safe auto-play is off unless the test passes options turning it on.
/// </summary>
internal sealed class FreeCellBuilder
{
    private readonly Dictionary<PileId, IEnumerable<PileCard>> _layout = [];

    public FreeCellBuilder Cell(int index, string card) => Set(PileId.Cell(index), [card]);

    public FreeCellBuilder Foundation(int index, params string[] cards) => Set(PileId.Foundation(index), cards);

    /// <summary>Fills a foundation with Ace up to <paramref name="top"/> of one suit.</summary>
    public FreeCellBuilder FoundationUpTo(int index, Suit suit, Rank top)
    {
        _layout[PileId.Foundation(index)] = Enumerable.Range(1, (int)top)
            .Select(r => new PileCard(new Card(suit, (Rank)r), IsFaceUp: true))
            .ToList();
        return this;
    }

    public FreeCellBuilder Tableau(int index, params string[] cards) => Set(PileId.Tableau(index), cards);

    /// <summary>Fills the given cells with filler cards that nothing in the test will touch.</summary>
    public FreeCellBuilder FillCells(params string[] cards)
    {
        for (int i = 0; i < cards.Length; i++)
        {
            Cell(i, cards[i]);
        }

        return this;
    }

    public FreeCellGame Build(FreeCellOptions? options = null) =>
        new(options ?? new FreeCellOptions(AutoPlaySafeCards: false), _layout);

    private FreeCellBuilder Set(PileId id, string[] cards)
    {
        _layout[id] = cards.Select(c => new PileCard(TestCards.Parse(c), IsFaceUp: true)).ToList();
        return this;
    }
}
