using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.FreeCell;

/// <summary>
/// A game of FreeCell: four free cells, four foundations and eight columns, every card face up.
/// Every change is undoable; a snapshot of all piles is saved before each one. Cards sent to the
/// foundations by safe auto-play belong to the move that caused them, so one undo reverts both.
/// </summary>
public sealed class FreeCellGame : ISolitaireGame
{
    private readonly Pile[] _piles;
    private readonly Stack<Snapshot> _undo = new();
    private bool _wasWon;

    /// <summary>Deals a new game from the deck shuffled with <paramref name="seed"/>.</summary>
    /// <remarks>With safe auto-play on, any Aces (and the Twos they free) that land on top go straight to the foundations.</remarks>
    public FreeCellGame(int seed, FreeCellOptions? options = null)
        : this(options ?? new FreeCellOptions())
    {
        Seed = seed;
        Deal(Deck.CreateShuffled(seed));
        if (Options.AutoPlaySafeCards)
        {
            AutoPlaySafeCards();
        }

        _wasWon = IsWon;
    }

    /// <summary>Test hook: starts from an arbitrary layout. Piles not in <paramref name="layout"/> start empty. No auto-play runs until the first move.</summary>
    internal FreeCellGame(FreeCellOptions options, IReadOnlyDictionary<PileId, IEnumerable<PileCard>> layout)
        : this(options)
    {
        foreach (var (id, cards) in layout)
        {
            GetPile(id).Reset(cards);
        }

        _wasWon = IsWon;
    }

    private FreeCellGame(FreeCellOptions options)
    {
        Options = options;
        Cells = [.. Enumerable.Range(0, FreeCellRules.CellCount).Select(i => new Pile(PileId.Cell(i)))];
        Foundations = [.. Enumerable.Range(0, FreeCellRules.FoundationCount).Select(i => new Pile(PileId.Foundation(i)))];
        Tableau = [.. Enumerable.Range(0, FreeCellRules.TableauCount).Select(i => new Pile(PileId.Tableau(i)))];
        _piles = [.. Cells, .. Foundations, .. Tableau];
    }

    public event EventHandler? StateChanged;

    public event EventHandler? Won;

    public GameDefinition Definition => GameCatalog.FreeCell;

    public FreeCellOptions Options { get; }

    public int Seed { get; }

    public IReadOnlyList<Pile> Piles => _piles;

    public IReadOnlyList<Pile> Cells { get; }

    public IReadOnlyList<Pile> Foundations { get; }

    public IReadOnlyList<Pile> Tableau { get; }

    /// <summary>FreeCell keeps no score.</summary>
    public int Score => 0;

    /// <summary>Moves the player made. Cards sent home by safe auto-play don't count.</summary>
    public int MoveCount { get; private set; }

    public bool IsWon => Foundations.All(f => f.Count == 13);

    public bool CanUndo => _undo.Count > 0;

    /// <summary>
    /// True when every column is in descending rank order (suits and colors don't matter). Then the
    /// lowest card left is always on top of a column or in a cell, so everything can be played home.
    /// </summary>
    public bool CanAutoComplete =>
        !IsWon
        && Tableau.All(column => Enumerable.Range(1, Math.Max(0, column.Count - 1))
            .All(i => column.Cards[i].Card.Rank <= column.Cards[i - 1].Card.Rank));

    public int EmptyCellCount => Cells.Count(c => c.IsEmpty);

    public int EmptyColumnCount => Tableau.Count(c => c.IsEmpty);

    public bool IsStuck => FreeCellHints.IsStuck(this);

    /// <summary>The longest run that can move at once right now, onto a non-empty column or into an empty one.</summary>
    public int MaxMovableCards(bool toEmptyColumn) =>
        FreeCellRules.MaxMovableCards(EmptyCellCount, EmptyColumnCount, toEmptyColumn);

    public Pile GetPile(PileId id) =>
        TryGetPile(id, out var pile)
            ? pile
            : throw new ArgumentOutOfRangeException(nameof(id), id, "FreeCell has no such pile.");

    /// <summary>
    /// A card in a free cell, or a valid run from a column that is short enough to move onto another
    /// column. Foundation cards stay put.
    /// </summary>
    public bool CanPickUp(PileId pile, int index)
    {
        if (!TryGetPile(pile, out var source) || index < 0 || index >= source.Count)
        {
            return false;
        }

        return pile.Kind switch
        {
            PileKind.Cell => true,
            PileKind.Tableau => FreeCellRules.IsMovableRun(source.Cards, index)
                && source.Count - index <= MaxMovableCards(toEmptyColumn: false),
            _ => false,
        };
    }

    public bool CanMove(PileId from, int cardCount, PileId to)
    {
        if (from == to || cardCount < 1)
        {
            return false;
        }

        if (!TryGetPile(from, out var source) || !TryGetPile(to, out var target) || cardCount > source.Count)
        {
            return false;
        }

        int start = source.Count - cardCount;
        bool sourceAllows = from.Kind switch
        {
            PileKind.Tableau => FreeCellRules.IsMovableRun(source.Cards, start),
            PileKind.Cell => cardCount == 1,
            _ => false, // Cards never leave a foundation.
        };
        if (!sourceAllows)
        {
            return false;
        }

        Card moving = source.Cards[start].Card;
        return to.Kind switch
        {
            PileKind.Foundation => cardCount == 1 && FreeCellRules.CanPlaceOnFoundation(moving, target.Top?.Card),
            PileKind.Cell => cardCount == 1 && target.IsEmpty,
            PileKind.Tableau => FreeCellRules.CanPlaceOnTableau(moving, target.Top?.Card)
                && cardCount <= MaxMovableCards(toEmptyColumn: target.IsEmpty),
            _ => false,
        };
    }

