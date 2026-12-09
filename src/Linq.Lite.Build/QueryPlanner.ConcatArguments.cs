using Microsoft.CodeAnalysis;
using Neemle.LinqLite.Roslyn;

internal static partial class QueryPlanner
{
    private static bool ConcatLaterArgumentsMove(List<Step> steps, SemanticModel model)
    {
        var at = steps.FindIndex(step => step.Method.Name == "Concat");
        return at < 0
            || steps.Skip(at + 1).SelectMany(step => step.Args).All(a => ConcatOperands.Moves(a.Expression, model));
    }
}
