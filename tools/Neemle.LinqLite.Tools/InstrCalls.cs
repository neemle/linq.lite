using System.Globalization;

namespace Neemle.LinqLite.Tools;

internal static class InstrCalls
{
    private const long Default = 200000;

    public static long From(string? text)
    {
        return string.IsNullOrEmpty(text) ? Default : Parse(text);
    }

    public static long Parse(string text)
    {
        var parsed = long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var calls);
        return parsed && calls > 0 ? calls : throw new ToolFailure($"INSTR_CALLS must be positive, got '{text}'");
    }
}
