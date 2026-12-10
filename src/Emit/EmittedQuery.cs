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
    public ImmutableArray<EmittedStage> Stages { get; init; } = [];

    public bool Fluent { get; init; }

    public string StagedCall(string callee, IReadOnlyList<string> passed, int parameters)
    {
        var delegates = passed.Skip(parameters).ToList();
        string? state = null;
        var (from, taken) = (0, 0);
        foreach (var stage in Stages)
        {
            var operands = passed.Skip(from).Take(stage.Parameters - from);
            var added = operands.Concat(delegates.Skip(taken).Take(stage.Delegates - taken));
            state = Call(state, stage.Callee, added);
            (from, taken) = (stage.Parameters, stage.Delegates);
        }
        return Call(state, callee, passed.Skip(from).Take(parameters - from).Concat(delegates.Skip(taken)));
    }

    private string Call(string? state, string callee, IEnumerable<string> added) => state == null
        ? $"{callee}({string.Join(", ", added)})"
        : Fluent
            ? $"{state}.{callee[(callee.LastIndexOf('.') + 1)..]}({string.Join(", ", added)})"
            : $"{callee}({string.Join(", ", new[] { state }.Concat(added))})";

    /// <summary>True when the emitter produced code (no diagnostic).</summary>
    public bool Succeeded => Diagnostics.IsDefaultOrEmpty;
}
