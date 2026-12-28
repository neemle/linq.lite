using System;

namespace LinqLite.Emit;

// What a reducing terminal reads of its type texts: a number it adds or orders, and whether a value can be null.
internal static class Reductions
{
    private const string Wrapper = "global::System.Nullable<";

    public static (string Core, bool Nullable) Number(string text) =>
        text.StartsWith(Wrapper, StringComparison.Ordinal) ? (text[Wrapper.Length..^1], true)
        : text.EndsWith('?') ? (text[..^1], true)
        : (text, false);

    public static bool NeverNull(string text) => !text.StartsWith(Wrapper, StringComparison.Ordinal)
        && !text.EndsWith('?')
        && ValueTypes.Known(text) == true;

    public static string Accumulated(Terminal terminal) => TerminalForms.Argument(terminal.Kind) is
        TerminalArgumentForm.Selector or TerminalArgumentForm.Key or TerminalArgumentForm.KeyOrdered
        or TerminalArgumentForm.Projection
        ? Returned(terminal.Arguments[0].TypeText)
        : terminal.Arguments[0].TypeText;

    private static string Returned(string function)
    {
        var closing = function.LastIndexOf('>');
        var depth = 0;
        var start = 0;
        for (var index = function.IndexOf('<') + 1; index < closing; index++)
        {
            depth += Depth(function[index]);
            start = depth == 0 && function[index] == ',' ? index + 1 : start;
        }

        return function[start..closing].Trim();
    }

    private static int Depth(char letter) => letter switch
    {
        '<' or '(' or '[' => 1,
        '>' or ')' or ']' => -1,
        _ => 0,
    };
}
