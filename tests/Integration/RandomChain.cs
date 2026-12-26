using System.Collections.Immutable;

namespace LinqLite.Integration.Tests;

// One random chain as data, so that a failing one can be shortened: the source, a seed for every call and the
// seed of the last one. A plain last call replaces the drawn one while shortening.
internal sealed record RandomChain(RandomChainSource Source, RandomChainType Element, ImmutableArray<int> Links,
    int Terminal, bool Captures, bool NullSource)
{
    public const int PlainArray = -1;

    public const int PlainCount = -2;

    public static RandomChain Draw(Random random)
    {
        var source = RandomChainSource.Draw(random);
        var element = source.OnlyInts ? RandomChainType.Int : RandomChainType.All[random.Next(7)];
        var length = random.Next(20) switch { 0 => 0, < 5 => 1, < 11 => 2, < 16 => 3, < 18 => 4, _ => 5 };
        var links = ImmutableArray.CreateBuilder<int>(length);
        for (var i = 0; i < length; i++)
        {
            links.Add(random.Next());
        }

        return new RandomChain(source, element, links.ToImmutable(), random.Next(), random.Next(8) == 0,
            !source.OnlyInts && random.Next(40) == 0);
    }
}
