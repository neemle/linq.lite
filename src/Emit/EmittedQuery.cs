using System.Collections.Immutable;
using Neemle.CSharpComposer.Model;

namespace Neemle.LinqLite.Emit;

/// <summary>
/// The output of the emitter (docs/emitter-api.md). The helper form carries the one method in <see cref="Helpers"/>, an empty <see cref="Body"/> and, as <see cref="Result"/>, the callee the call site invokes; the parameters of the
/// method are the program's parameters in order, then one delegate parameter for each slot that is not inlined, in slot order. <see cref="Requires"/> is the full names of the runtime support types the code uses.
/// </summary>
public sealed record EmittedQuery(
    CsBody Body,
    CsExpression Result,
    ImmutableArray<CsMethod> Helpers,
    ImmutableArray<string> Requires,
    ImmutableArray<LinqLiteDiagnostic> Diagnostics)
{
    /// <summary>The stage methods of a site whose operands are evaluated in place, in call order: a call of the helper is the nest of their calls, each taking the operands of its own parameters and the result of the one before (docs/emitter-api.md, contract 2).</summary>
    public ImmutableArray<EmittedStage> Stages { get; init; } = [];

    /// <summary>True when the emitter produced code (no diagnostic).</summary>
    public bool Succeeded => Diagnostics.IsDefaultOrEmpty;
}
