using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static partial class LogText
{
    private const string Markdown = "`|<>[]\\";

    public static string Safe(this string? text)
    {
        var escaped = new StringBuilder();
        foreach (var c in text ?? "")
        {
            escaped.Append(Escape(c));
        }

        return Colons().Replace(escaped.ToString(), ":\\");
    }

    private static string Escape(char c)
    {
        return c switch
        {
            '\n' => "\\n",
            '\r' => "\\r",
            '\t' => "\\t",
            _ when Hidden(c) => $"\\u{(int)c:x4}",
            _ when Markdown.Contains(c) => "\\" + c,
            _ => c.ToString(),
        };
    }

    private static bool Hidden(char c)
    {
        var category = char.GetUnicodeCategory(c);
        var separator = category is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
        return char.IsControl(c) || separator || category == UnicodeCategory.Format;
    }

    [GeneratedRegex(":(?=:)")]
    private static partial Regex Colons();
}
