using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.Klondike;

/// <summary>
/// A game of Klondike: one stock, one waste, four foundations and seven tableau columns.
/// Every change is undoable; a snapshot of all piles and counters is saved before each one.
/// </summary>
public sealed class KlondikeGame : ISolitaireGame
{
    private readonly Pile[] _piles;
    private readonly Stack<Snapshot> _undo = new();
    private bool _wasWon;

    /// <summary>Deals a new game from the deck shuffled with <paramref name="seed"/>.</summary>
    public KlondikeGame(int seed, KlondikeOptions? options = null)
        : this(options ?? new KlondikeOptions())
    {
        Seed = seed;
        Deal(Deck.CreateShuffled(seed));
        _wasWon = IsWon;
    }

    /// <summary>Test hook: starts from an arbitrary layout. Piles not in <paramref name="layout"/> start empty.</summary>
    internal KlondikeGame(KlondikeOptions options, IReadOnlyDictionary<PileId, IEnumerable<PileCard>> layout)
        : this(options)
    {
        foreach (var (id, cards) in layout)
        {
            GetPile(id).Reset(cards);
        }

        _wasWon = IsWon;
    }

    private KlondikeGame(KlondikeOptions options)
    {
        options.Validate();
        Options = options;

        Stock = new Pile(PileId.Stock);
        Waste = new Pile(PileId.Waste);
        Foundations = [.. Enumerable.Range(0, KlondikeRules.FoundationCount).Select(i => new Pile(PileId.Foundation(i)))];
        Tableau = [.. Enumerable.Range(0, KlondikeRules.TableauCount).Select(i => new Pile(PileId.Tableau(i)))];
        _piles = [Stock, Waste, .. Foundations, .. Tableau];
    }

    public event EventHandler? StateChanged;

    public event EventHandler? Won;

    public GameDefinition Definition => GameCatalog.Klondike;

    public KlondikeOptions Options { get; }

    public int Seed { get; }

    public IReadOnlyList<Pile> Piles => _piles;

    public Pile Stock { get; }

    public Pile Waste { get; }

    public IReadOnlyList<Pile> Foundations { get; }

    public IReadOnlyList<Pile> Tableau { get; }

    public int Score { get; private set; }

    public int MoveCount { get; private set; }

    /// <summary>How many times the waste has been turned back into the stock.</summary>
    public int RecycleCount { get; private set; }

    public bool IsWon => Foundations.All(f => f.Count == 13);

    public bool CanUndo => _undo.Count > 0;

    /// <summary>Whether the empty stock can be refilled from the waste, given the pass limit.</summary>
    public bool CanRecycle =>
        Stock.IsEmpty
        && !Waste.IsEmpty
        && (Options.MaxPasses is not { } max || RecycleCount < max - 1);

    public bool CanAutoComplete =>
        !IsWon
        && Stock.IsEmpty
        && Waste.IsEmpty
        && Tableau.All(column => column.Cards.All(c => c.IsFaceUp));

    public Pile GetPile(PileId id) =>
        TryGetPile(id, out var pile)
            ? pile
            : throw new ArgumentOutOfRangeException(nameof(id), id, "Klondike has no such pile.");

    /// <summary>A valid face-up run from a column, or the top card of the waste or a foundation.</summary>
    public bool CanPickUp(PileId pile, int index)
    {
        if (!TryGetPile(pile, out var source) || index < 0 || index >= source.Count)
        {
            return false;
        }

        return pile.Kind switch
        {
            PileKind.Tableau => KlondikeRules.IsMovableRun(source.Cards, index),
            PileKind.Waste or PileKind.Foundation => source.Cards[index].IsFaceUp && index == source.Count - 1,
            _ => false,
        };
    }

    /// <summary>The best card move, or drawing from the stock when no card move is useful.</summary>
    public Hint? GetHint()
    {
        if (KlondikeHints.FindBestMove(this) is { } move)
        {
            return Hint.ForMove(move);
        }

        return CanActivate(PileId.Stock) ? Hint.ForActivate(PileId.Stock) : null;
    }

    public bool IsStuck => KlondikeHints.IsStuck(this);

    public bool CanMove(PileId from, int cardCount, PileId to)
    {
        if (from == to || cardCount < 1)
        {
            return false;
        }

        if (!TryGetPile(from, out var source) || !TryGetPile(to, out var target))
        {
            return false;
        }

        if (cardCount > source.Count)
        {
            return false;
        }

        bool sourceAllowsCount = from.Kind switch
        {
            PileKind.Tableau => true,
            PileKind.Waste or PileKind.Foundation => cardCount == 1,
            _ => false, // The stock is only ever clicked, never dragged from.
        };
        if (!sourceAllowsCount)
        {
            return false;
        }

        int start = source.Count - cardCount;
        if (!KlondikeRules.IsMovableRun(source.Cards, start))
        {
            return false;
        }

        if (target.Top is { IsFaceUp: false })
        {
            return false;
        }

        Card moving = source.Cards[start].Card;
        Card? targetTop = target.Top?.Card;
        return to.Kind switch
        {
            PileKind.Foundation => cardCount == 1 && KlondikeRules.CanPlaceOnFoundation(moving, targetTop),
            PileKind.Tableau => KlondikeRules.CanPlaceOnTableau(moving, targetTop),
            _ => false,
        };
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
        AddScore(KlondikeScoring.ForMove(from.Kind, to.Kind));
        TurnOverExposedCard(source);
        MoveCount++;
        RaiseChanged();
        return true;
    }

