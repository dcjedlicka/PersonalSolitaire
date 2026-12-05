using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// A card as drawn on the board: what it is, which way up, where it sits, and its state.
/// <see cref="X"/>/<see cref="Y"/> are relative to its pile, except for cards in the drag layer, where they are board coordinates.
/// </summary>
/// <param name="IsSelected">Highlighted: part of the click selection or of a hint (drawn with a gold outline).</param>
/// <param name="IsHidden">Being dragged: the pile leaves a gap while the drag layer draws the card under the mouse.</param>
/// <param name="FromX">When the card has just moved: how far left/right of its new spot it was, so the view can slide it in.</param>
/// <param name="FromY">As <paramref name="FromX"/>, vertically.</param>
/// <param name="AnimationDelay">How long to wait before sliding (used to stagger the deal).</param>
public sealed record CardViewModel(
    Card Card,
    bool IsFaceUp,
    PileId PileId,
    int Index,
    double X,
    double Y,
    bool IsSelected = false,
    bool IsHidden = false,
    double FromX = 0,
    double FromY = 0,
    TimeSpan AnimationDelay = default)
{
    public bool IsMoving => FromX != 0 || FromY != 0;
}
