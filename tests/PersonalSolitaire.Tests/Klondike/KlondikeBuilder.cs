using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Klondike;

/// <summary>
/// Builds a Klondike position for a test. Cards are listed bottom to top in <see cref="TestCards"/> notation.
/// Stock cards are always face down; other piles are face up unless prefixed with '-'.
/// </summary>
internal sealed class KlondikeBuilder
{
    private readonly Dictionary<PileId, IEnumerable<PileCard>> _layout = [];

    public KlondikeBuilder Stock(params string[] cards)
    {
        _layout[PileId.Stock] = cards.Select(c => new PileCard(TestCards.Parse(c.TrimStart('-')), IsFaceUp: false)).ToList();
        return this;
    }

    public KlondikeBuilder Waste(params string[] cards) => Set(PileId.Waste, cards);

    public KlondikeBuilder Foundation(int index, params string[] cards) => Set(PileId.Foundation(index), cards);

    /// <summary>Fills a foundation with Ace up to <paramref name="top"/> of one suit.</summary>
    public KlondikeBuilder FoundationUpTo(int index, Suit suit, Rank top)
    {
        _layout[PileId.Foundation(index)] = Enumerable.Range(1, (int)top)
            .Select(r => new PileCard(new Card(suit, (Rank)r), IsFaceUp: true))
            .ToList();
        return this;
    }

    public KlondikeBuilder Tableau(int index, params string[] cards) => Set(PileId.Tableau(index), cards);

    public KlondikeGame Build(KlondikeOptions? options = null) => new(options ?? new KlondikeOptions(), _layout);

    private KlondikeBuilder Set(PileId id, string[] cards)
    {
        _layout[id] = cards.Select(c => TestCards.ParsePileCard(c, faceUpByDefault: true)).ToList();
        return this;
    }
}
