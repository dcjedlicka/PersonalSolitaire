using System.Windows;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>Card size and column spacing shared by every game's board, in logical board units.</summary>
public static class CardMetrics
{
    public const double CardWidth = 100;
    public const double CardHeight = 140;

    /// <summary>Vertical step after a face-down card in a fanned column.</summary>
    public const double FaceDownOffset = 12;

    /// <summary>Vertical step after a face-up card, when the column has room.</summary>
    public const double FaceUpOffset = 28;

    /// <summary>The face-up step never shrinks below this, even in very long columns.</summary>
    public const double MinFaceUpOffset = 12;

    /// <summary>
    /// Fans a column downward: a tight step after face-down cards, a wider one after face-up cards.
    /// If the column would need more than <paramref name="availableHeight"/> (the room between the
    /// top of its first card and the top of its last), the face-up step shrinks to fit.
    /// </summary>
    public static Point[] FanDown(IReadOnlyList<PileCard> cards, double availableHeight)
    {
        var offsets = new Point[cards.Count];
        if (cards.Count == 0)
        {
            return offsets;
        }

        int faceDownSteps = 0;
        int faceUpSteps = 0;
        for (int i = 0; i < cards.Count - 1; i++)
        {
            if (cards[i].IsFaceUp)
            {
                faceUpSteps++;
            }
            else
            {
                faceDownSteps++;
            }
        }

        double faceUpStep = FaceUpOffset;
        if (faceUpSteps > 0 && faceDownSteps * FaceDownOffset + faceUpSteps * FaceUpOffset > availableHeight)
        {
            faceUpStep = Math.Max(MinFaceUpOffset, (availableHeight - faceDownSteps * FaceDownOffset) / faceUpSteps);
        }

        double y = 0;
        for (int i = 0; i < cards.Count; i++)
        {
            offsets[i] = new Point(0, y);
            y += cards[i].IsFaceUp ? faceUpStep : FaceDownOffset;
        }

        return offsets;
    }
}
