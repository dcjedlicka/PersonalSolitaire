namespace PersonalSolitaire.Core.Games.Spider;

/// <summary>Spider rule options.</summary>
/// <param name="SuitCount">How many suits the two decks' worth of cards use: 1 (easiest), 2 or 4 (hardest).</param>
public sealed record SpiderOptions(int SuitCount = 1)
{
    internal void Validate()
    {
        if (SuitCount is not (1 or 2 or 4))
        {
            throw new ArgumentOutOfRangeException(nameof(SuitCount), SuitCount, "Spider uses 1, 2 or 4 suits.");
        }
    }
}
