using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// A sharing case runs in a process of its own; the sharing cases, dealt by turn, and each heavy fixture have shards.
internal static class ShardApart
{
    private const string Sharing = "LinqLite.Integration.Tests.OracleSharingTests.";

    private const int SharingLanes = 8;

    private const string Records = "OracleRecords";

    private const string Documents = "OracleDocuments";

    // The cases of this fixture run in a CI job of their own, as the last of the shards.
    public const string OwnJob = "CompileMatrix";

    public static IReadOnlyList<Func<TestCase, bool>> Lanes { get; } =
    [
        .. Enumerable.Range(0, SharingLanes).Select(SharingLane),
        test => test.Fixture == Records,
        test => test.Fixture == Documents,
    ];

    public static bool Owns(TestCase test)
    {
        return test.DisplayName.StartsWith(Sharing, StringComparison.Ordinal);
    }

    private static Func<TestCase, bool> SharingLane(int lane)
    {
        return test => Owns(test) && (test.Turn ?? 0) % SharingLanes == lane;
    }
}
