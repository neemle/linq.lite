using System;
using System.Globalization;

namespace Neemle.LinqLite.Tools;

internal sealed record OracleExpectation(int Chains, int Interceptors, int Intercepted, int Refused, int Records)
{
    public static OracleExpectation Read(string[] generator)
    {
        var last = generator.Length == 0 ? "" : generator[^1];
        var words = last.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var numbers = new int[5];
        for (var at = 0; at < numbers.Length; at++)
        {
            if (words.Length != numbers.Length
                || !int.TryParse(words[at], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[at]))
            {
                throw new ToolFailure($"the last line of the generator is no five counts: {last}");
            }
        }

        return numbers[0] > 0
            ? new OracleExpectation(numbers[0], numbers[1], numbers[2], numbers[3], numbers[4])
            : throw new ToolFailure("the generator printed no chains");
    }
}
