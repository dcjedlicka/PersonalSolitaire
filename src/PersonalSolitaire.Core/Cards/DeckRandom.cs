namespace PersonalSolitaire.Core.Cards;

/// <summary>
/// A small, fully specified random number generator (SplitMix64) used for shuffling.
/// <see cref="System.Random"/> does not promise the same sequence for a seed across .NET versions;
/// this does, so a deal number always produces the same deal.
/// </summary>
internal sealed class DeckRandom
{
    private ulong _state;

    public DeckRandom(int seed)
    {
        _state = unchecked((ulong)(uint)seed);
    }

    public ulong NextUInt64()
    {
        unchecked
        {
            ulong z = _state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    /// <summary>Returns a uniformly distributed integer in [0, <paramref name="maxExclusive"/>).</summary>
    public int NextInt(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxExclusive);

        ulong bound = (ulong)maxExclusive;
        // Reject the lowest (2^64 mod bound) values so every result is equally likely.
        ulong threshold = unchecked(0UL - bound) % bound;
        while (true)
        {
            ulong r = NextUInt64();
            if (r >= threshold)
            {
                return (int)(r % bound);
            }
        }
    }
}
