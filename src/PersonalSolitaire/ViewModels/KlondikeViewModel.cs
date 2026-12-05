using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// The Klondike game screen. Holds one <see cref="PileViewModel"/> per pile and refreshes them from
/// the model whenever the game changes. Supports click-to-move (click a card, then its destination),
/// drag-and-drop, double-click to foundation, hints and auto-finish, and records statistics.
/// Each refresh compares card positions with the previous one, so the view can slide moved cards.
/// </summary>
public sealed partial class KlondikeViewModel : ObservableObject
{
    public const string StuckMessage = "No more moves. Undo or start a new game.";

    private static readonly TimeSpan AutoFinishInterval = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan HintDuration = TimeSpan.FromSeconds(2.5);
    private static readonly TimeSpan DealStagger = TimeSpan.FromMilliseconds(18);

    private readonly INavigator _navigator;
    private readonly StatisticsService? _statistics;
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _autoFinishTimer;
    private readonly DispatcherTimer _hintTimer;
    private readonly Dictionary<Card, Point> _lastPositions = [];
    private Selection? _selection;
    private DragState? _drag;
    private HintState? _hint;
    private bool _dealPending;
    private bool _startRecorded;
    private bool _winRecorded;
    private int _zCounter;

    public KlondikeViewModel(INavigator navigator, KlondikeOptions options, StatisticsService? statistics = null)
        : this(navigator, new KlondikeGame(Deck.NewSeed(), options), statistics)
    {
    }

    internal KlondikeViewModel(INavigator navigator, KlondikeGame game, StatisticsService? statistics = null)
    {
        _navigator = navigator;
        _statistics = statistics;
        Options = game.Options;
        Piles = [.. KlondikeLayout.AllPiles.Select(id => new PileViewModel(id, KlondikeLayout.PilePosition(id)))];

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Elapsed += _timer.Interval;

        _autoFinishTimer = new DispatcherTimer { Interval = AutoFinishInterval };
        _autoFinishTimer.Tick += (_, _) => AutoFinishStep();

        _hintTimer = new DispatcherTimer { Interval = HintDuration };
        _hintTimer.Tick += (_, _) => ClearHint();

        PrepareDealAnimation(game);
        Game = game;
    }

    public KlondikeOptions Options { get; }

