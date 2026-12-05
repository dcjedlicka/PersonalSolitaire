using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.Spider;

/// <summary>Suggests good moves and spots positions with nothing useful left to do.</summary>
public static class SpiderHints
{
    /// <summary>
    /// The most useful legal card move, or null if there is none worth suggesting (then the hint is to deal).
    /// </summary>
    /// <remarks>
    /// Ranking: a move that completes a King-to-Ace run (400); one that uncovers a face-down card (300 plus the
    /// face-down cards under it, so deep columns come first); joining a run to a card of its own suit (200 plus
    /// the run's length, more if it empties a column); emptying a column onto another suit (150); uncovering a
    /// face-down card by moving into an empty column (120 plus the face-down cards under it); moving onto another
    /// suit when the face-up card it uncovers can then do something (100); and part of a column into an empty
    /// column, on the same condition (50). While empty columns block the deal, moves that empty a column are
    /// only suggested if they complete a run. Never suggested: a run that already sits on a card one rank higher
    /// of its own suit, moving a run from one off-suit parent to another, a whole column into an empty column,
    /// and any move that would bring back a position already seen in this game (so following hints never goes
    /// round in circles).
    /// </remarks>
    public static Move? FindBestMove(SpiderGame game)
    {
        HashSet<string>? past = null;
        Move? best = null;
        int bestScore = int.MinValue;
        foreach (var move in game.GetLegalMoves())
        {
            if (Score(game, move, forStuckCheck: false) is { } score && score > bestScore
                && !RepeatsPosition(game, move, ref past))
            {
                best = move;
                bestScore = score;
            }
        }

        return best;
    }

    /// <summary>
    /// A move from a column into an empty column that leaves the source column non-empty, so that every
    /// column can be filled and the stock can deal. Fewest cards first, and never one that brings back a position
    /// already seen in this game. Null if there is none.
    /// </summary>
    public static Move? FindMoveToFillEmptyColumn(SpiderGame game)
    {
        HashSet<string>? past = null;
        return FillMoves(game).Where(m => !RepeatsPosition(game, m, ref past)).Cast<Move?>().FirstOrDefault();
    }

    private static IEnumerable<Move> FillMoves(SpiderGame game) =>
        game.GetLegalMoves()
            .Where(m => game.GetPile(m.To).IsEmpty && m.CardCount < game.GetPile(m.From).Count)
            .OrderBy(m => m.CardCount);

    /// <summary>Whether <paramref name="move"/> leads to a position seen earlier in the game. Builds the set of past positions on first use.</summary>
    private static bool RepeatsPosition(SpiderGame game, Move move, ref HashSet<string>? past)
    {
        past ??= [.. game.PastPositionKeys];
        return past.Count > 0 && past.Contains(game.PositionKeyAfter(move));
    }

    /// <summary>
    /// True when the game isn't won, the stock can't deal, no column can be filled to let it deal, and every
    /// legal move is pointless.
    /// </summary>
    public static bool IsStuck(SpiderGame game)
    {
        if (game.IsWon || game.CanDeal)
        {
            return false;
        }

        // Runs on every redraw, so it skips the (costlier) check against past positions.
        if (!game.Stock.IsEmpty && FillMoves(game).Any())
        {
            return false;
        }

        return !game.GetLegalMoves().Any(move => Score(game, move, forStuckCheck: true) is not null);
    }

    private static int? Score(SpiderGame game, Move move, bool forStuckCheck)
    {
        var source = game.GetPile(move.From);
        var target = game.GetPile(move.To);
        int start = source.Count - move.CardCount;
        var moving = source.Cards[start].Card;

        if (SpiderRules.SitsOnSameSuitParent(source.Cards, start))
        {
            return null; // The longer run including its parent is the move to make, if any.
        }

        bool uncoversFaceDown = start > 0 && !source.Cards[start - 1].IsFaceUp;

        if (target.IsEmpty)
        {
            if (start == 0)
            {
                return null;
            }

            if (uncoversFaceDown)
            {
                return 120 + start;
            }

            // Spending an empty column is only worth it if the card it uncovers can then do something.
            // Otherwise the hint would bounce a card between an empty column and an off-suit parent.
            if (RevealedCardIsUseful(game, source, start - 1, target))
            {
                return 50;
            }

            return forStuckCheck ? 10 : null;
        }

        if (CompletesRun(source, start, target))
        {
            return 400;
        }

        if (start == 0 && !game.Stock.IsEmpty && !game.CanDeal)
        {
            // Empty columns are blocking the deal: emptying another one works against filling them
            // (and would undo the move that just filled one).
            return null;
        }

        if (uncoversFaceDown)
        {
            return 300 + start;
        }

        if (target.Top!.Value.Card.Suit == moving.Suit)
        {
            return 200 + move.CardCount + (start == 0 ? 50 : 0);
        }

        if (start == 0)
        {
            return 150;
        }

        // Onto another suit, uncovering a face-up card.
        var below = source.Cards[start - 1].Card;
        if (below.Rank == moving.Rank + 1)
        {
            return null; // From one off-suit parent to another.
        }

        if (forStuckCheck)
        {
            return 10;
        }

        return RevealedCardIsUseful(game, source, start - 1, target) ? 100 : null;
    }

    /// <summary>Whether moving the cards from <paramref name="start"/> onto <paramref name="target"/> leaves a complete run on top of it.</summary>
    private static bool CompletesRun(Pile source, int start, Pile target)
    {
        if (source.Top!.Value.Card.Rank != Rank.Ace)
        {
            return false;
        }

        List<PileCard> combined = [.. target.Cards, .. source.Cards.Skip(start)];
        return SpiderRules.HasCompleteRunOnTop(combined);
    }

    /// <summary>
    /// Whether the face-up card at <paramref name="index"/> in <paramref name="column"/>, once it is on top, leads
    /// to a same-suit join: the run it belongs to could go onto a card one rank higher of its suit in another
    /// column (not the move's target), or a run of its suit from another column could join onto it. Only a join
    /// counts, because the hints never undo one; looser tests let them bounce a run in and out of an empty column.
    /// </summary>
    private static bool RevealedCardIsUseful(SpiderGame game, Pile column, int index, Pile target)
    {
        int runStart = index;
        while (runStart > 0 && SpiderRules.SitsOnSameSuitParent(column.Cards, runStart))
        {
            runStart--;
        }

        var runBase = column.Cards[runStart].Card;
        var revealed = column.Cards[index].Card;
        foreach (var other in game.Tableau)
        {
            if (other == column || other == target)
            {
                continue;
            }

            if (other.Top is { IsFaceUp: true } top && SpiderRules.BuildsDownInSuit(runBase, top.Card))
            {
                return true;
            }

            for (int i = other.Count - 1; i >= 0 && SpiderRules.IsMovableRun(other.Cards, i); i--)
            {
                if (SpiderRules.BuildsDownInSuit(other.Cards[i].Card, revealed) && !SpiderRules.SitsOnSameSuitParent(other.Cards, i))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
