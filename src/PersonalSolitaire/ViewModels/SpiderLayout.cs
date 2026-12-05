using System.Windows;
using PersonalSolitaire.Core.Games.Spider;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// Where Spider piles and cards go on the board, in logical units: the stock above column 1, the eight
/// foundations above columns 3–10, and ten fanned columns below.
/// </summary>
public sealed class SpiderLayout : IBoardLayout
{
    public const double Gap = 16;
    public const double Margin = 20;
    public const double RowGap = 24;
    public const double BoardWidth = 2 * Margin + SpiderRules.TableauCount * CardMetrics.CardWidth + (SpiderRules.TableauCount - 1) * Gap;

    /// <summary>Fits a dealt column plus a full run at full spacing; longer columns squeeze.</summary>
    public const double BoardHeight = 760;

    /// <summary>How far right each remaining deal's packet of cards sits in the stock, so you can count the deals left.</summary>
    public const double StockPacketOffset = 12;

    public const double TopRowY = Margin;
    public const double TableauY = Margin + CardMetrics.CardHeight + RowGap;

    /// <summary>Room for a column's fan: from the top of its first card to the top of its last.</summary>
    public const double ColumnFanHeight = BoardHeight - Margin - TableauY - CardMetrics.CardHeight;

    public static SpiderLayout Instance { get; } = new();

    /// <summary>Every Spider pile, in the same order as <c>SpiderGame.Piles</c>.</summary>
    public static IReadOnlyList<PileId> AllPiles { get; } =
    [
        PileId.Stock,
        .. Enumerable.Range(0, SpiderRules.FoundationCount).Select(PileId.Foundation),
        .. Enumerable.Range(0, SpiderRules.TableauCount).Select(PileId.Tableau),
    ];

    double IBoardLayout.BoardWidth => BoardWidth;

    double IBoardLayout.BoardHeight => BoardHeight;

    IReadOnlyList<PileId> IBoardLayout.AllPiles => AllPiles;

    public static double ColumnX(int column) => Margin + column * (CardMetrics.CardWidth + Gap);

    public static Point PilePosition(PileId id) => id.Kind switch
    {
        PileKind.Stock => new Point(ColumnX(0), TopRowY),
        PileKind.Foundation => new Point(ColumnX(2 + id.Index), TopRowY),
        PileKind.Tableau => new Point(ColumnX(id.Index), TableauY),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
    };

    public static Point[] CardOffsets(Pile pile) => pile.Id.Kind switch
    {
        PileKind.Tableau => CardMetrics.FanDown(pile.Cards, ColumnFanHeight),
        PileKind.Stock => StockOffsets(pile.Count),
        _ => new Point[pile.Count],
    };

    Point IBoardLayout.PilePosition(PileId id) => PilePosition(id);

    Point[] IBoardLayout.CardOffsets(Pile pile) => CardOffsets(pile);

    /// <summary>Each packet of ten (one deal) stacks a little to the right of the one below; the next deal is on the right.</summary>
    private static Point[] StockOffsets(int count)
    {
        var offsets = new Point[count];
        for (int i = 0; i < count; i++)
        {
            offsets[i] = new Point(i / SpiderRules.DealSize * StockPacketOffset, 0);
        }

        return offsets;
    }
}
