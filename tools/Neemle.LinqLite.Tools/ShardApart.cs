using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// A sharing case runs in a process of its own; those cases and each of the two heavy fixtures take a shard of theirs.
internal static class ShardApart
{
    private const string Sharing = "LinqLite.Integration.Tests.OracleSharingTests.";

    private const string Records = "OracleRecords";

    private const string Documents = "OracleDocuments";

    public static IReadOnlyList<Func<TestCase, bool>> Lanes { get; } =
        [Owns, test => test.Fixture == Records, test => test.Fixture == Documents];

    public static bool Owns(TestCase test)
    {
        return test.DisplayName.StartsWith(Sharing, StringComparison.Ordinal);
    }
}
