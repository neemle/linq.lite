using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Neemle.LinqLite.Tools;

// No case id in the digest: xunit derives it from the assembly path, which differs from one checkout to another.
internal static class ListingDigest
{
    public static string Of(IEnumerable<TestCase> cases)
    {
        var lines = cases
            .Select(c => $"{c.DisplayName}\t{c.ShardKey}\t{c.Turn}\n")
            .Order(StringComparer.Ordinal);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Concat(lines))));
    }
}
