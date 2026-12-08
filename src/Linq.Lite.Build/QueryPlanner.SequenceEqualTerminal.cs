using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq SequenceEqual.cs; MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// SequenceEqual(second) and SequenceEqual(second, comparer) called on a source itself (no stage in front). The BCL decides by the run-time types of the two sequences, only through interfaces: both are ICollection<T>,
// then the counts are compared (a span of two arrays or Lists is the same comparison without the interface calls), then both are IList<T> and the elements are compared by index with the comparer or the default one;
// otherwise the two enumerators are taken (first, second) and walked together. The helper is that method with the same tests, so it is exact for a source and a second sequence of any type.
internal static partial class QueryPlanner
{
    private static bool TryRewriteSequenceEqualTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        if (steps.Count != 1 || steps[0].Method.Name != "SequenceEqual") return false;
        var step = steps[0];
        if (step.Args.Count is < 1 or > 2 || step.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0) || step.Parameters.Length != step.Args.Count || step.Method.TypeArguments.Length != 1) return false;
        if (step.Args.Count == 2 && !IsEqualityComparer(step.Parameters[1].Type)) return false;
        var elementType = step.Method.TypeArguments[0];
        if (!PlainType(elementType)) return false;
        // The operands are evaluated where the call evaluates them, in order; a LINQ call inside one is rewritten on its own, so the operands are left to that.
        if (step.Args.Any(a => a.Expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(n => IsFrameworkLinq(model.GetSymbolInfo(n).Symbol))) || cursor.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(n => IsFrameworkLinq(model.GetSymbolInfo(n).Symbol))) return false;
        var element = elementType.ToDisplayString(TypeFormat);
        var sequence = $"global::System.Collections.Generic.IEnumerable<{element}>";
        var parameters = $"{sequence} __first, {sequence} __second" + (step.Args.Count == 2 ? $", global::System.Collections.Generic.IEqualityComparer<{element}> __comparer" : string.Empty);
        var comparer = step.Args.Count == 2 ? "__comparer" : $"(global::System.Collections.Generic.IEqualityComparer<{element}>)null!";
        var arguments = $"{SourceText(cursor)}, {step.Args[0].Expression}" + (step.Args.Count == 2 ? $", {step.Args[1].Expression}" : string.Empty);
        helper = $@"internal static bool Query{id}({parameters})
{{
global::System.ArgumentNullException.ThrowIfNull(__first, ""first"");
global::System.ArgumentNullException.ThrowIfNull(__second, ""second"");
var __cmp = {comparer};
if (__first is global::System.Collections.Generic.ICollection<{element}> __firstCol && __second is global::System.Collections.Generic.ICollection<{element}> __secondCol)
{{
if (__firstCol.Count != __secondCol.Count) return false;
if (__firstCol is global::System.Collections.Generic.IList<{element}> __firstList && __secondCol is global::System.Collections.Generic.IList<{element}> __secondList)
{{
__cmp ??= global::System.Collections.Generic.EqualityComparer<{element}>.Default;
int __count = __firstCol.Count;
for (int __i = 0; __i < __count; __i++)
{{
if (!__cmp.Equals(__firstList[__i], __secondList[__i])) return false;
}}
return true;
}}
}}
using global::System.Collections.Generic.IEnumerator<{element}> __e1 = __first.GetEnumerator();
using global::System.Collections.Generic.IEnumerator<{element}> __e2 = __second.GetEnumerator();
__cmp ??= global::System.Collections.Generic.EqualityComparer<{element}>.Default;
while (__e1.MoveNext())
{{
if (!(__e2.MoveNext() && __cmp.Equals(__e1.Current, __e2.Current))) return false;
}}
return !__e2.MoveNext();
}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({arguments})");
        reason = "SequenceEqual of two sequences answered by the tests of SequenceEqual.cs on their run-time types (counts of two collections, the elements of two lists by index, otherwise the two enumerators)";
        return true;
    }
}
