using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// The game screen shared by every variant. Holds one <see cref="PileViewModel"/> per pile and refreshes
/// them from the model whenever the game changes. Supports click-to-move (click a card, then its
/// destination), drag-and-drop, double-click, hints and auto-finish, and records statistics. Each refresh
/// compares card positions with the previous one, so the view can slide moved cards.
/// A subclass supplies only what differs between games: creating a deal, titles and statistics key,
/// empty-slot labels, which piles react to a click, what double-click does, and how the deal animates.
/// </summary>
public abstract partial class CardGameViewModel : ObservableObject
{
    public const string StuckMessage = "No more moves. Undo or start a new game.";

    /// <summary>Gap between cards landing during the deal animation.</summary>
    protected static readonly TimeSpan DealStagger = TimeSpan.FromMilliseconds(18);

    /// <summary>Gap between cards landing on foundations in one change (FreeCell's safe auto-play chains).</summary>
    private static readonly TimeSpan FoundationStagger = TimeSpan.FromMilliseconds(90);

    private static readonly TimeSpan AutoFinishInterval = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan HintDuration = TimeSpan.FromSeconds(2.5);

    private readonly INavigator _navigator;
    private readonly StatisticsService? _statistics;
    private readonly IBoardLayout _layout;
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _autoFinishTimer;
    private readonly DispatcherTimer _hintTimer;
    private readonly Dictionary<Card, Point> _lastPositions = [];
    private Selection? _selection;
    private DragState? _drag;
    private HintState? _hint;
    private PileId? _activating;
    private bool _dealPending;
    private bool _startRecorded;
    private bool _winRecorded;
    private int _zCounter;

    /// <remarks>
    /// Runs the first refresh, so overrides used by <see cref="Refresh"/> (<see cref="SlotLabelFor"/>,
    /// <see cref="DealOrigin"/>, <see cref="DealDelay"/>, <see cref="GetInfoText"/>) must work from
    /// <see cref="Game"/> alone, not from fields the subclass sets in its own constructor.
    /// </remarks>
    protected CardGameViewModel(INavigator navigator, ISolitaireGame game, IBoardLayout layout, StatisticsService? statistics)
    {
        _navigator = navigator;
        _statistics = statistics;
        _layout = layout;
        Piles = [.. layout.AllPiles.Select(id => new PileViewModel(id, layout.PilePosition(id)))];

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Elapsed += _timer.Interval;

        _autoFinishTimer = new DispatcherTimer { Interval = AutoFinishInterval };
        _autoFinishTimer.Tick += (_, _) => AutoFinishStep();

        _hintTimer = new DispatcherTimer { Interval = HintDuration };
        _hintTimer.Tick += (_, _) => ClearHint();

        PrepareDealAnimation(game);
        Game = game;
    }

