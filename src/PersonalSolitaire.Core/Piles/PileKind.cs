namespace PersonalSolitaire.Core.Piles;

/// <summary>The role a pile plays in a game. Variants that need more (such as free cells) can add kinds.</summary>
public enum PileKind
{
    Stock,
    Waste,
    Foundation,
    Tableau,
}
