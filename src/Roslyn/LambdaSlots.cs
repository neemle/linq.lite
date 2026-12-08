using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// The lambda arguments of one helper (docs/design-stage-composition.md, 2.4): for each, the slot of the plan with its types, the predicate fact (3.6) when it is a predicate, and the local function that <see cref="LambdaInliner"/> made of it, or no
/// function when the lambda must stay a delegate (or the policy is delegates only); then the call site passes the lambda itself. The variables an inlined lambda reads become the captures of the plan, in first-use order, shared by all lambdas of the helper.
/// </summary>
internal sealed class LambdaSlots(SemanticModel model, TypeCatalog types, bool inline)
{
    private readonly LambdaInliner inliner = new(model, types.Spell);
    private readonly List<(int Id, string Text)> delegates = [];
    private int next;

    /// <summary>Reads one lambda argument: null with the reason when the argument is not a lambda of the shape the plan models (a method group, a delegate variable, a lambda with the index, an async lambda).</summary>
    internal LambdaSlot? Read(ArgumentSyntax argument, IParameterSymbol parameter, ElementType input, ElementType output, bool predicate, out string? failure) =>
        Read(argument, parameter, input, null, output, predicate, out failure);

    /// <summary>Reads a lambda argument of two parameters (the function of Aggregate): <paramref name="input"/> and <paramref name="second"/> are the types of its parameters.</summary>
    internal LambdaSlot? Read(ArgumentSyntax argument, IParameterSymbol parameter, ElementType input, ElementType? second, ElementType output, bool predicate, out string? failure)
    {
        failure = null;
        var arity = second == null ? 1 : 2;
        if (argument.Expression is not (SimpleLambdaExpressionSyntax or ParenthesizedLambdaExpressionSyntax) || parameter.Type is not INamedTypeSymbol { DelegateInvokeMethod: { } invoke } || invoke.Parameters.Length != arity)
        {
            failure = "the argument is not a lambda of " + (arity == 1 ? "one parameter" : "two parameters");
            return null;
        }
        var lambda = (LambdaExpressionSyntax)argument.Expression;
        var id = new SlotId(next++);
        CodeFragment? fragment = null;
        if (inline && inliner.TryInline(lambda, invoke, "__arg" + id.Value) is { } text) fragment = new TextFragment(text);
        else delegates.Add((id.Value, lambda.ToString()));
        PredicateFact? fact = predicate ? PredicateFacts.Read(lambda, model) : null;
        return new LambdaSlot(id, input, output, fact, fragment, second);
    }

    /// <summary>The variables the inlined lambdas read, as helper parameters and the arguments that pass them.</summary>
    internal ImmutableArray<Capture> Captures() =>
        [.. inliner.CapturedParameters.Select(c => new Capture(c.Parameter[(c.Parameter.LastIndexOf(' ') + 1)..], new ElementType(c.Parameter[..c.Parameter.LastIndexOf(' ')]), c.Argument))];

    /// <summary>The lambdas passed as delegates, in slot order: the call site passes them after the captures, which is where the helper declares its delegate parameters.</summary>
    internal IEnumerable<string> DelegateArguments() => delegates.OrderBy(d => d.Id).Select(d => d.Text);
}
