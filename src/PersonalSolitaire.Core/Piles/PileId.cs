namespace PersonalSolitaire.Core.Piles;

/// <summary>Identifies a pile, such as the stock or tableau column 3. <see cref="Index"/> is zero-based.</summary>
public readonly record struct PileId(PileKind Kind, int Index = 0)
{
    public static PileId Stock => new(PileKind.Stock);

    public static PileId Waste => new(PileKind.Waste);

    public static PileId Foundation(int index) => new(PileKind.Foundation, index);

    public static PileId Tableau(int index) => new(PileKind.Tableau, index);

    public static PileId Cell(int index) => new(PileKind.Cell, index);

    /// <summary>"Stock", "Waste", or a one-based label such as "Tableau 3".</summary>
    public override string ToString() =>
        Kind is PileKind.Stock or PileKind.Waste ? Kind.ToString() : $"{Kind} {Index + 1}";
}
