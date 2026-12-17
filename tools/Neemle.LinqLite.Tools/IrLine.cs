using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static class IrLine
{
    private static readonly Regex Refs = new("I *refs: *(.*)$", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    public static long Parse(string errors)
    {
        var matches = Refs.Matches(errors);
        if (matches.Count != 1)
        {
            throw new ToolFailure($"expected one I refs line, found {matches.Count}");
        }

        var digits = matches[0].Groups[1].Value.Replace(",", string.Empty, StringComparison.Ordinal).Trim();
        if (digits.Length == 0 || !digits.All(char.IsAsciiDigit))
        {
            throw new ToolFailure($"the I refs line holds no number: {matches[0].Value}");
        }

        return long.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
