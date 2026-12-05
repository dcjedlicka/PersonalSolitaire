namespace PersonalSolitaire.Core.Piles;

/// <summary>The role a pile plays in a game. Variants that need more can add kinds.</summary>
public enum PileKind
{
    Stock,
    Waste,
    Foundation,
    Tableau,

    /// <summary>A FreeCell free cell: holds at most one card.</summary>
    Cell,
}
