using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class Fnv1a64Tests
{
    public static TheoryData<string, ulong> Published => new()
    {
        { "", 0xcbf29ce484222325UL },
        { "a", 0xaf63dc4c8601ec8cUL },
        { "foobar", 0x85944171f73967e8UL },
    };

    [Theory]
    [MemberData(nameof(Published))]
    public void TheHashEqualsTheVectorOfTheAlgorithmSpecification(string text, ulong expected)
    {
        Assert.Equal(expected, Fnv1a64.Hash(text));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(7)]
    public void TheBucketIsTheHashModuloTheCountAndStaysBelowIt(int count)
    {
        foreach (var name in InstrManifests.RealNames())
        {
            var bucket = Fnv1a64.Bucket(name, count);

            Assert.Equal((int)(Fnv1a64.Hash(name) % (ulong)count), bucket);
            Assert.InRange(bucket, 0, count - 1);
        }
    }
}
