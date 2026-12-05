using System.Windows;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// Where one game's piles and cards go on its board, in logical units. The view draws the board at
/// this fixed size inside a Viewbox, so it scales with the window. Cards are <see cref="CardMetrics"/> sized.
/// </summary>
public interface IBoardLayout
{
    double BoardWidth { get; }

    double BoardHeight { get; }

    /// <summary>Every pile on the board.</summary>
    IReadOnlyList<PileId> AllPiles { get; }

    /// <summary>Top-left corner of a pile.</summary>
    Point PilePosition(PileId id);

    /// <summary>Each card's offset from its pile's corner, bottom card first.</summary>
    Point[] CardOffsets(Pile pile);
}
