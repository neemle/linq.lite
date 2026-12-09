using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Roslyn;

internal static partial class QueryPlanner
{
    private static bool ConcatLaterArgumentsMove(List<Step> steps, SemanticModel model) =>
        ConcatOperands.StepsMove([.. steps.Select(ArgumentsOf)], model);

    private static (string Method, IReadOnlyList<ExpressionSyntax> Arguments) ArgumentsOf(Step step) =>
        (step.Method.Name, [.. step.Args.Select(a => a.Expression)]);

    private static bool DeclineConcatArguments(out string reason)
    {
        reason = "an argument after a Concat would run before Concat validates its operands (BCL fallback)";
        return false;
    }

    private static bool NothingToFuse(InvocationExpressionSyntax root, SemanticModel model, ref string reason)
    {
        if (model.GetSymbolInfo(root).Symbol is IMethodSymbol { Name: "AsEnumerable" })
            reason = "AsEnumerable returns its source unchanged: there is nothing to fuse, and the operators "
                + "downstream see the runtime type of that object (BCL fallback)";
        return false;
    }
}