    public IReadOnlyList<PileViewModel> Piles { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DealText))]
    public partial ISolitaireGame Game { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElapsedText))]
    public partial TimeSpan Elapsed { get; private set; }

    /// <summary>An alert in the status bar, drawn in gold, such as "No more moves".</summary>
    [ObservableProperty]
    public partial string StatusMessage { get; private set; } = "";

    /// <summary>Plain information in the status bar, such as FreeCell's "Can move 5 cards at once". Empty when won.</summary>
    [ObservableProperty]
    public partial string InfoText { get; private set; } = "";

    /// <summary>Shown on the win screen when a personal best was set.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWinNote))]
    public partial string WinNote { get; private set; } = "";

    public bool HasWinNote => WinNote.Length > 0;

    /// <summary>The screen title, such as "Klondike · Draw 3".</summary>
    public abstract string Title { get; }

    /// <summary>The key statistics are recorded under, such as "klondike-draw3".</summary>
    public abstract string StatisticsKey { get; }

    /// <summary>Whether this game keeps a score worth showing.</summary>
    public virtual bool ShowScore => false;

    public string DealText => $"Deal #{Game.Seed}";

    public int Score => Game.Score;

    public int MoveCount => Game.MoveCount;

    public bool IsWon => Game.IsWon;

    public string ElapsedText => FormatTime(Elapsed);

    public bool IsTimerRunning => _timer.IsEnabled;

    public double BoardWidth => _layout.BoardWidth;

    public double BoardHeight => _layout.BoardHeight;

    public static string FormatTime(TimeSpan time) => $"{(int)time.TotalMinutes}:{time.Seconds:00}";

    // ----- What each game supplies -----

    /// <summary>Deals a new game of this variant with the same options.</summary>
    protected abstract ISolitaireGame CreateGame(int seed);

    /// <summary>Text in a pile's empty slot, such as "A" on a foundation.</summary>
    protected virtual string SlotLabelFor(PileId id) => "";

    /// <summary>Piles whose click is an action rather than picking up a card (Klondike's stock).</summary>
    protected virtual bool IsActivatedByClick(PileId id) => false;

    /// <summary>
    /// What double-clicking does to the top <paramref name="cardCount"/> cards of <paramref name="pile"/>. By default:
    /// send the top card to a foundation. More than one card only arrives when <see cref="DoubleClickMovesRuns"/> is true.
    /// </summary>
    protected virtual bool TryDoubleClickMove(PileId pile, int cardCount) =>
        cardCount == 1 && Game.TryAutoMoveToFoundation(pile);

    /// <summary>
    /// Whether double-clicking a card below the top acts on it and everything above it (Spider), if that run can be
    /// picked up. Otherwise only the top card reacts.
    /// </summary>
    protected virtual bool DoubleClickMovesRuns => false;

    /// <summary>
    /// How long a card arriving on <paramref name="pile"/> at <paramref name="index"/> waits before sliding, when the
    /// change came from clicking <paramref name="activated"/> (Spider staggers the ten cards of a stock deal).
    /// </summary>
    protected virtual TimeSpan ActivationArrivalDelay(PileId activated, PileId pile, int index) => TimeSpan.Zero;

    /// <summary>A status message for a click on <paramref name="pile"/> that did nothing, such as why the stock can't deal. Empty for none.</summary>
    protected virtual string ActivationRefusedMessage(PileId pile) => "";

    /// <summary>Where every card starts when a new deal animates onto the board.</summary>
    protected abstract Point DealOrigin { get; }

    /// <summary>How long a dealt card waits before sliding into place, or zero to slide at once.</summary>
    protected virtual TimeSpan DealDelay(PileId pile, int index) => TimeSpan.Zero;

    /// <summary>Plain information for the status bar while the game is in play (see <see cref="InfoText"/>).</summary>
    protected virtual string GetInfoText() => "";

    // ----- Drag and drop -----

    /// <summary>The cards being dragged, in board coordinates as they were when the drag started.</summary>
    public ObservableCollection<CardViewModel> DragCards { get; } = [];

    /// <summary>How far the dragged cards have moved from where they started, in board units.</summary>
    [ObservableProperty]
    public partial double DragOffsetX { get; private set; }

    [ObservableProperty]
    public partial double DragOffsetY { get; private set; }

    public bool IsDragging => _drag is not null;

    /// <summary>
    /// Starts dragging <paramref name="card"/> and everything on top of it. Returns false (and does
    /// nothing) if that card cannot be picked up.
    /// </summary>
    public bool BeginDrag(CardViewModel card)
    {
        CancelAutoFinish();
        if (!CanPickUp(card))
        {
            return false;
        }

        var pile = Game.GetPile(card.PileId);
        int count = pile.Count - card.Index;
        var pileVm = PileFor(card.PileId);
        var targets = Piles
            .Where(p => Game.CanMove(card.PileId, count, p.Id))
            .Select(p => p.Id)
            .ToHashSet();

        _selection = null;
        _hint = null;
        _drag = new DragState(card.PileId, card.Index, targets);
        DragOffsetX = 0;
        DragOffsetY = 0;

        DragCards.Clear();
        foreach (var c in pileVm.Cards.Skip(card.Index))
        {
            DragCards.Add(c with { X = pileVm.X + c.X, Y = pileVm.Y + c.Y, IsSelected = false, IsHidden = false, FromX = 0, FromY = 0 });
        }

        foreach (var p in Piles)
        {
            p.IsDropTarget = false;
        }

        OnPropertyChanged(nameof(IsDragging));
        Refresh();
        return true;
    }

    /// <summary>Moves the dragged cards and highlights the pile they would land on.</summary>
    public void UpdateDrag(double offsetX, double offsetY)
    {
        if (_drag is null)
        {
            return;
        }

        DragOffsetX = offsetX;
        DragOffsetY = offsetY;

        var target = FindDropTarget();
        foreach (var pileVm in Piles)
        {
            pileVm.IsDropTarget = pileVm.Id == target;
        }
    }

    /// <summary>Drops the cards. If they are over a legal pile they move there; otherwise they slide back.</summary>
    public bool EndDrag()
    {
        if (_drag is not { } drag)
        {
            return false;
        }

        var target = FindDropTarget();
        RememberDragPositions();
        ResetDrag();

        if (target is { } to && Game.TryMove(drag.Pile, Game.GetPile(drag.Pile).Count - drag.Index, to))
        {
            return true; // StateChanged refreshes the board
        }

        Refresh();
        return false;
    }

    /// <summary>Abandons a drag; the cards slide back to where they were.</summary>
    public void CancelDrag()
    {
        if (_drag is null)
        {
            return;
        }

        RememberDragPositions();
        ResetDrag();
        Refresh();
    }

    // ----- Clicks -----

    /// <summary>A single click on a card.</summary>
    public void ClickCard(CardViewModel card)
    {
        CancelAutoFinish();
        _hint = null;
        if (IsActivatedByClick(card.PileId))
        {
            Activate(card.PileId);
            return;
        }

        if (_selection is { } selection)
        {
            if (selection.Pile == card.PileId)
            {
                // Clicking the selected card again deselects; clicking another card in the same pile reselects.
                if (selection.Index == card.Index || !TrySelect(card))
                {
                    ClearSelection();
                }

                return;
            }

            if (TryMoveSelectionTo(card.PileId))
            {
                return;
            }

            // Not a legal destination: treat the click as picking a new card instead.
            if (!TrySelect(card))
            {
                ClearSelection();
            }

            return;
        }

        if (!TrySelect(card))
        {
            Refresh(); // clears any hint highlight
        }
    }

    /// <summary>A click on a pile's empty slot (or its background).</summary>
    public void ClickPile(PileViewModel pile)
    {
        CancelAutoFinish();
        _hint = null;
        if (IsActivatedByClick(pile.Id))
        {
            Activate(pile.Id);
            return;
        }

        if (_selection is null || !TryMoveSelectionTo(pile.Id))
        {
            _selection = null;
            Refresh();
        }
    }

    /// <summary>A double-click on a card: by default, send it to a foundation if one takes it.</summary>
    public void DoubleClickCard(CardViewModel card)
    {
        CancelAutoFinish();
        _hint = null;
        if (IsActivatedByClick(card.PileId))
        {
            // Fast clicks on the stock should each draw, not count as a double-click.
            Activate(card.PileId);
            return;
        }

        var pile = Game.GetPile(card.PileId);
        int count = pile.Count - card.Index;
        bool reacts = count == 1
            ? card.IsFaceUp
            : DoubleClickMovesRuns && Game.CanPickUp(card.PileId, card.Index);
        if (!reacts)
        {
            return;
        }

        _selection = null;
        if (!TryDoubleClickMove(card.PileId, count))
        {
            Refresh();
        }
    }

    // ----- Commands -----

    /// <summary>Esc: drop any selection or hint, and cancel any drag.</summary>
    [RelayCommand]
    private void ClearSelection()
    {
        if (_drag is not null)
        {
            CancelDrag();
        }

        if (_selection is not null || _hint is not null)
        {
            _selection = null;
            _hint = null;
            Refresh();
        }
    }

    [RelayCommand]
    private void NewGame() => StartGame(CreateGame(Deck.NewSeed()));

    /// <summary>Starts the same deal again from the beginning.</summary>
    [RelayCommand]
    private void Restart() => StartGame(CreateGame(Game.Seed));

    private bool CanUndo => Game.CanUndo;

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        CancelAutoFinish();
        _selection = null;
        _hint = null;
        Game.Undo();
    }

    private bool CanHint => !Game.IsWon;

    /// <summary>Highlights the most useful move for a moment, or the pile to click if that is the best option.</summary>
    [RelayCommand(CanExecute = nameof(CanHint))]
    private void Hint()
    {
        CancelAutoFinish();
        _selection = null;

        var hint = Game.GetHint();
        if (hint?.Move is { } move)
        {
            _hint = new HintState(move.From, Game.GetPile(move.From).Count - move.CardCount, move.To);
        }
        else if (hint?.PileToActivate is { } pile)
        {
            _hint = new HintState(null, 0, pile);
        }
        else
        {
            _hint = null;
        }

        Refresh();

        if (_hint is null)
        {
            if (StatusMessage.Length == 0)
            {
                StatusMessage = "No useful moves found.";
            }

            return;
        }

        _hintTimer.Stop();
        _hintTimer.Start();
    }

    public bool CanAutoFinish => Game.CanAutoComplete && !_autoFinishTimer.IsEnabled;

    /// <summary>Plays the remaining cards to the foundations one at a time, so you can watch them go.</summary>
    [RelayCommand(CanExecute = nameof(CanAutoFinish))]
    private void AutoFinish()
    {
        _selection = null;
        _hint = null;
        _autoFinishTimer.Start();
        NotifyAutoFinishChanged();
    }

    [RelayCommand]
    private void BackToMenu()
    {
        _timer.Stop();
        _hintTimer.Stop();
        CancelAutoFinish();
        _navigator.ShowMenu();
    }

    /// <summary>One auto-finish move (called by the timer; tests call it directly). Stops when nothing is left to play.</summary>
    internal bool AutoFinishStep()
    {
        bool moved = Game.AutoCompleteStep();
        if (!moved)
        {
            CancelAutoFinish();
        }

        return moved;
    }

    // ----- Internals -----

    partial void OnGameChanged(ISolitaireGame oldValue, ISolitaireGame newValue)
    {
        // oldValue is null on the first assignment, despite the generated signature.
        if (oldValue is not null)
        {
            oldValue.StateChanged -= OnGameStateChanged;
            oldValue.Won -= OnGameWon;
        }

        newValue.StateChanged += OnGameStateChanged;
        newValue.Won += OnGameWon;
        Refresh();
    }

    private void StartGame(ISolitaireGame game)
    {
        _timer.Stop();
        _hintTimer.Stop();
        CancelAutoFinish();
        ResetDrag();
        Elapsed = TimeSpan.Zero;
        _selection = null;
        _hint = null;
        _startRecorded = false;
        _winRecorded = false;
        WinNote = "";
        PrepareDealAnimation(game);
        Game = game;
        OnPropertyChanged(nameof(IsTimerRunning));
    }

    private void OnGameStateChanged(object? sender, EventArgs e)
    {
        _selection = null;
        _hint = null;
        if (!_startRecorded && Game.MoveCount > 0)
        {
            _startRecorded = true;
            _statistics?.RecordStart(StatisticsKey);
        }

        UpdateTimer();
        Refresh();
    }

    /// <summary>Records the win once per game, even if it is undone and won again.</summary>
    private void OnGameWon(object? sender, EventArgs e)
    {
        if (_winRecorded)
        {
            return;
        }

        _winRecorded = true;
        if (_statistics?.RecordWin(StatisticsKey, ShowScore ? Game.Score : null, Elapsed, Game.MoveCount) is { } result)
        {
            var notes = new List<string>();
            if (result.NewBestTime)
            {
                notes.Add("New best time!");
            }

            if (result.NewBestScore)
            {
                notes.Add("New best score!");
            }

            if (result.NewFewestMoves)
            {
                notes.Add("Fewest moves yet!");
            }

            WinNote = string.Join("  ·  ", notes);
        }
    }

    /// <summary>The clock starts with the first move and stops when the game is won.</summary>
    private void UpdateTimer()
    {
        if (Game.IsWon)
        {
            _timer.Stop();
        }
        else if (!_timer.IsEnabled)
        {
            _timer.Start();
        }

        OnPropertyChanged(nameof(IsTimerRunning));
    }

    private void ClearHint()
    {
        _hintTimer.Stop();
        if (_hint is not null)
        {
            _hint = null;
            Refresh();
        }
    }

    private void CancelAutoFinish()
    {
        if (_autoFinishTimer.IsEnabled)
        {
            _autoFinishTimer.Stop();
            NotifyAutoFinishChanged();
        }
    }

    private void NotifyAutoFinishChanged()
    {
        OnPropertyChanged(nameof(CanAutoFinish));
        AutoFinishCommand.NotifyCanExecuteChanged();
    }

    private void Activate(PileId pile)
    {
        _selection = null;
        _activating = pile; // read by the Refresh that the game's StateChanged triggers
        try
        {
            if (!Game.TryActivate(pile))
            {
                Refresh();
                if (ActivationRefusedMessage(pile) is { Length: > 0 } message)
                {
                    StatusMessage = message;
                }
            }
        }
        finally
        {
            _activating = null;
        }
    }

    /// <summary>Whether this card (with everything on top of it) can be selected or dragged.</summary>
    private bool CanPickUp(CardViewModel card) => Game.CanPickUp(card.PileId, card.Index);

    private bool TrySelect(CardViewModel card)
    {
        if (!CanPickUp(card))
        {
            return false;
        }

        _selection = new Selection(card.PileId, card.Index);
        Refresh();
        return true;
    }

    private bool TryMoveSelectionTo(PileId target)
    {
        if (_selection is not { } selection)
        {
            return false;
        }

        int count = Game.GetPile(selection.Pile).Count - selection.Index;
        _selection = null;
        if (Game.TryMove(selection.Pile, count, target))
        {
            return true; // the game's StateChanged refreshes the board
        }

        Refresh(); // nothing changed in the game, but the selection was dropped
        return false;
    }

    /// <summary>Of the piles the dragged cards may legally go to, the one they overlap most.</summary>
    private PileId? FindDropTarget()
    {
        if (_drag is not { } drag || DragCards.Count == 0)
        {
            return null;
        }

        var lead = DragCards[0];
        var dragged = new Rect(lead.X + DragOffsetX, lead.Y + DragOffsetY, CardMetrics.CardWidth, CardMetrics.CardHeight);

        PileId? best = null;
        double bestArea = 0;
        foreach (var pileVm in Piles)
        {
            if (!drag.Targets.Contains(pileVm.Id))
            {
                continue;
            }

            var overlap = Rect.Intersect(pileVm.Bounds, dragged);
            double area = overlap.IsEmpty ? 0 : overlap.Width * overlap.Height;
            if (area > bestArea)
            {
                bestArea = area;
                best = pileVm.Id;
            }
        }

        return best;
    }

    /// <summary>Dropped cards start their slide from where the mouse let go of them.</summary>
    private void RememberDragPositions()
    {
        foreach (var card in DragCards)
        {
            _lastPositions[card.Card] = new Point(card.X + DragOffsetX, card.Y + DragOffsetY);
        }
    }

    private void ResetDrag()
    {
        _drag = null;
        DragCards.Clear();
        DragOffsetX = 0;
        DragOffsetY = 0;
        foreach (var pileVm in Piles)
        {
            pileVm.IsDropTarget = false;
        }

        OnPropertyChanged(nameof(IsDragging));
    }

    /// <summary>Makes every card start at <see cref="DealOrigin"/>, so the next refresh deals them out.</summary>
    private void PrepareDealAnimation(ISolitaireGame game)
    {
        _lastPositions.Clear();
        var origin = DealOrigin;
        foreach (var card in game.Piles.SelectMany(p => p.Cards))
        {
            _lastPositions[card.Card] = origin;
        }

        _dealPending = true;
    }

    private PileViewModel PileFor(PileId id) => Piles.First(p => p.Id == id);

    /// <summary>
    /// When several cards reach the foundations in one change, lowest rank first, each waits a little
    /// longer than the one before, so they land one after another instead of all at once.
    /// </summary>
    private Dictionary<Card, TimeSpan> FoundationArrivalDelays()
    {
        var arriving = new List<Card>();
        foreach (var pileVm in Piles.Where(p => p.Id.Kind == PileKind.Foundation))
        {
            var pile = Game.GetPile(pileVm.Id);
            var offsets = _layout.CardOffsets(pile);
            for (int i = 0; i < pile.Count; i++)
            {
                var position = new Point(pileVm.X + offsets[i].X, pileVm.Y + offsets[i].Y);
                if (_lastPositions.TryGetValue(pile.Cards[i].Card, out var previous) && (previous - position).Length > 0.5)
                {
                    arriving.Add(pile.Cards[i].Card);
                }
            }
        }

        return arriving
            .OrderBy(card => card.Rank)
            .Select((card, order) => (card, delay: FoundationStagger * order))
            .ToDictionary(x => x.card, x => x.delay);
    }

    private void Refresh()
    {
        Dictionary<Card, TimeSpan> arrivalDelays = _dealPending ? [] : FoundationArrivalDelays();
        foreach (var pileVm in Piles)
        {
            var pile = Game.GetPile(pileVm.Id);
            var offsets = _layout.CardOffsets(pile);
            int? selectedFrom =
                _selection is { } s && s.Pile == pileVm.Id ? s.Index
                : _hint is { From: { } from } h && from == pileVm.Id ? h.Index
                : null;
            int? hiddenFrom = _drag is { } d && d.Pile == pileVm.Id ? d.Index : null;

            var cards = new List<CardViewModel>(pile.Count);
            bool anyMoving = false;
            for (int i = 0; i < pile.Count; i++)
            {
                var pileCard = pile.Cards[i];
                var position = new Point(pileVm.X + offsets[i].X, pileVm.Y + offsets[i].Y);
                double fromX = 0, fromY = 0;
                TimeSpan delay = default;
                if (_lastPositions.TryGetValue(pileCard.Card, out var previous) && (previous - position).Length > 0.5)
                {
                    fromX = previous.X - position.X;
                    fromY = previous.Y - position.Y;
                    anyMoving = true;
                    delay = _dealPending ? DealDelay(pileVm.Id, i)
                        : arrivalDelays.TryGetValue(pileCard.Card, out var arrival) ? arrival
                        : _activating is { } activated ? ActivationArrivalDelay(activated, pileVm.Id, i)
                        : TimeSpan.Zero;
                }

                _lastPositions[pileCard.Card] = position;
                cards.Add(new CardViewModel(
                    pileCard.Card, pileCard.IsFaceUp, pileVm.Id, i, offsets[i].X, offsets[i].Y,
                    IsSelected: selectedFrom is { } sel && i >= sel,
                    IsHidden: hiddenFrom is { } hid && i >= hid,
                    FromX: fromX, FromY: fromY, AnimationDelay: delay, IsBeingDealt: _dealPending));
            }

            pileVm.SetCards(cards);
            pileVm.SlotLabel = SlotLabelFor(pileVm.Id);
            if (_drag is null)
            {
                pileVm.IsDropTarget = _hint?.Target == pileVm.Id;
            }

            if (anyMoving)
            {
                pileVm.ZIndex = ++_zCounter;
            }
        }

        _dealPending = false;
        StatusMessage = Game.IsStuck ? StuckMessage : "";
        InfoText = Game.IsWon ? "" : GetInfoText();

        OnPropertyChanged(nameof(Score));
        OnPropertyChanged(nameof(MoveCount));
        OnPropertyChanged(nameof(IsWon));
        UndoCommand.NotifyCanExecuteChanged();
        HintCommand.NotifyCanExecuteChanged();
        NotifyAutoFinishChanged();
    }

    private readonly record struct Selection(PileId Pile, int Index);

    private sealed record DragState(PileId Pile, int Index, HashSet<PileId> Targets);

    /// <summary>A suggested move: cards from <see cref="Index"/> up in <see cref="From"/> go to <see cref="Target"/>. From is null for "click this pile".</summary>
    private sealed record HintState(PileId? From, int Index, PileId Target);
}
