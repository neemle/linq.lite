using Neemle.LinqLite.Tools;
using Xunit.v3;

namespace LinqLite.Integration.Tests;

// Marks tests that read a fixture built once per test process: the test-shard command keeps them in one shard.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SharedFixtureAttribute(string fixture) : Attribute, ITraitAttribute
{
    public string Fixture { get; } = fixture;

    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits() =>
        [new(TestListing.FixtureTrait, Fixture)];
}
