using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games;

/// <summary>
/// The operations every solitaire variant supports. The UI talks only to this interface plus
/// the variant's pile layout, so rules never live in the view.
/// </summary>
public interface ISolitaireGame
{
    GameDefinition Definition { get; }

    /// <summary>The deal number this game was shuffled with.</summary>
    int Seed { get; }

    /// <summary>All piles in the game.</summary>
    IReadOnlyList<Pile> Piles { get; }

    int Score { get; }

    int MoveCount { get; }

    bool IsWon { get; }

    bool CanUndo { get; }

    /// <summary>True when the rest of the game can be played automatically.</summary>
    bool CanAutoComplete { get; }

    /// <summary>Returns the pile with this id. Throws if the game has no such pile.</summary>
    Pile GetPile(PileId id);

    /// <summary>
    /// Whether the card at <paramref name="index"/> in <paramref name="pile"/>, together with every card
    /// on top of it, may be picked up (selected or dragged).
    /// </summary>
    bool CanPickUp(PileId pile, int index);

    /// <summary>Whether the top <paramref name="cardCount"/> cards of <paramref name="from"/> may move onto <paramref name="to"/>.</summary>
    bool CanMove(PileId from, int cardCount, PileId to);

    /// <summary>Makes the move if it is legal. Returns false, changing nothing, if it is not.</summary>
    bool TryMove(PileId from, int cardCount, PileId to);

    /// <summary>Whether clicking this pile does something (for example drawing from the stock).</summary>
    bool CanActivate(PileId pile);

    /// <summary>Performs the pile's click action, if it has one.</summary>
    bool TryActivate(PileId pile);

    /// <summary>Moves the top card of <paramref name="from"/> to a foundation if one accepts it (double-click).</summary>
    bool TryAutoMoveToFoundation(PileId from);

    /// <summary>Every legal card move in the current position. Pile activations (stock draws) are not included.</summary>
    IEnumerable<Move> GetLegalMoves();

    /// <summary>The most useful thing to do next, or null if nothing useful is left.</summary>
    Hint? GetHint();

    /// <summary>True when the game is not won and no useful move can ever be made from here.</summary>
    bool IsStuck { get; }

    /// <summary>Plays one card to a foundation as part of auto-complete. Returns false when no such move exists.</summary>
    bool AutoCompleteStep();

    /// <summary>Reverts the last change. Returns false if there is nothing to undo.</summary>
    bool Undo();

    /// <summary>Raised after any change to the game state, including undo.</summary>
    event EventHandler? StateChanged;

    /// <summary>Raised once when the game becomes won.</summary>
    event EventHandler? Won;
}
