using Xunit;

namespace LinqLite.Integration.Tests;

internal static class GateAssert
{
    public static void Names(string? text, string cause)
    {
        var named = text is not null && text.Contains(cause, StringComparison.Ordinal);
        Assert.True(named, "expected the text to name: " + cause);
    }

    public static void NamesNot(string? text, string cause)
    {
        var named = text is not null && text.Contains(cause, StringComparison.Ordinal);
        Assert.False(named, "expected the text not to name: " + cause);
    }
}
