namespace PersonalSolitaire.Core.Piles;

/// <summary>
/// An ordered stack of cards. Index 0 is the bottom; the last card is the top.
/// Anyone can read a pile; only the game that owns it can change it.
/// </summary>
public sealed class Pile
{
    private readonly List<PileCard> _cards = [];

    internal Pile(PileId id)
    {
        Id = id;
    }

    public PileId Id { get; }

    /// <summary>The cards from bottom (index 0) to top.</summary>
    public IReadOnlyList<PileCard> Cards => _cards;

    public int Count => _cards.Count;

    public bool IsEmpty => _cards.Count == 0;

    /// <summary>The top card, or <c>null</c> if the pile is empty.</summary>
    public PileCard? Top => _cards.Count == 0 ? null : _cards[^1];

    internal void Add(PileCard card) => _cards.Add(card);

    internal void AddRange(IEnumerable<PileCard> cards) => _cards.AddRange(cards);

    /// <summary>Removes the top <paramref name="count"/> cards and returns them, bottom first.</summary>
    internal PileCard[] TakeTop(int count)
    {
        int start = _cards.Count - count;
        var taken = _cards.GetRange(start, count).ToArray();
        _cards.RemoveRange(start, count);
        return taken;
    }

    internal void SetTopFaceUp(bool faceUp) => _cards[^1] = _cards[^1] with { IsFaceUp = faceUp };

    internal PileCard[] ToArray() => [.. _cards];

    internal void Reset(IEnumerable<PileCard> cards)
    {
        _cards.Clear();
        _cards.AddRange(cards);
    }

    public override string ToString() => $"{Id}: {string.Join(" ", _cards)}";
}
