using System;

namespace Neemle.LinqLite.Tools;

// A test class that needs a whole runner runs in a process of its own and, among several shards, in a shard of its
// own: the sharing test holds the whole oracle program in one compilation.
internal static class ShardApart
{
    private const string Sharing = "LinqLite.Integration.Tests.OracleSharingTests.";

    public static bool Owns(TestCase test)
    {
        return test.DisplayName.StartsWith(Sharing, StringComparison.Ordinal);
    }
}
