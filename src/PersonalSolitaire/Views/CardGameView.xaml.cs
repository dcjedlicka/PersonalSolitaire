using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PersonalSolitaire.ViewModels;

namespace PersonalSolitaire.Views;

/// <summary>
/// Turns mouse input on the board into view-model calls. A press on a card becomes a drag once the
/// mouse moves far enough; otherwise releasing it is a click. All game rules stay in the view model.
/// </summary>
public partial class CardGameView : UserControl
{
    private static readonly TimeSpan MoveDuration = TimeSpan.FromMilliseconds(160);

    private PendingPress? _press;
    private bool _dragging;

    public CardGameView()
    {
        InitializeComponent();
    }

    private CardGameViewModel? ViewModel => DataContext as CardGameViewModel;

    /// <summary>Take keyboard focus so the shortcuts (Ctrl+Z, F2, Esc, H) work straight away.</summary>
    private void OnLoaded(object sender, RoutedEventArgs e) => Focus();

    /// <summary>
    /// A card element was just created. If the view model says the card came from somewhere else,
    /// start it there and slide it into place.
    /// </summary>
    private void OnCardLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not ContentPresenter { Content: CardViewModel { IsMoving: true } card } presenter)
        {
            return;
        }

        var shift = new TranslateTransform(card.FromX, card.FromY);
        presenter.RenderTransform = shift;

        if (card.IsBeingDealt && card.AnimationDelay > TimeSpan.Zero)
        {
            // Waiting its turn in the deal: stay invisible rather than sit face up on the stock. Before an
            // animation's BeginTime the property shows its base value, so the base value itself must be 0;
            // the animation then holds 1 once it has run. (Refresh makes a new element for every card, so
            // this never carries over to a later state.)
            presenter.Opacity = 0;
            presenter.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(1))) { BeginTime = card.AnimationDelay });
        }

        var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        var duration = new Duration(MoveDuration);
        shift.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(card.FromX, 0, duration) { BeginTime = card.AnimationDelay, EasingFunction = ease });
        shift.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(card.FromY, 0, duration) { BeginTime = card.AnimationDelay, EasingFunction = ease });
    }

    private void OnBoardMouseDown(object sender, MouseButtonEventArgs e)
    {
        Focus();
        e.Handled = true;
        if (ViewModel is not { } vm || vm.IsWon)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        var card = FindData<CardViewModel>(source);

        if (e.ClickCount >= 2 && card is not null)
        {
            _press = null;
            vm.DoubleClickCard(card);
            return;
        }

        _press = new PendingPress(card, FindData<PileViewModel>(source), e.GetPosition(this), e.GetPosition(Board));
        BoardSurface.CaptureMouse();
    }

    private void OnBoardMouseMove(object sender, MouseEventArgs e)
    {
        if (ViewModel is not { } vm || _press is not { } press)
        {
            return;
        }

        if (!_dragging)
        {
            var moved = e.GetPosition(this) - press.ScreenPoint;
            bool farEnough = Math.Abs(moved.X) >= SystemParameters.MinimumHorizontalDragDistance
                || Math.Abs(moved.Y) >= SystemParameters.MinimumVerticalDragDistance;
            if (!farEnough)
            {
                return;
            }

            if (press.Card is null || !vm.BeginDrag(press.Card))
            {
                // Moved off something that cannot be dragged: neither a drag nor a click.
                EndPress();
                return;
            }

            _dragging = true;
        }

        var offset = e.GetPosition(Board) - press.BoardPoint;
        vm.UpdateDrag(offset.X, offset.Y);
    }

    private void OnBoardMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel is not { } vm || _press is not { } press)
        {
            return;
        }

        bool wasDragging = _dragging;
        EndPress();

        if (wasDragging)
        {
            vm.EndDrag();
        }
        else if (press.Card is { } card)
        {
            vm.ClickCard(card);
        }
        else if (press.Pile is { } pile)
        {
            vm.ClickPile(pile);
        }
        else
        {
            vm.ClearSelectionCommand.Execute(null);
        }

        e.Handled = true;
    }

    /// <summary>If something steals the mouse mid-drag (Alt+Tab, a dialog), put the cards back.</summary>
    private void OnBoardLostMouseCapture(object sender, MouseEventArgs e)
    {
        if (_dragging)
        {
            ViewModel?.CancelDrag();
        }

        _press = null;
        _dragging = false;
    }

    private void EndPress()
    {
        _press = null;
        _dragging = false;
        if (BoardSurface.IsMouseCaptured)
        {
            // Clear the fields first: releasing capture raises LostMouseCapture.
            BoardSurface.ReleaseMouseCapture();
        }
    }

    /// <summary>Walks up from <paramref name="element"/> to the nearest element whose DataContext is a <typeparamref name="T"/>.</summary>
    private static T? FindData<T>(DependencyObject? element) where T : class
    {
        while (element is not null)
        {
            if (element is FrameworkElement { DataContext: T data })
            {
                return data;
            }

            element = element is Visual
                ? VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }

        return null;
    }

    /// <summary>A mouse press that has not yet become a click or a drag.</summary>
    private sealed record PendingPress(CardViewModel? Card, PileViewModel? Pile, Point ScreenPoint, Point BoardPoint);
}
