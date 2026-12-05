using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.FreeCell;

/// <summary>Suggests good moves and spots positions with nothing useful left to do.</summary>
public static class FreeCellHints
{
    /// <summary>
    /// The most useful legal move, or null if there is none worth suggesting.
    /// </summary>
    /// <remarks>
    /// Ranking: to a foundation; a column move that uncovers a card (lower uncovered ranks first);
    /// a column move that empties a column; a free cell back onto a column; part of a column into an
    /// empty column; and last, a column card into a free cell, but only when that lets the card under it
    /// go somewhere useful next. Never suggested: moves between free cells, a free cell card into an empty
    /// column, a whole column into an empty column, and runs that already sit on their natural parent.
    /// </remarks>
    public static Move? FindBestMove(FreeCellGame game)
    {
        Move? best = null;
        int bestScore = int.MinValue;
        foreach (var move in game.GetLegalMoves())
        {
            if (Score(game, move, forStuckCheck: false) is { } score && score > bestScore)
            {
                best = move;
                bestScore = score;
            }
        }

        return best;
    }

    /// <summary>
    /// True when the game isn't won and every legal move is pointless (between free cells, a free cell into
    /// an empty column, a whole column into an empty column, or a run that already sits on its natural parent).
    /// </summary>
    public static bool IsStuck(FreeCellGame game) =>
        !game.IsWon && !game.GetLegalMoves().Any(move => Score(game, move, forStuckCheck: true) is not null);

    private static int? Score(FreeCellGame game, Move move, bool forStuckCheck)
    {
        var source = game.GetPile(move.From);
        var target = game.GetPile(move.To);
        int start = source.Count - move.CardCount;

        if (move.To.Kind == PileKind.Foundation)
        {
            return 300;
        }

        if (move.From.Kind == PileKind.Cell)
        {
            return move.To.Kind == PileKind.Tableau && !target.IsEmpty ? 150 : null;
        }

        // From a column from here on.
        switch (move.To.Kind)
        {
            case PileKind.Tableau when FreeCellRules.SitsOnNaturalParent(source.Cards, start):
                return null;

            case PileKind.Tableau when !target.IsEmpty:
                return start == 0 ? 180 : 200 + (13 - (int)source.Cards[start - 1].Card.Rank);

            case PileKind.Tableau:
                return start == 0 ? null : 100;

            case PileKind.Cell when start == 0:
                return 20; // Frees a column, which is worth more than a cell.

            case PileKind.Cell:
                if (forStuckCheck)
                {
                    return 10;
                }

                return UncoveredCardCanMoveUsefully(game, source, start - 1) ? 30 : null;

            default:
                return null;
        }
    }

    /// <summary>
    /// Whether the card at <paramref name="index"/> in <paramref name="column"/>, once it is on top, could go
    /// to a foundation, or onto another column without leaving its natural parent.
    /// </summary>
    private static bool UncoveredCardCanMoveUsefully(FreeCellGame game, Pile column, int index)
    {
        var card = column.Cards[index].Card;
        if (game.Foundations.Any(f => FreeCellRules.CanPlaceOnFoundation(card, f.Top?.Card)))
        {
            return true;
        }

        if (FreeCellRules.SitsOnNaturalParent(column.Cards, index))
        {
            return false;
        }

        return game.Tableau.Any(other =>
            other != column && other.Top is { } top && StandardRules.BuildsDownAlternating(card, top.Card));
    }
}
