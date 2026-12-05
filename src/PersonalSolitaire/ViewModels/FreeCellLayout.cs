using System.Windows;
using PersonalSolitaire.Core.Games.FreeCell;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// Where FreeCell piles and cards go on the board, in logical units: free cells above columns 1–4,
/// foundations above columns 5–8, and eight fanned columns below.
/// </summary>
public sealed class FreeCellLayout : IBoardLayout
{
    public const double Gap = 20;
    public const double Margin = 20;
    public const double RowGap = 30;
    public const double BoardWidth = 2 * Margin + FreeCellRules.TableauCount * CardMetrics.CardWidth + (FreeCellRules.TableauCount - 1) * Gap;

    /// <summary>Fits a dealt column (7 cards) and a fair amount of building at full spacing; longer columns squeeze.</summary>
    public const double BoardHeight = 700;

    public const double TopRowY = Margin;
    public const double TableauY = Margin + CardMetrics.CardHeight + RowGap;

    /// <summary>Room for a column's fan: from the top of its first card to the top of its last.</summary>
    public const double ColumnFanHeight = BoardHeight - Margin - TableauY - CardMetrics.CardHeight;

    public static FreeCellLayout Instance { get; } = new();

    /// <summary>Every FreeCell pile, in the same order as <c>FreeCellGame.Piles</c>.</summary>
    public static IReadOnlyList<PileId> AllPiles { get; } =
    [
        .. Enumerable.Range(0, FreeCellRules.CellCount).Select(PileId.Cell),
        .. Enumerable.Range(0, FreeCellRules.FoundationCount).Select(PileId.Foundation),
        .. Enumerable.Range(0, FreeCellRules.TableauCount).Select(PileId.Tableau),
    ];

    /// <summary>Where the deal animation starts: centered on the top row, between the cells and foundations.</summary>
    public static Point DealOrigin { get; } = new((BoardWidth - CardMetrics.CardWidth) / 2, TopRowY);

    double IBoardLayout.BoardWidth => BoardWidth;

    double IBoardLayout.BoardHeight => BoardHeight;

    IReadOnlyList<PileId> IBoardLayout.AllPiles => AllPiles;

    public static double ColumnX(int column) => Margin + column * (CardMetrics.CardWidth + Gap);

    public static Point PilePosition(PileId id) => id.Kind switch
    {
        PileKind.Cell => new Point(ColumnX(id.Index), TopRowY),
        PileKind.Foundation => new Point(ColumnX(FreeCellRules.CellCount + id.Index), TopRowY),
        PileKind.Tableau => new Point(ColumnX(id.Index), TableauY),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
    };

    public static Point[] CardOffsets(Pile pile) => pile.Id.Kind == PileKind.Tableau
        ? CardMetrics.FanDown(pile.Cards, ColumnFanHeight)
        : new Point[pile.Count];

    Point IBoardLayout.PilePosition(PileId id) => PilePosition(id);

    Point[] IBoardLayout.CardOffsets(Pile pile) => CardOffsets(pile);
}
