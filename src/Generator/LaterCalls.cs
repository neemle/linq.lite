using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// The later operators, bound by the shapes of the parameters that follow the source.
internal static class LaterCalls
{
    private const string Collections = "System.Collections.Generic";

    private static readonly Dictionary<string, OperatorKind> Rows = new()
    {
        { "TakeWhile:F", OperatorKind.TakeWhile },
        { "TakeWhile:I", OperatorKind.TakeWhileIndexed },
        { "SkipWhile:F", OperatorKind.SkipWhile },
        { "SkipWhile:I", OperatorKind.SkipWhileIndexed },
        { "SkipLast:N", OperatorKind.SkipLast },
        { "TakeLast:N", OperatorKind.TakeLast },
        { "Index:", OperatorKind.Index },
        { "DefaultIfEmpty:", OperatorKind.DefaultIfEmpty },
        { "DefaultIfEmpty:V", OperatorKind.DefaultIfEmptyValue },
        { "Cast:", OperatorKind.Cast },
        { "OfType:", OperatorKind.OfType },
        { "Reverse:", OperatorKind.Reverse },
        { "Distinct:", OperatorKind.Distinct },
        { "Distinct:C", OperatorKind.DistinctComparer },
        { "DistinctBy:F", OperatorKind.DistinctBy },
        { "DistinctBy:FC", OperatorKind.DistinctBy },
        { "Chunk:N", OperatorKind.Chunk },
        { "Zip:S", OperatorKind.Zip },
        { "Zip:SG", OperatorKind.ZipSelector },
        { "Zip:SS", OperatorKind.Zip3 },
        { "SelectMany:F", OperatorKind.SelectMany },
        { "SelectMany:I", OperatorKind.SelectManyIndexed },
        { "SelectMany:FG", OperatorKind.SelectManyResult },
        { "SelectMany:IG", OperatorKind.SelectManyResultIndexed },
        { "Order:", OperatorKind.Order },
        { "Order:C", OperatorKind.Order },
        { "OrderDescending:", OperatorKind.OrderDescending },
        { "OrderDescending:C", OperatorKind.OrderDescending },
        { "OrderBy:F", OperatorKind.OrderBy },
        { "OrderBy:FC", OperatorKind.OrderBy },
        { "OrderByDescending:F", OperatorKind.OrderByDescending },
        { "OrderByDescending:FC", OperatorKind.OrderByDescending },
        { "ThenBy:F", OperatorKind.ThenBy },
        { "ThenBy:FC", OperatorKind.ThenBy },
        { "ThenByDescending:F", OperatorKind.ThenByDescending },
        { "ThenByDescending:FC", OperatorKind.ThenByDescending },
        { "Union:S", OperatorKind.Union },
        { "Union:SC", OperatorKind.Union },
        { "Except:S", OperatorKind.Except },
        { "Except:SC", OperatorKind.Except },
        { "Intersect:S", OperatorKind.Intersect },
        { "Intersect:SC", OperatorKind.Intersect },
        { "UnionBy:SF", OperatorKind.UnionBy },
        { "UnionBy:SFC", OperatorKind.UnionBy },
        { "ExceptBy:SF", OperatorKind.ExceptBy },
        { "ExceptBy:SFC", OperatorKind.ExceptBy },
        { "IntersectBy:SF", OperatorKind.IntersectBy },
        { "IntersectBy:SFC", OperatorKind.IntersectBy },
        { "GroupBy:F", OperatorKind.GroupBy },
        { "GroupBy:FC", OperatorKind.GroupBy },
        { "GroupBy:FF", OperatorKind.GroupByElement },
        { "GroupBy:FFC", OperatorKind.GroupByElement },
        { "GroupBy:FG", OperatorKind.GroupByResult },
        { "GroupBy:FGC", OperatorKind.GroupByResult },
        { "GroupBy:FFG", OperatorKind.GroupByElementResult },
        { "GroupBy:FFGC", OperatorKind.GroupByElementResult },
        { "Join:SFFG", OperatorKind.Join },
        { "Join:SFFGC", OperatorKind.Join },
        { "GroupJoin:SFFG", OperatorKind.GroupJoin },
        { "GroupJoin:SFFGC", OperatorKind.GroupJoin },
        { "LeftJoin:SFFG", OperatorKind.LeftJoin },
        { "LeftJoin:SFFGC", OperatorKind.LeftJoin },
        { "RightJoin:SFFG", OperatorKind.RightJoin },
        { "RightJoin:SFFGC", OperatorKind.RightJoin },
    };

    private static readonly HashSet<string> Names = new(Rows.Keys.Select(key => key.Substring(0, key.IndexOf(':'))));

    // Asked of every call name the walk does not know, so the offered methods are listed once.
    private static readonly HashSet<string> Offered =
        new(Rows.Values.Where(LaterOperators.Offered).Select(OperatorTraits.Method));

    public static bool Named(string name) => Offered.Contains(name);

    public static OperatorKind? Of(IMethodSymbol declared)
    {
        if (!Names.Contains(declared.Name))
        {
            return null;
        }

        var shapes = string.Concat(declared.Parameters.Skip(1).Select(parameter => Shape(parameter.Type)));
        return Rows.TryGetValue(declared.Name + ":" + shapes, out var kind) && LaterOperators.Offered(kind)
            ? kind
            : null;
    }

    public static ArgumentKind Kind(ITypeSymbol declared) => declared switch
    {
        ITypeParameterSymbol => ArgumentKind.Item,
        { SpecialType: SpecialType.System_Int32 } => ArgumentKind.Count,
        _ when IsComparer(declared) => ArgumentKind.Comparer,
        _ when IsSequence(declared) => ArgumentKind.Operand,
        _ => ArgumentKind.Delegate,
    };

    public static ImmutableArray<StageArgument> Rest(LinqCall call, PlanTypes types)
    {
        var declared = (call.Method.ReducedFrom ?? call.Method).OriginalDefinition.Parameters.Skip(2);
        return
        [
            .. call.Parameters.Skip(1).Zip(declared, (bound, open) => new StageArgument(
                Kind(open.Type), types.Text(bound.Type), bound.Name)),
        ];
    }

    private static string Shape(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => "V",
        { SpecialType: SpecialType.System_Int32 } => "N",
        _ when IsComparer(type) => "C",
        _ when IsSequence(type) => "S",
        INamedTypeSymbol { Name: "Func" } function => FunctionShape(function),
        _ => "?",
    };

    private static string FunctionShape(INamedTypeSymbol function) => function.TypeArguments.Length switch
    {
        2 => "F",
        3 => function.TypeArguments[1].SpecialType == SpecialType.System_Int32 ? "I" : "G",
        4 => "G",
        _ => "?",
    };

    private static bool IsSequence(ITypeSymbol type) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T;

    private static bool IsComparer(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "IComparer" or "IEqualityComparer" } named
        && named.ContainingNamespace.ToDisplayString() == Collections;
}
