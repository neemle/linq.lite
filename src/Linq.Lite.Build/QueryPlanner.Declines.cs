using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Roslyn;

internal static partial class QueryPlanner
{
    private static bool ConcatLaterArgumentsMove(List<Step> steps, SemanticModel model)
    {
        var at = steps.FindIndex(step => step.Method.Name == "Concat");
        return at < 0
            || steps.Skip(at + 1).SelectMany(step => step.Args).All(a => ConcatOperands.Moves(a.Expression, model));
    }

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
