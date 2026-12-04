using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.Core.Games;

/// <summary>Moving the top <see cref="CardCount"/> cards of one pile onto another.</summary>
public readonly record struct Move(PileId From, int CardCount, PileId To)
{
    public override string ToString() => $"{CardCount} from {From} to {To}";
}
