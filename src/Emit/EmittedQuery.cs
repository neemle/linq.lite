using System.Collections.Immutable;
using System.Text;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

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

    public ImmutableArray<ChainStep> Chain { get; init; } = [];

    public string StagedCall(string callee, IReadOnlyList<string> passed, int parameters)
    {
        if (!Chain.IsDefaultOrEmpty) return Chained(callee, passed);
        var delegates = passed.Skip(parameters).ToList();
        string? state = null;
        var (from, taken) = (0, 0);
        foreach (var stage in Stages)
        {
            var operands = passed.Skip(from).Take(stage.Parameters - from);
            var added = operands.Concat(delegates.Skip(taken).Take(stage.Delegates - taken));
            state = $"{stage.Callee}({string.Join(", ", (state == null ? [] : new[] { state }).Concat(added))})";
            (from, taken) = (stage.Parameters, stage.Delegates);
        }
        var rest = passed.Skip(from).Take(parameters - from).Concat(delegates.Skip(taken));
        return $"{callee}({string.Join(", ", (state == null ? [] : new[] { state }).Concat(rest))})";
    }

    private string Chained(string callee, IReadOnlyList<string> passed)
    {
        var text = new StringBuilder(callee).Append('(').Append(RuntimeNames.StageValuesType)
            .Append(".Create()");
        foreach (var step in Chain.Where(step => !step.Direct))
        {
            if (step.Check == null)
                text.Append(step.Element == null ? ".Put<" + step.Type : ".PutArray<" + step.Element).Append(">(")
                    .Append(step.Index).Append(", ").Append(passed[step.Index]).Append(')');
            else text.Append(".NotNull(").Append(step.Index).Append(", \"").Append(step.Check).Append("\")");
        }
        foreach (var step in Chain.Where(step => step.Direct)) text.Append(", ").Append(passed[step.Index]);
        return text.Append(')').ToString();
    }

    /// <summary>True when the emitter produced code (no diagnostic).</summary>
    public bool Succeeded => Diagnostics.IsDefaultOrEmpty;
}
