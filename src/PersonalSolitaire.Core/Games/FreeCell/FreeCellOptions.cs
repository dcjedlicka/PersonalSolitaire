namespace PersonalSolitaire.Core.Games.FreeCell;

/// <summary>FreeCell rule options.</summary>
/// <param name="AutoPlaySafeCards">
/// After each move, send cards to the foundations automatically when no other card could still need them.
/// </param>
public sealed record FreeCellOptions(bool AutoPlaySafeCards = true);
