using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.Spider;

/// <summary>
/// A game of Spider: 104 cards in ten columns, a stock that deals one card to every column, and eight
/// foundations that each take a completed King-to-Ace run of one suit. Every change is undoable; a snapshot
/// of all piles and counters is saved before each one. Turning over an exposed card and clearing a
/// completed run belong to the move or deal that caused them, so one undo reverts everything.
/// </summary>
public sealed class SpiderGame : ISolitaireGame
{
    private readonly Pile[] _piles;
    private readonly Stack<Snapshot> _undo = new();
    private bool _wasWon;

    /// <summary>Deals a new game from the Spider deck shuffled with <paramref name="seed"/>.</summary>
    public SpiderGame(int seed, SpiderOptions? options = null)
        : this(options ?? new SpiderOptions())
    {
        Seed = seed;
        Deal(Deck.CreateSpiderShuffled(Options.SuitCount, seed));
        _wasWon = IsWon;
    }

    /// <summary>
    /// Test hook: starts from an arbitrary layout. Piles not in <paramref name="layout"/> start empty.
    /// Nothing is flipped or cleared until the first move.
    /// </summary>
    internal SpiderGame(SpiderOptions options, IReadOnlyDictionary<PileId, IEnumerable<PileCard>> layout, int score = SpiderRules.StartingScore)
        : this(options)
    {
        foreach (var (id, cards) in layout)
        {
            GetPile(id).Reset(cards);
        }

        Score = score;
        _wasWon = IsWon;
    }

    private SpiderGame(SpiderOptions options)
    {
        options.Validate();
        Options = options;

        Stock = new Pile(PileId.Stock);
        Foundations = [.. Enumerable.Range(0, SpiderRules.FoundationCount).Select(i => new Pile(PileId.Foundation(i)))];
        Tableau = [.. Enumerable.Range(0, SpiderRules.TableauCount).Select(i => new Pile(PileId.Tableau(i)))];
        _piles = [Stock, .. Foundations, .. Tableau];
        Score = SpiderRules.StartingScore;
    }

    public event EventHandler? StateChanged;

    public event EventHandler? Won;

    public GameDefinition Definition => GameCatalog.Spider;

    public SpiderOptions Options { get; }

    public int Seed { get; }

    public IReadOnlyList<Pile> Piles => _piles;

    public Pile Stock { get; }

    /// <summary>Each holds one completed King-to-Ace run, or nothing.</summary>
    public IReadOnlyList<Pile> Foundations { get; }

    public IReadOnlyList<Pile> Tableau { get; }

    /// <summary>Starts at 500; −1 per move or deal, +100 per completed run; never below 0.</summary>
    public int Score { get; private set; }

    /// <summary>Card moves plus stock deals.</summary>
    public int MoveCount { get; private set; }

    public bool IsWon => Foundations.All(f => f.Count == SpiderRules.RunLength);

    public bool CanUndo => _undo.Count > 0;

    /// <summary>Spider has no auto-finish: completed runs leave the board on their own.</summary>
    public bool CanAutoComplete => false;

    /// <summary>How many more times the stock can deal (a short last deal counts as one).</summary>
    public int DealsLeft => (Stock.Count + SpiderRules.DealSize - 1) / SpiderRules.DealSize;

    public int CompletedRuns => Foundations.Count(f => !f.IsEmpty);

    public bool HasEmptyColumn => Tableau.Any(c => c.IsEmpty);

    /// <summary>
    /// Whether the stock may deal now: it has cards and no column is empty. If there are too few cards on the
    /// columns to fill every one, dealing is allowed anyway, since the rule could never be met.
    /// </summary>
    public bool CanDeal =>
        !Stock.IsEmpty
        && (!HasEmptyColumn || Tableau.Sum(c => c.Count) < SpiderRules.TableauCount);

    public bool IsStuck => SpiderHints.IsStuck(this);

    public Pile GetPile(PileId id) =>
        TryGetPile(id, out var pile)
            ? pile
            : throw new ArgumentOutOfRangeException(nameof(id), id, "Spider has no such pile.");

    /// <summary>A face-up run from a column, descending in one suit. Foundation and stock cards stay put.</summary>
    public bool CanPickUp(PileId pile, int index) =>
        pile.Kind == PileKind.Tableau
        && TryGetPile(pile, out var source)
        && SpiderRules.IsMovableRun(source.Cards, index);

