using System.Globalization;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class LogText
{
    public static string Safe(this string? text)
    {
        var escaped = new StringBuilder();
        foreach (var c in text ?? "")
        {
            escaped.Append(Escape(c));
        }

        return escaped.ToString();
    }

    private static string Escape(char c)
    {
        return c switch
        {
            '\n' => "\\n",
            '\r' => "\\r",
            '\t' => "\\t",
            _ when Hidden(c) => $"\\u{(int)c:x4}",
            _ when Punctuation(c) => "\\" + c,
            _ => c.ToString(),
        };
    }

    private static bool Punctuation(char c)
    {
        return c is (>= '!' and <= '/') or (>= ':' and <= '@') or (>= '[' and <= '`') or (>= '{' and <= '~');
    }

    private static bool Hidden(char c)
    {
        var category = char.GetUnicodeCategory(c);
        var separator = category is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
        return char.IsControl(c) || separator || category == UnicodeCategory.Format;
    }
}
