namespace PersonalSolitaire.Core.Games.Klondike;

public enum ScoringMode
{
    None,
    Standard,
}

/// <summary>Klondike rule options.</summary>
/// <param name="DrawCount">Cards turned from the stock per click: 1 or 3.</param>
/// <param name="MaxPasses">How many times you may go through the stock. <c>null</c> means unlimited.</param>
/// <param name="Scoring">Whether to keep a standard (Windows-style) score.</param>
public sealed record KlondikeOptions(int DrawCount = 1, int? MaxPasses = null, ScoringMode Scoring = ScoringMode.Standard)
{
    internal void Validate()
    {
        if (DrawCount is not (1 or 3))
        {
            throw new ArgumentOutOfRangeException(nameof(DrawCount), DrawCount, "Draw count must be 1 or 3.");
        }

        if (MaxPasses is < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxPasses), MaxPasses, "Max passes must be at least 1.");
        }
    }
}