    public bool CanMove(PileId from, int cardCount, PileId to)
    {
        if (from == to || cardCount < 1 || from.Kind != PileKind.Tableau || to.Kind != PileKind.Tableau)
        {
            return false;
        }

        if (!TryGetPile(from, out var source) || !TryGetPile(to, out var target) || cardCount > source.Count)
        {
            return false;
        }

        int start = source.Count - cardCount;
        if (!SpiderRules.IsMovableRun(source.Cards, start) || target.Top is { IsFaceUp: false })
        {
            return false;
        }

        return SpiderRules.CanPlaceOnTableau(source.Cards[start].Card, target.Top?.Card);
    }

    public bool TryMove(PileId from, int cardCount, PileId to)
    {
        if (!CanMove(from, cardCount, to))
        {
            return false;
        }

        var source = GetPile(from);
        var target = GetPile(to);

        SaveUndo();
        target.AddRange(source.TakeTop(cardCount));
        MoveCount++;
        AddScore(SpiderRules.MovePenalty);
        TurnOverExposedCard(source);
        ClearCompletedRun(target);
        RaiseChanged();
        return true;
    }

    public bool CanActivate(PileId pile) => pile == PileId.Stock && CanDeal;

    /// <summary>Clicking the stock deals one card face up onto each column, left to right.</summary>
    public bool TryActivate(PileId pile)
    {
        if (!CanActivate(pile))
        {
            return false;
        }

        SaveUndo();
        foreach (var column in Tableau)
        {
            if (Stock.IsEmpty)
            {
                break;
            }

            column.Add(Stock.TakeTop(1)[0] with { IsFaceUp = true });
        }

        MoveCount++;
        AddScore(SpiderRules.MovePenalty);
        foreach (var column in Tableau)
        {
            ClearCompletedRun(column);
        }

        RaiseChanged();
        return true;
    }

    /// <summary>Spider players never move cards to a foundation; completed runs go there by themselves.</summary>
    public bool TryAutoMoveToFoundation(PileId from) => false;

    /// <summary>
    /// The best column for the top <paramref name="cardCount"/> cards of <paramref name="from"/> (double-click):
    /// a card one rank higher of the same suit, else one rank higher of any suit, else an empty column.
    /// Null if they can't move anywhere.
    /// </summary>
    public PileId? FindBestColumn(PileId from, int cardCount)
    {
        if (!TryGetPile(from, out var source) || cardCount < 1 || cardCount > source.Count)
        {
            return null;
        }

        var moving = source.Cards[source.Count - cardCount].Card;
        var legal = Tableau.Where(t => CanMove(from, cardCount, t.Id)).ToList();
        var best = legal.FirstOrDefault(t => t.Top is { } top && top.Card.Suit == moving.Suit)
            ?? legal.FirstOrDefault(t => !t.IsEmpty)
            ?? legal.FirstOrDefault();
        return best?.Id;
    }

    /// <summary>Moves the top <paramref name="cardCount"/> cards of <paramref name="from"/> to <see cref="FindBestColumn"/>.</summary>
    public bool TryMoveToBestColumn(PileId from, int cardCount) =>
        FindBestColumn(from, cardCount) is { } to && TryMove(from, cardCount, to);

    public IEnumerable<Move> GetLegalMoves()
    {
        foreach (var source in Tableau)
        {
            for (int count = 1; count <= source.Count; count++)
            {
                // A longer run always contains the shorter one, so once a run breaks, longer ones do too.
                if (!SpiderRules.IsMovableRun(source.Cards, source.Count - count))
                {
                    break;
                }

                foreach (var target in Tableau)
                {
                    if (CanMove(source.Id, count, target.Id))
                    {
                        yield return new Move(source.Id, count, target.Id);
                    }
                }
            }
        }
    }

    /// <summary>The best card move; else dealing from the stock; else a move that fills an empty column so a deal becomes possible.</summary>
    public Hint? GetHint()
    {
        if (SpiderHints.FindBestMove(this) is { } move)
        {
            return Hint.ForMove(move);
        }

        if (CanDeal)
        {
            return Hint.ForActivate(PileId.Stock);
        }

        return SpiderHints.FindMoveToFillEmptyColumn(this) is { } fill ? Hint.ForMove(fill) : null;
    }

    /// <summary>Spider has no auto-finish.</summary>
    public bool AutoCompleteStep() => false;

    public bool Undo()
    {
        if (!_undo.TryPop(out var snapshot))
        {
            return false;
        }

        for (int i = 0; i < _piles.Length; i++)
        {
            _piles[i].Reset(snapshot.Piles[i]);
        }

        Score = snapshot.Score;
        MoveCount = snapshot.MoveCount;
        RaiseChanged();
        return true;
    }

    public override string ToString() => string.Join(Environment.NewLine, _piles.Select(p => p.ToString()));

