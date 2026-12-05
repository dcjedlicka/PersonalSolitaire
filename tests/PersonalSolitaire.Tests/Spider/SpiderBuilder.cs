using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.Spider;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Tests.Spider;

/// <summary>
/// Builds a Spider position for a test. Cards are listed bottom to top in <see cref="TestCards"/> notation.
/// Stock cards are always face down; columns are face up unless prefixed with '-'. The same card may appear
/// more than once: each repeat gets the next <see cref="Card.Copy"/>, so every card stays distinct.
/// </summary>
internal sealed class SpiderBuilder
{
    private readonly Dictionary<PileId, IEnumerable<PileCard>> _layout = [];
    private readonly Dictionary<(Suit, Rank), byte> _copies = [];
    private int _score = SpiderRules.StartingScore;

    public SpiderBuilder Stock(params string[] cards)
    {
        _layout[PileId.Stock] = cards.Select(c => new PileCard(Next(TestCards.Parse(c.TrimStart('-'))), IsFaceUp: false)).ToList();
        return this;
    }

    /// <summary>Puts a completed King-to-Ace run of <paramref name="suit"/> on a foundation (Ace at the bottom, King on top).</summary>
    public SpiderBuilder CompletedRun(int index, Suit suit)
    {
        _layout[PileId.Foundation(index)] = Enumerable.Range(1, 13)
            .Select(r => new PileCard(Next(new Card(suit, (Rank)r)), IsFaceUp: true))
            .ToList();
        return this;
    }

    public SpiderBuilder Tableau(int index, params string[] cards)
    {
        _layout[PileId.Tableau(index)] = cards
            .Select(c => TestCards.ParsePileCard(c, faceUpByDefault: true))
            .Select(pc => pc with { Card = Next(pc.Card) })
            .ToList();
        return this;
    }

    /// <summary>A King-to-<paramref name="lowest"/> run of one suit, as notation, for use inside <see cref="Tableau"/>.</summary>
    public static string[] Run(char suit, int highest, int lowest) =>
        [.. Enumerable.Range(lowest, highest - lowest + 1).Reverse().Select(r => $"{RankText(r)}{suit}")];

    /// <summary>Fills the given columns with one face-up filler card each, so dealing is allowed.</summary>
    public SpiderBuilder FillColumns(string card, params int[] columns)
    {
        foreach (int column in columns)
        {
            Tableau(column, card);
        }

        return this;
    }

    public SpiderBuilder Score(int score)
    {
        _score = score;
        return this;
    }

    public SpiderGame Build(SpiderOptions? options = null) => new(options ?? new SpiderOptions(), _layout, _score);

    private static string RankText(int rank) => rank switch
    {
        1 => "A",
        11 => "J",
        12 => "Q",
        13 => "K",
        _ => rank.ToString(),
    };

    private Card Next(Card card)
    {
        byte copy = _copies.GetValueOrDefault((card.Suit, card.Rank));
        _copies[(card.Suit, card.Rank)] = (byte)(copy + 1);
        return card with { Copy = copy };
    }
}
