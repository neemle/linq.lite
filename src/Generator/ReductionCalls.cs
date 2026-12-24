using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// The overloads of LongCount, Sum, Average, Min, Max, MinBy, MaxBy and Contains that reduce a chain.
internal static class ReductionCalls
{
    // By method, parameter count behind the source, and what decides between the overloads: the source's element
    // without a parameter, else the last one. Sum, Min and Max of int without a parameter keep the terminals they had.
    private static readonly Dictionary<(string, int, ReductionType), TerminalKind> Overloads = new()
    {
        { ("LongCount", 0, ReductionType.Open), TerminalKind.LongCount },
        { ("LongCount", 1, ReductionType.Condition), TerminalKind.LongCountPredicate },
        { ("Sum", 0, ReductionType.Number), TerminalKind.SumNumber },
        { ("Sum", 1, ReductionType.Int), TerminalKind.SumSelector },
        { ("Sum", 1, ReductionType.Number), TerminalKind.SumSelector },
        { ("Average", 0, ReductionType.Int), TerminalKind.Average },
        { ("Average", 0, ReductionType.Number), TerminalKind.Average },
        { ("Average", 1, ReductionType.Int), TerminalKind.AverageSelector },
        { ("Average", 1, ReductionType.Number), TerminalKind.AverageSelector },
        { ("Min", 0, ReductionType.Number), TerminalKind.MinNumber },
        { ("Min", 0, ReductionType.Open), TerminalKind.MinElement },
        { ("Min", 1, ReductionType.Int), TerminalKind.MinSelector },
        { ("Min", 1, ReductionType.Number), TerminalKind.MinSelector },
        { ("Min", 1, ReductionType.Open), TerminalKind.MinProjected },
        { ("Min", 1, ReductionType.Order), TerminalKind.MinComparer },
        { ("Max", 0, ReductionType.Number), TerminalKind.MaxNumber },
        { ("Max", 0, ReductionType.Open), TerminalKind.MaxElement },
        { ("Max", 1, ReductionType.Int), TerminalKind.MaxSelector },
        { ("Max", 1, ReductionType.Number), TerminalKind.MaxSelector },
        { ("Max", 1, ReductionType.Open), TerminalKind.MaxProjected },
        { ("Max", 1, ReductionType.Order), TerminalKind.MaxComparer },
        { ("MinBy", 1, ReductionType.Open), TerminalKind.MinBy },
        { ("MinBy", 2, ReductionType.Order), TerminalKind.MinByComparer },
        { ("MaxBy", 1, ReductionType.Open), TerminalKind.MaxBy },
        { ("MaxBy", 2, ReductionType.Order), TerminalKind.MaxByComparer },
        { ("Contains", 2, ReductionType.Equality), TerminalKind.ContainsComparer },
    };

    public static TerminalKind? Of(IMethodSymbol definition)
    {
        if (definition.Parameters[0].Type is not INamedTypeSymbol { TypeArguments.Length: 1 } sequence)
        {
            return null;
        }

        var count = definition.Parameters.Length - 1;
        var decides = count == 0
            ? sequence.TypeArguments[0]
            : Returned(definition.Parameters.Last().Type);
        return Overloads.TryGetValue((definition.Name, count, Read(decides)), out var kind) ? kind : null;
    }

    // What a function returns; a comparer is read as itself.
    private static ITypeSymbol Returned(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "Func", TypeArguments.Length: 2 } function
        && function.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true }
            ? function.TypeArguments[1]
            : type;

    private static ReductionType Read(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => ReductionType.Open,
        { SpecialType: SpecialType.System_Boolean } => ReductionType.Condition,
        { SpecialType: SpecialType.System_Int32 } => ReductionType.Int,
        _ when IsNumber(type) => ReductionType.Number,
        _ when IsCollections(type, "IComparer") => ReductionType.Order,
        _ when IsCollections(type, "IEqualityComparer") => ReductionType.Equality,
        _ => ReductionType.Other,
    };

    private static bool IsCollections(ITypeSymbol type, string name) =>
        type is INamedTypeSymbol { TypeArguments.Length: 1 } named && named.Name == name
        && named.ContainingNamespace.ToDisplayString() == "System.Collections.Generic";

    private static bool IsNumber(ITypeSymbol type)
    {
        var core = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } wrapper
            ? wrapper.TypeArguments[0]
            : type;
        return core.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Single
            or SpecialType.System_Double or SpecialType.System_Decimal;
    }
}
