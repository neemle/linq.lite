using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class ListingDigest
{
    public static string Of(IEnumerable<TestCase> cases)
    {
        var lines = cases
            .Select(c => $"{c.Id}\t{c.DisplayName}\t{c.ShardKey}\t{c.Turn}\n")
            .Order(StringComparer.Ordinal);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Concat(lines))));
    }
}
