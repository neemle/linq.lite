using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Generator;

// SPIKE: a constant of the lambda, a const local or field included, as a literal of its own type.
internal static class LiteralText
{
    public static string? Of(IOperation operation, string? type)
    {
        if (Literal(operation.ConstantValue.Value) is not { } literal)
        {
            return null;
        }

        if (operation.Type is null)
        {
            return literal;
        }

        return type is null ? null : "unchecked((" + type + ")(" + literal + "))";
    }

    private static string? Literal(object? value) => value switch
    {
        null => "null",
        bool flag => flag ? "true" : "false",
        string text => SymbolDisplay.FormatLiteral(text, true),
        char letter => SymbolDisplay.FormatLiteral(letter, true),
        _ => Number(value),
    };

    private static string? Number(object value) => value switch
    {
        float number => Finite(number) ? number.ToString("R", CultureInfo.InvariantCulture) + "f" : null,
        double number => Finite(number) ? number.ToString("R", CultureInfo.InvariantCulture) + "d" : null,
        decimal number => number.ToString(CultureInfo.InvariantCulture) + "m",
        long number => number.ToString(CultureInfo.InvariantCulture) + "L",
        ulong number => number.ToString(CultureInfo.InvariantCulture) + "UL",
        uint number => number.ToString(CultureInfo.InvariantCulture) + "U",
        int number => number.ToString(CultureInfo.InvariantCulture),
        _ => Small(value),
    };

    private static string? Small(object value) => value switch
    {
        sbyte or byte or short or ushort => ((System.IFormattable)value).ToString(null, CultureInfo.InvariantCulture),
        _ => null,
    };

    private static bool Finite(double number) => !double.IsNaN(number) && !double.IsInfinity(number);
}
