using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;

// Second pass (LINQ-99): a predicate over an int array as vector code. Count, Any, All, First and FirstOrDefault with a predicate (or after one Where) read the array a vector at a time when the predicate is plain int arithmetic and
// comparison over its parameter, literals and captured int values (no calls, no division, no overflow checks): the same answers as the scalar loop, because such a predicate has no effect, cannot throw, and gives the same value for an
// element however many lanes are computed at once (the arithmetic wraps like the scalar arithmetic does). The elements that do not fill a whole vector, and every machine without hardware vectors, run the scalar loop with the same expression.
internal static partial class QueryPlanner
{
    private static bool TryVectorPredicate(IReadOnlyList<Step> steps, string terminal, ITypeSymbol sourceType, ExpressionSyntax cursor, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        if (longCount || sourceType is not IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Int32 } || terminal is not ("Count" or "Any" or "All" or "First" or "FirstOrDefault")) return false;
        if (model.Compilation.Options is CSharpCompilationOptions { CheckOverflow: true }) return false;
        // A checked or unchecked region changes what the arithmetic of the lambda does (the lambda keeps it when it moves into a helper); the vector code is the default arithmetic only.
        if (cursor.Ancestors().Any(a => a is CheckedExpressionSyntax or CheckedStatementSyntax)) return false;
        // Either the terminal carries the predicate, or one Where in front of it does (Where(p).Count(), Where(p).Any(), Where(p).First()).
        var last = steps[^1];
        ExpressionSyntax? predicate;
        if (steps.Count == 1 && last.Args.Count == 1 && last.Args[0].NameColon == null && last.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }) predicate = last.Args[0].Expression;
        else if (steps.Count == 2 && steps[0].Method.Name == "Where" && steps[0].Args.Count == 1 && steps[0].Args[0].NameColon == null && steps[0].Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 } && last.Args.Count == 0 && terminal is not "All") predicate = steps[0].Args[0].Expression;
        else return false;
        if (terminal == "FirstOrDefault" && last.Args.Count != (steps.Count == 1 ? 1 : 0)) return false;
        // The front's structured fact of the predicate (3.6); a predicate that has none is compiled by the ordinary path.
        if (PredicateFacts.Read(predicate, model) is not IntPredicate fact) return false;
        var printer = new IntPredicatePrinter();
        var mask = printer.Vector(fact.Body);
        var scalar = printer.Scalar(fact.Body);

        var parameters = new List<string> { "int[] __source" };
        var arguments = new List<string> { SourceText(cursor) };
        for (var c = 0; c < fact.Captures.Length; c++)
        {
            parameters.Add($"int __c{c}");
            arguments.Add(fact.Captures[c]);
        }
        var broadcasts = new StringBuilder();
        foreach (var (text, name) in printer.Constants) broadcasts.Append($"var {name} = new global::System.Numerics.Vector<int>({text}); ");
        for (var c = 0; c < fact.Captures.Length; c++) broadcasts.Append($"var __b{c} = new global::System.Numerics.Vector<int>(__c{c}); ");
        var loadVector = "var __v = global::System.Numerics.Vector.LoadUnsafe(ref global::System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(__source), (nuint)__i);";
        var returnType = terminal switch { "Count" => "int", "Any" or "All" => "bool", _ => "int" };
        var text2 = new StringBuilder();
        text2.Append($"internal static {returnType} Query{id}({string.Join(", ", parameters)}) {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); int __n = __source.Length; int __i = 0; ");
        var noElement = "throw new global::System.InvalidOperationException(\"Sequence contains no " + (steps.Count == 1 ? "matching element" : "elements") + "\");";
        switch (terminal)
        {
            case "Count":
                text2.Append("int __count = 0; if (global::System.Numerics.Vector.IsHardwareAccelerated && __n >= global::System.Numerics.Vector<int>.Count) { ");
                text2.Append(broadcasts).Append($"int __w = global::System.Numerics.Vector<int>.Count; var __acc = global::System.Numerics.Vector<int>.Zero; for (; __i <= __n - __w; __i += __w) {{ {loadVector} __acc -= {mask}; }} __count = global::System.Numerics.Vector.Sum(__acc); }} ");
                text2.Append($"for (; __i < __n; __i++) {{ int __x = __source[__i]; if ({scalar}) __count++; }} return __count; }}");
                break;
            case "Any":
                text2.Append("if (global::System.Numerics.Vector.IsHardwareAccelerated && __n >= global::System.Numerics.Vector<int>.Count) { ");
                text2.Append(broadcasts).Append($"int __w = global::System.Numerics.Vector<int>.Count; for (; __i <= __n - __w; __i += __w) {{ {loadVector} if (!global::System.Numerics.Vector.EqualsAll({mask}, global::System.Numerics.Vector<int>.Zero)) return true; }} }} ");
                text2.Append($"for (; __i < __n; __i++) {{ int __x = __source[__i]; if ({scalar}) return true; }} return false; }}");
                break;
            case "All":
                text2.Append("if (global::System.Numerics.Vector.IsHardwareAccelerated && __n >= global::System.Numerics.Vector<int>.Count) { ");
                text2.Append(broadcasts).Append($"int __w = global::System.Numerics.Vector<int>.Count; for (; __i <= __n - __w; __i += __w) {{ {loadVector} if (!global::System.Numerics.Vector.EqualsAll({mask}, global::System.Numerics.Vector<int>.AllBitsSet)) break; }} }} ");
                text2.Append($"for (; __i < __n; __i++) {{ int __x = __source[__i]; if (!{scalar}) return false; }} return true; }}");
                break;
            default:
                {
                    // First, FirstOrDefault: the vector loop only finds the block that holds the first match; the scalar loop then walks that block and finds the element itself.
                    var missing = terminal == "First" ? noElement : "return default;";
                    text2.Append("if (global::System.Numerics.Vector.IsHardwareAccelerated && __n >= global::System.Numerics.Vector<int>.Count) { ");
                    text2.Append(broadcasts).Append($"int __w = global::System.Numerics.Vector<int>.Count; for (; __i <= __n - __w; __i += __w) {{ {loadVector} if (!global::System.Numerics.Vector.EqualsAll({mask}, global::System.Numerics.Vector<int>.Zero)) break; }} }} ");
                    text2.Append($"for (; __i < __n; __i++) {{ int __x = __source[__i]; if ({scalar}) return __x; }} {missing} }}");
                    break;
                }
        }
        helper = text2.ToString();
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = $"{terminal} with an int predicate over an int array as vector code (a vector at a time, the scalar loop for the rest)";
        return true;
    }
}
