using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// A sharing or documents case runs in a process of its own, on a shard of its kind dealt by turn; records have one.
internal static class ShardApart
{
    private const string Sharing = "LinqLite.Integration.Tests.OracleSharingTests.";

    private const string Documents = "LinqLite.Integration.Tests.OracleDocumentsTests.";

    private const int SharingLanes = 4;

    private const int DocumentLanes = 4;

    private const string Records = "OracleRecords";

    // The cases of this fixture run in a CI job of their own, as the last of the shards.
    public const string OwnJob = "CompileMatrix";

    public static IReadOnlyList<Func<TestCase, bool>> Lanes { get; } =
    [
        .. Enumerable.Range(0, SharingLanes).Select(lane => Lane(Sharing, lane, SharingLanes)),
        .. Enumerable.Range(0, DocumentLanes).Select(lane => Lane(Documents, lane, DocumentLanes)),
        test => test.Fixture == Records,
    ];

    public static bool Owns(TestCase test)
    {
        return Of(test, Sharing) || Of(test, Documents);
    }

    private static bool Of(TestCase test, string prefix)
    {
        return test.DisplayName.StartsWith(prefix, StringComparison.Ordinal);
    }

    private static Func<TestCase, bool> Lane(string prefix, int lane, int lanes)
    {
        return test => Of(test, prefix) && (test.Turn ?? 0) % lanes == lane;
    }
}
