using System.Collections.Generic;
using Microsoft.CodeAnalysis.Operations;

namespace LinqLite.Generator;

// SPIKE: the token of a built-in operator.
internal static class OperatorText
{
    private static readonly Dictionary<BinaryOperatorKind, string> Two = new()
    {
        [BinaryOperatorKind.Add] = "+",
        [BinaryOperatorKind.Subtract] = "-",
        [BinaryOperatorKind.Multiply] = "*",
        [BinaryOperatorKind.Divide] = "/",
        [BinaryOperatorKind.Remainder] = "%",
        [BinaryOperatorKind.LeftShift] = "<<",
        [BinaryOperatorKind.RightShift] = ">>",
        [BinaryOperatorKind.UnsignedRightShift] = ">>>",
        [BinaryOperatorKind.And] = "&",
        [BinaryOperatorKind.Or] = "|",
        [BinaryOperatorKind.ExclusiveOr] = "^",
        [BinaryOperatorKind.ConditionalAnd] = "&&",
        [BinaryOperatorKind.ConditionalOr] = "||",
        [BinaryOperatorKind.Equals] = "==",
        [BinaryOperatorKind.NotEquals] = "!=",
        [BinaryOperatorKind.LessThan] = "<",
        [BinaryOperatorKind.LessThanOrEqual] = "<=",
        [BinaryOperatorKind.GreaterThanOrEqual] = ">=",
        [BinaryOperatorKind.GreaterThan] = ">",
    };

    public static string? Of(BinaryOperatorKind kind) => Two.TryGetValue(kind, out var token) ? token : null;

    public static string? Of(UnaryOperatorKind kind) => kind switch
    {
        UnaryOperatorKind.Not => "!",
        UnaryOperatorKind.Minus => "-",
        UnaryOperatorKind.Plus => "+",
        UnaryOperatorKind.BitwiseNegation => "~",
        _ => null,
    };
}