    public bool CanActivate(PileId pile) => pile == PileId.Stock && (!Stock.IsEmpty || CanRecycle);

    /// <summary>Clicking the stock draws cards onto the waste, or turns the waste back over when the stock is empty.</summary>
    public bool TryActivate(PileId pile)
    {
        if (pile != PileId.Stock)
        {
            return false;
        }

        if (!Stock.IsEmpty)
        {
            SaveUndo();
            int count = Math.Min(Options.DrawCount, Stock.Count);
            for (int i = 0; i < count; i++)
            {
                // Taking one card at a time from the top gives the same order as flipping a packet of three.
                var card = Stock.TakeTop(1)[0];
                Waste.Add(card with { IsFaceUp = true });
            }

            MoveCount++;
            RaiseChanged();
            return true;
        }

        if (CanRecycle)
        {
            SaveUndo();
            var waste = Waste.TakeTop(Waste.Count);
            // Turn the waste over as a whole: its bottom card becomes the stock's top, so draws repeat in order.
            for (int i = waste.Length - 1; i >= 0; i--)
            {
                Stock.Add(waste[i] with { IsFaceUp = false });
            }

            RecycleCount++;
            AddScore(KlondikeScoring.ForRecycle(Options.DrawCount));
            MoveCount++;
            RaiseChanged();
            return true;
        }

        return false;
    }

    public bool TryAutoMoveToFoundation(PileId from)
    {
        foreach (var foundation in Foundations)
        {
            if (CanMove(from, 1, foundation.Id))
            {
                return TryMove(from, 1, foundation.Id);
            }
        }

        return false;
    }

    public IEnumerable<Move> GetLegalMoves()
    {
        Pile[] sources = [Waste, .. Foundations, .. Tableau];
        Pile[] targets = [.. Foundations, .. Tableau];

        foreach (var source in sources)
        {
            int maxCount = source.Id.Kind == PileKind.Tableau ? source.Count : Math.Min(1, source.Count);
            for (int count = 1; count <= maxCount; count++)
            {
                // A longer run always contains the shorter one, so once a run breaks, longer ones do too.
                if (!KlondikeRules.IsMovableRun(source.Cards, source.Count - count))
                {
                    break;
                }

                foreach (var target in targets)
                {
                    if (CanMove(source.Id, count, target.Id))
                    {
                        yield return new Move(source.Id, count, target.Id);
                    }
                }
            }
        }
    }

    /// <summary>Plays the lowest-ranked tableau top card that a foundation accepts.</summary>
    public bool AutoCompleteStep()
    {
        if (!CanAutoComplete)
        {
            return false;
        }

        var candidate = Tableau
            .Where(column => !column.IsEmpty && Foundations.Any(f => CanMove(column.Id, 1, f.Id)))
            .OrderBy(column => column.Top!.Value.Card.Rank)
            .FirstOrDefault();

        return candidate is not null && TryAutoMoveToFoundation(candidate.Id);
    }

    /// <summary>Plays auto-complete to the end. Returns the number of cards moved.</summary>
    public int AutoComplete()
    {
        int moved = 0;
        while (AutoCompleteStep())
        {
            moved++;
        }

        return moved;
    }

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
        RecycleCount = snapshot.RecycleCount;
        RaiseChanged();
        return true;
    }

    public override string ToString() => string.Join(Environment.NewLine, _piles.Select(p => p.ToString()));

    private bool TryGetPile(PileId id, out Pile pile)
    {
        Pile? found = id.Kind switch
        {
            PileKind.Stock when id.Index == 0 => Stock,
            PileKind.Waste when id.Index == 0 => Waste,
            PileKind.Foundation when id.Index >= 0 && id.Index < Foundations.Count => Foundations[id.Index],
            PileKind.Tableau when id.Index >= 0 && id.Index < Tableau.Count => Tableau[id.Index],
            _ => null,
        };

        pile = found!;
        return found is not null;
    }

    /// <summary>Column <c>c</c> gets <c>c + 1</c> cards, dealt row by row; only each column's last card is face up.</summary>
    private void Deal(Card[] deck)
    {
        int next = 0;
        for (int row = 0; row < KlondikeRules.TableauCount; row++)
        {
            for (int column = row; column < KlondikeRules.TableauCount; column++)
            {
                Tableau[column].Add(new PileCard(deck[next++], IsFaceUp: column == row));
            }
        }

        Stock.AddRange(deck[next..].Select(card => new PileCard(card, IsFaceUp: false)));
    }

    private void TurnOverExposedCard(Pile source)
    {
        if (source.Id.Kind == PileKind.Tableau && source.Top is { IsFaceUp: false })
        {
            source.SetTopFaceUp(true);
            AddScore(KlondikeScoring.TurnOverTableauCard);
        }
    }

    private void AddScore(int points)
    {
        if (Options.Scoring == ScoringMode.Standard)
        {
            Score = Math.Max(0, Score + points);
        }
    }

    private void SaveUndo() =>
        _undo.Push(new Snapshot([.. _piles.Select(p => p.ToArray())], Score, MoveCount, RecycleCount));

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

    private sealed record Snapshot(PileCard[][] Piles, int Score, int MoveCount, int RecycleCount);
}
