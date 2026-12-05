using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games.Klondike;

/// <summary>Suggests good moves and spots positions with nothing useful left to do.</summary>
public static class KlondikeHints
{
    /// <summary>
    /// The most useful legal card move, or null if there is none. Pointless moves are never suggested:
    /// shuffling face-up runs between columns, a King from one empty column to another, Aces between
    /// empty foundations, or cards back off a foundation.
    /// </summary>
    /// <remarks>Ranking: to a foundation, then moves that turn over a face-down card (most buried first),
    /// then waste to tableau, then emptying a column.</remarks>
    public static Move? FindBestMove(KlondikeGame game)
    {
        Move? best = null;
        int bestScore = int.MinValue;
        foreach (var move in game.GetLegalMoves())
        {
            if (Score(game, move) is { } score && score > bestScore)
            {
                best = move;
                bestScore = score;
            }
        }

        return best;
    }

    /// <summary>
    /// True when no useful move exists now and no card that will ever turn up on the waste
    /// (going round the stock, within the pass limit) can be played anywhere.
    /// </summary>
    public static bool IsStuck(KlondikeGame game)
    {
        if (game.IsWon || FindBestMove(game) is not null)
        {
            return false;
        }

        return !ReachableWasteTops(game).Any(card => CanPlayAnywhere(game, card));
    }

    private static int? Score(KlondikeGame game, Move move)
    {
        var source = game.GetPile(move.From);
        int start = source.Count - move.CardCount;
        bool fromTableau = move.From.Kind == PileKind.Tableau;
        bool exposesCard = fromTableau && start > 0 && !source.Cards[start - 1].IsFaceUp;
        int buried = fromTableau ? source.Cards.Take(start).Count(c => !c.IsFaceUp) : 0;

        return (move.From.Kind, move.To.Kind) switch
        {
            (PileKind.Foundation, _) => null,
            (_, PileKind.Foundation) => 300 + (exposesCard ? 50 : 0),
            (PileKind.Tableau, PileKind.Tableau) when exposesCard => 200 + buried,
            (PileKind.Waste, PileKind.Tableau) => 100,
            (PileKind.Tableau, PileKind.Tableau) when start == 0 && !game.GetPile(move.To).IsEmpty => 50,
            _ => null,
        };
    }

    private static bool CanPlayAnywhere(KlondikeGame game, Card card) =>
        game.Foundations.Any(f => KlondikeRules.CanPlaceOnFoundation(card, f.Top?.Card))
        || game.Tableau.Any(t => t.Top is not { IsFaceUp: false } && KlondikeRules.CanPlaceOnTableau(card, t.Top?.Card));

    /// <summary>Simulates going round the stock (up to twice) and collects every card that would be on top of the waste.</summary>
    private static HashSet<Card> ReachableWasteTops(KlondikeGame game)
    {
        var stock = game.Stock.Cards.Select(c => c.Card).ToList(); // top is last
        var waste = game.Waste.Cards.Select(c => c.Card).ToList();
        int recycles = game.RecycleCount;
        var seen = new HashSet<Card>();

        int total = stock.Count + waste.Count;
        for (int step = 0; step < 2 * (total + 2); step++)
        {
            if (stock.Count > 0)
            {
                for (int i = 0; i < game.Options.DrawCount && stock.Count > 0; i++)
                {
                    waste.Add(stock[^1]);
                    stock.RemoveAt(stock.Count - 1);
                }

                seen.Add(waste[^1]);
            }
            else if (waste.Count > 0 && (game.Options.MaxPasses is not { } max || recycles < max - 1))
            {
                for (int i = waste.Count - 1; i >= 0; i--)
                {
                    stock.Add(waste[i]);
                }

                waste.Clear();
                recycles++;
            }
            else
            {
                break;
            }
        }

        return seen;
    }
}
