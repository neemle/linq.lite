using System.Text.RegularExpressions;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static partial class GateAssert
{
    public static void Names(string? text, string cause)
    {
        var named = text is not null && Unescaped(text).Contains(cause, StringComparison.Ordinal);
        Assert.True(named, "expected the text to name: " + cause);
    }

    public static void NamesNot(string? text, string cause)
    {
        var named = text is not null && Unescaped(text).Contains(cause, StringComparison.Ordinal);
        Assert.False(named, "expected the text not to name: " + cause);
    }

    public static void Raw(string? text, string expected)
    {
        var present = text is not null && text.Contains(expected, StringComparison.Ordinal);
        Assert.True(present, "expected the exact escaped text: " + expected);
    }

    private static string Unescaped(string text)
    {
        return EscapedPunctuation().Replace(text, "$1");
    }

    [GeneratedRegex(@"\\([!-/:-@\[-`{-~])")]
    private static partial Regex EscapedPunctuation();
}