    private bool TryGetPile(PileId id, out Pile pile)
    {
        Pile? found = id.Kind switch
        {
            PileKind.Stock when id.Index == 0 => Stock,
            PileKind.Foundation when id.Index >= 0 && id.Index < Foundations.Count => Foundations[id.Index],
            PileKind.Tableau when id.Index >= 0 && id.Index < Tableau.Count => Tableau[id.Index],
            _ => null,
        };

        pile = found!;
        return found is not null;
    }

    /// <summary>
    /// Deals 54 cards left to right, row by row (card <c>i</c> to column <c>i % 10</c>), so columns 1–4 get 6
    /// and 5–10 get 5. Only each column's last card is face up. The other 50 cards form the stock, whose
    /// top is the deck's last card.
    /// </summary>
    private void Deal(Card[] deck)
    {
        for (int i = 0; i < SpiderRules.InitialTableauCards; i++)
        {
            Tableau[i % SpiderRules.TableauCount].Add(new PileCard(deck[i], IsFaceUp: false));
        }

        foreach (var column in Tableau)
        {
            column.SetTopFaceUp(true);
        }

        Stock.AddRange(deck[SpiderRules.InitialTableauCards..].Select(card => new PileCard(card, IsFaceUp: false)));
    }

    private static void TurnOverExposedCard(Pile column)
    {
        if (column.Top is { IsFaceUp: false })
        {
            column.SetTopFaceUp(true);
        }
    }

    /// <summary>
    /// If <paramref name="column"/> ends in a King-to-Ace run of one suit, moves it to the next empty foundation,
    /// turned over so the Ace is at the bottom and the King shows on top.
    /// </summary>
    private void ClearCompletedRun(Pile column)
    {
        if (!SpiderRules.HasCompleteRunOnTop(column.Cards)
            || Foundations.FirstOrDefault(f => f.IsEmpty) is not { } foundation)
        {
            return;
        }

        foundation.AddRange(Enumerable.Reverse(column.TakeTop(SpiderRules.RunLength)));
        AddScore(SpiderRules.CompletedRunBonus);
        TurnOverExposedCard(column);
    }

    /// <summary>Keys (see <see cref="PositionKey"/>) of every earlier position in this game, newest first.</summary>
    internal IEnumerable<string> PastPositionKeys => _undo.Select(s => s.PositionKey);

    /// <summary>
    /// A text key for the current position: every pile's cards by suit, rank and facing. Copies of a card look the
    /// same, so positions that differ only by which copy is where share a key.
    /// </summary>
    internal string PositionKey() => BuildKey(_piles.Select(p => (IEnumerable<PileCard>)p.Cards));

    /// <summary>The key of the position after <paramref name="move"/>, including turning over an exposed card (but not clearing a run).</summary>
    internal string PositionKeyAfter(Move move)
    {
        var source = GetPile(move.From);
        var target = GetPile(move.To);
        int start = source.Count - move.CardCount;
        var moving = source.Cards.Skip(start);

        return BuildKey(_piles.Select(pile =>
            pile == source ? Remaining(source.Cards, start)
            : pile == target ? pile.Cards.Concat(moving)
            : (IEnumerable<PileCard>)pile.Cards));

        static IEnumerable<PileCard> Remaining(IReadOnlyList<PileCard> cards, int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return i == count - 1 ? cards[i] with { IsFaceUp = true } : cards[i];
            }
        }
    }

    private static string BuildKey(IEnumerable<IEnumerable<PileCard>> piles)
    {
        var key = new System.Text.StringBuilder(SpiderRules.TableauCount * 30);
        foreach (var pile in piles)
        {
            foreach (var card in pile)
            {
                // One character per card: 52 face-up values, then 52 face-down ones after them.
                key.Append((char)('0' + (int)card.Card.Suit * 13 + (int)card.Card.Rank - 1 + (card.IsFaceUp ? 0 : 52)));
            }

            key.Append('ÿ'); // pile separator, outside the card range
        }

        return key.ToString();
    }

    private void AddScore(int points) => Score = Math.Max(0, Score + points);

    private void SaveUndo() =>
        _undo.Push(new Snapshot([.. _piles.Select(p => p.ToArray())], Score, MoveCount, PositionKey()));

    private void RaiseChanged()
    {
        StateChanged?.Invoke(this, EventArgs.Empty);

        bool won = IsWon;
        if (won && !_wasWon)
        {
            Won?.Invoke(this, EventArgs.Empty);
        }

        _wasWon = won;
    }

    private sealed record Snapshot(PileCard[][] Piles, int Score, int MoveCount, string PositionKey);
}
