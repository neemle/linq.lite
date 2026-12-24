using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal static class LineDifference
{
    public static IEnumerable<string> Of(string[] actual, string[] expected)
    {
        for (var at = 0; at < Math.Max(actual.Length, expected.Length); at++)
        {
            var got = at < actual.Length ? actual[at] : null;
            var wanted = at < expected.Length ? expected[at] : null;
            if (got == wanted)
            {
                continue;
            }

            yield return $"line {at + 1}";
            yield return $"< {got ?? "(no line)"}";
            yield return $"> {wanted ?? "(no line)"}";
        }
    }
}
