using PersonalSolitaire.Core.Cards;

namespace PersonalSolitaire.Tests.Cards;

public class DeckRandomTests
{
    [Fact]
    public void Matches_splitmix64_reference_output()
    {
        // Published SplitMix64 reference value for seed 0.
        var random = new DeckRandom(0);

        Assert.Equal(0xE220A8397B1DCDAFUL, random.NextUInt64());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(52)]
    public void NextInt_stays_in_range_and_covers_it(int maxExclusive)
    {
        var random = new DeckRandom(99);
        var seen = new HashSet<int>();

        for (int i = 0; i < 5000; i++)
        {
            int value = random.NextInt(maxExclusive);
            Assert.InRange(value, 0, maxExclusive - 1);
            seen.Add(value);
        }

        Assert.Equal(maxExclusive, seen.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NextInt_rejects_non_positive_bounds(int maxExclusive)
    {
        var random = new DeckRandom(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(maxExclusive));
    }
}