    public IReadOnlyList<PileViewModel> Piles { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DealText))]
    public partial KlondikeGame Game { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElapsedText))]
    public partial TimeSpan Elapsed { get; private set; }

    /// <summary>A note in the status bar, such as "No more moves".</summary>
    [ObservableProperty]
    public partial string StatusMessage { get; private set; } = "";

    /// <summary>Shown on the win screen when a personal best was set.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWinNote))]
    public partial string WinNote { get; private set; } = "";

    public bool HasWinNote => WinNote.Length > 0;

    public string Title => $"Klondike · Draw {Options.DrawCount}";

    public string DealText => $"Deal #{Game.Seed}";

    /// <summary>The statistics key for these options, such as "klondike-draw3".</summary>
    public string StatisticsKey => StatisticsKeyFor(Options);

    public bool ShowScore => Options.Scoring == ScoringMode.Standard;

    public int Score => Game.Score;

    public int MoveCount => Game.MoveCount;

    public bool IsWon => Game.IsWon;

    public string ElapsedText => FormatTime(Elapsed);

    public bool IsTimerRunning => _timer.IsEnabled;

    public double BoardWidth => KlondikeLayout.BoardWidth;

    public double BoardHeight => KlondikeLayout.BoardHeight;

    public static string StatisticsKeyFor(KlondikeOptions options) => $"klondike-draw{options.DrawCount}";

    public static string FormatTime(TimeSpan time) => $"{(int)time.TotalMinutes}:{time.Seconds:00}";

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
        if (card.PileId.Kind == PileKind.Stock)
        {
            ActivateStock();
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
        if (pile.Id.Kind == PileKind.Stock)
        {
            ActivateStock();
            return;
        }

        if (_selection is null || !TryMoveSelectionTo(pile.Id))
        {
            _selection = null;
            Refresh();
        }
    }

    /// <summary>A double-click on a card: send it to a foundation if one takes it.</summary>
    public void DoubleClickCard(CardViewModel card)
    {
        CancelAutoFinish();
        _hint = null;
        if (card.PileId.Kind == PileKind.Stock)
        {
            // Fast clicks on the stock should each draw, not count as a double-click.
            ActivateStock();
            return;
        }

        var pile = Game.GetPile(card.PileId);
        if (card.Index != pile.Count - 1 || !card.IsFaceUp)
        {
            return;
        }

        _selection = null;
        if (!Game.TryAutoMoveToFoundation(card.PileId))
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
    private void NewGame() => StartGame(new KlondikeGame(Deck.NewSeed(), Options));

    /// <summary>Starts the same deal again from the beginning.</summary>
    [RelayCommand]
    private void Restart() => StartGame(new KlondikeGame(Game.Seed, Options));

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

    /// <summary>Highlights the most useful move for a moment, or the stock if drawing is the best option.</summary>
    [RelayCommand(CanExecute = nameof(CanHint))]
    private void Hint()
    {
        CancelAutoFinish();
        _selection = null;

        if (KlondikeHints.FindBestMove(Game) is { } move)
        {
            _hint = new HintState(move.From, Game.GetPile(move.From).Count - move.CardCount, move.To);
        }
        else if (Game.CanActivate(PileId.Stock))
        {
            _hint = new HintState(null, 0, PileId.Stock);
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

    partial void OnGameChanged(KlondikeGame oldValue, KlondikeGame newValue)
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

    private void StartGame(KlondikeGame game)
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

    private void ActivateStock()
    {
        _selection = null;
        if (!Game.TryActivate(PileId.Stock))
        {
            Refresh();
        }
    }

    /// <summary>Whether this card (with everything on top of it) can be selected or dragged.</summary>
    private bool CanPickUp(CardViewModel card)
    {
        var pile = Game.GetPile(card.PileId);
        return card.PileId.Kind switch
        {
            PileKind.Tableau => KlondikeRules.IsMovableRun(pile.Cards, card.Index),
            PileKind.Waste or PileKind.Foundation => card.IsFaceUp && card.Index == pile.Count - 1,
            _ => false,
        };
    }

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
        var dragged = new Rect(lead.X + DragOffsetX, lead.Y + DragOffsetY, KlondikeLayout.CardWidth, KlondikeLayout.CardHeight);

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

    /// <summary>Makes every card start at the stock, so the next refresh deals them out.</summary>
    private void PrepareDealAnimation(KlondikeGame game)
    {
        _lastPositions.Clear();
        var stock = KlondikeLayout.PilePosition(PileId.Stock);
        foreach (var card in game.Piles.SelectMany(p => p.Cards))
        {
            _lastPositions[card.Card] = stock;
        }

        _dealPending = true;
    }

    /// <summary>Order in which the deal puts this tableau card down (row by row, left to right).</summary>
    private static int DealOrder(int column, int row) => row * 7 - row * (row - 1) / 2 + (column - row);

    private PileViewModel PileFor(PileId id) => Piles.First(p => p.Id == id);

    private void Refresh()
    {
        foreach (var pileVm in Piles)
        {
            var pile = Game.GetPile(pileVm.Id);
            var offsets = KlondikeLayout.CardOffsets(pile, Options.DrawCount);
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
                    if (_dealPending && pileVm.Id.Kind == PileKind.Tableau)
                    {
                        delay = DealStagger * DealOrder(pileVm.Id.Index, i);
                    }
                }

                _lastPositions[pileCard.Card] = position;
                cards.Add(new CardViewModel(
                    pileCard.Card, pileCard.IsFaceUp, pileVm.Id, i, offsets[i].X, offsets[i].Y,
                    IsSelected: selectedFrom is { } sel && i >= sel,
                    IsHidden: hiddenFrom is { } hid && i >= hid,
                    FromX: fromX, FromY: fromY, AnimationDelay: delay));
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
        StatusMessage = !Game.IsWon && KlondikeHints.IsStuck(Game) ? StuckMessage : "";

        OnPropertyChanged(nameof(Score));
        OnPropertyChanged(nameof(MoveCount));
        OnPropertyChanged(nameof(IsWon));
        UndoCommand.NotifyCanExecuteChanged();
        HintCommand.NotifyCanExecuteChanged();
        NotifyAutoFinishChanged();
    }

    private string SlotLabelFor(PileId id) => id.Kind switch
    {
        PileKind.Stock => Game.CanRecycle ? "↻" : "",
        PileKind.Foundation => "A",
        PileKind.Tableau => "K",
        _ => "",
    };

    private readonly record struct Selection(PileId Pile, int Index);

    private sealed record DragState(PileId Pile, int Index, HashSet<PileId> Targets);

    /// <summary>A suggested move: cards from <see cref="Index"/> up in <see cref="From"/> go to <see cref="Target"/>. From is null for "click the stock".</summary>
    private sealed record HintState(PileId? From, int Index, PileId Target);
}