    public bool TryMove(PileId from, int cardCount, PileId to)
    {
        if (!CanMove(from, cardCount, to))
        {
            return false;
        }

        SaveUndo();
        GetPile(to).AddRange(GetPile(from).TakeTop(cardCount));
        MoveCount++;
        if (Options.AutoPlaySafeCards)
        {
            AutoPlaySafeCards();
        }

        RaiseChanged();
        return true;
    }

    /// <summary>FreeCell has nothing to click.</summary>
    public bool CanActivate(PileId pile) => false;

    public bool TryActivate(PileId pile) => false;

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

    /// <summary>Moves the top card of a column into the first empty free cell.</summary>
    public bool TryMoveToFreeCell(PileId from)
    {
        if (from.Kind != PileKind.Tableau || Cells.FirstOrDefault(c => c.IsEmpty) is not { } cell)
        {
            return false;
        }

        return TryMove(from, 1, cell.Id);
    }

    public IEnumerable<Move> GetLegalMoves()
    {
        Pile[] sources = [.. Cells, .. Tableau];
        Pile[] targets = [.. Foundations, .. Cells, .. Tableau];

        foreach (var source in sources)
        {
            int maxCount = source.Id.Kind == PileKind.Tableau ? source.Count : Math.Min(1, source.Count);
            for (int count = 1; count <= maxCount; count++)
            {
                // A longer run always contains the shorter one, so once a run breaks, longer ones do too.
                if (!FreeCellRules.IsMovableRun(source.Cards, source.Count - count))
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

    public Hint? GetHint() => FreeCellHints.FindBestMove(this) is { } move ? Hint.ForMove(move) : null;

    /// <summary>Plays the lowest-ranked card on top of a column or in a cell that a foundation accepts.</summary>
    public bool AutoCompleteStep()
    {
        if (!CanAutoComplete)
        {
            return false;
        }

        var candidate = Cells.Concat(Tableau)
            .Where(pile => !pile.IsEmpty && Foundations.Any(f => CanMove(pile.Id, 1, f.Id)))
            .OrderBy(pile => pile.Top!.Value.Card.Rank)
            .FirstOrDefault();
        if (candidate is null)
        {
            return false;
        }

        // One card per step, so the view can pace the animation: no safe auto-play here.
        var foundation = Foundations.First(f => CanMove(candidate.Id, 1, f.Id));
        SaveUndo();
        foundation.AddRange(candidate.TakeTop(1));
        MoveCount++;
        RaiseChanged();
        return true;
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

        MoveCount = snapshot.MoveCount;
        RaiseChanged();
        return true;
    }

    public override string ToString() => string.Join(Environment.NewLine, _piles.Select(p => p.ToString()));

    /// <summary>The rank on top of the foundation holding <paramref name="suit"/>, or 0 if it has none yet.</summary>
    internal int FoundationRank(Suit suit) =>
        Foundations.FirstOrDefault(f => f.Top?.Card.Suit == suit)?.Top is { } top ? (int)top.Card.Rank : 0;

    private bool TryGetPile(PileId id, out Pile pile)
    {
        Pile? found = id.Kind switch
        {
            PileKind.Cell when id.Index >= 0 && id.Index < Cells.Count => Cells[id.Index],
            PileKind.Foundation when id.Index >= 0 && id.Index < Foundations.Count => Foundations[id.Index],
            PileKind.Tableau when id.Index >= 0 && id.Index < Tableau.Count => Tableau[id.Index],
            _ => null,
        };

        pile = found!;
        return found is not null;
    }

    /// <summary>Deals left to right, row by row: card <c>i</c> goes to column <c>i % 8</c>, so columns 1–4 get 7 cards and 5–8 get 6.</summary>
    private void Deal(Card[] deck)
    {
        for (int i = 0; i < deck.Length; i++)
        {
            Tableau[i % FreeCellRules.TableauCount].Add(new PileCard(deck[i], IsFaceUp: true));
        }
    }

    /// <summary>Repeatedly sends the lowest safe card from a cell or column top to its foundation.</summary>
    private void AutoPlaySafeCards()
    {
        while (true)
        {
            var source = Cells.Concat(Tableau)
                .Where(pile => pile.Top is { } top && FreeCellRules.IsSafeToAutoPlay(top.Card, FoundationRank))
                .OrderBy(pile => pile.Top!.Value.Card.Rank)
                .FirstOrDefault();
            if (source is null)
            {
                return;
            }

            var foundation = Foundations.First(f => FreeCellRules.CanPlaceOnFoundation(source.Top!.Value.Card, f.Top?.Card));
            foundation.AddRange(source.TakeTop(1));
        }
    }

    private void SaveUndo() => _undo.Push(new Snapshot([.. _piles.Select(p => p.ToArray())], MoveCount));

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

    private sealed record Snapshot(PileCard[][] Piles, int MoveCount);
}
