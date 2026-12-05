using System.Windows;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// Where Klondike piles and cards go on the board, in logical units. The static members describe the
/// fixed geometry; an instance adds the draw count (for the Draw 3 waste fan) to serve as the board's
/// <see cref="IBoardLayout"/>.
/// </summary>
public sealed class KlondikeLayout(int drawCount) : IBoardLayout
{
    public const double CardWidth = CardMetrics.CardWidth;
    public const double CardHeight = CardMetrics.CardHeight;
    public const double Gap = 20;
    public const double Margin = 20;
    public const double RowGap = 30;
    public const double BoardWidth = 2 * Margin + KlondikeRules.TableauCount * CardWidth + (KlondikeRules.TableauCount - 1) * Gap;
    /// <summary>Fits typical columns at full spacing; the longest possible column (6 down + 12 up) squeezes to fit.</summary>
    public const double BoardHeight = 640;

    public const double FaceDownOffset = CardMetrics.FaceDownOffset;
    public const double FaceUpOffset = CardMetrics.FaceUpOffset;
    public const double MinFaceUpOffset = CardMetrics.MinFaceUpOffset;
    public const double WasteFanOffset = 22;

    public const double TopRowY = Margin;
    public const double TableauY = Margin + CardHeight + RowGap;

    /// <summary>Every Klondike pile, in the same order as <c>KlondikeGame.Piles</c>.</summary>
    public static IReadOnlyList<PileId> AllPiles { get; } =
    [
        PileId.Stock,
        PileId.Waste,
        .. Enumerable.Range(0, KlondikeRules.FoundationCount).Select(PileId.Foundation),
        .. Enumerable.Range(0, KlondikeRules.TableauCount).Select(PileId.Tableau),
    ];

    double IBoardLayout.BoardWidth => BoardWidth;

    double IBoardLayout.BoardHeight => BoardHeight;

    IReadOnlyList<PileId> IBoardLayout.AllPiles => AllPiles;

    public static double ColumnX(int column) => Margin + column * (CardWidth + Gap);

    /// <summary>Top-left corner of a pile. Stock and waste sit above columns 1–2, foundations above columns 4–7.</summary>
    public static Point PilePosition(PileId id) => id.Kind switch
    {
        PileKind.Stock => new Point(ColumnX(0), TopRowY),
        PileKind.Waste => new Point(ColumnX(1), TopRowY),
        PileKind.Foundation => new Point(ColumnX(3 + id.Index), TopRowY),
        PileKind.Tableau => new Point(ColumnX(id.Index), TableauY),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
    };

    /// <summary>Each card's offset from its pile's corner, bottom card first.</summary>
    public static Point[] CardOffsets(Pile pile, int drawCount) => pile.Id.Kind switch
    {
        PileKind.Tableau => CardMetrics.FanDown(pile.Cards, BoardHeight - Margin - TableauY - CardHeight),
        PileKind.Waste when drawCount > 1 => WasteFanOffsets(pile.Count, drawCount),
        _ => new Point[pile.Count],
    };

    Point IBoardLayout.PilePosition(PileId id) => PilePosition(id);

    Point[] IBoardLayout.CardOffsets(Pile pile) => CardOffsets(pile, drawCount);

    /// <summary>In Draw 3, the top three waste cards fan to the right; the rest stack underneath.</summary>
    private static Point[] WasteFanOffsets(int count, int drawCount)
    {
        var offsets = new Point[count];
        int firstVisible = Math.Max(0, count - drawCount);
        for (int i = firstVisible; i < count; i++)
        {
            offsets[i] = new Point((i - firstVisible) * WasteFanOffset, 0);
        }

        return offsets;
    }
}
