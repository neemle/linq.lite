using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// What the composition root tells the plan reader. <see cref="InlineLambdas"/> is the lambda policy (2.4): false is the retry after a trial compilation of an inlined helper failed, every lambda is then passed as a delegate (the plan is read again, nothing
/// in Core keeps state). <see cref="OverriddenText"/> is the text of a node that the old planner has already rewritten as a nested terminal (2.6), null for every other node; it goes away with the old planner.
/// </summary>
public sealed record ReadOptions(bool InlineLambdas = true, Func<ExpressionSyntax, string?>? OverriddenText = null)
{
    public static ReadOptions Default { get; } = new();
}
