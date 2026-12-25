using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// A sharing case runs in a process of its own; the cases of each root and each heavy fixture take a shard of theirs.
internal static class ShardApart
{
    private const string Sharing = "LinqLite.Integration.Tests.OracleSharingTests.";

    private const string OfAList = "(root: List)";

    private const string Records = "OracleRecords";

    private const string Documents = "OracleDocuments";

    // The cases of this fixture run in a CI job of their own, as the last of the shards.
    public const string OwnJob = "CompileMatrix";

    public static IReadOnlyList<Func<TestCase, bool>> Lanes { get; } =
    [
        test => Owns(test) && !ReadsAList(test),
        test => Owns(test) && ReadsAList(test),
        test => test.Fixture == Records,
        test => test.Fixture == Documents,
    ];

    public static bool Owns(TestCase test)
    {
        return test.DisplayName.StartsWith(Sharing, StringComparison.Ordinal);
    }

    private static bool ReadsAList(TestCase test)
    {
        return test.DisplayName.EndsWith(OfAList, StringComparison.Ordinal);
    }
}
