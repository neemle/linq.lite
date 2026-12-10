// Part of the statement language of docs/design-stage-composition.md, 3.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// Allocates the handles of a program (parameters, locals, levels, edges), refuses a second declaration of a local, collects the slots and support kinds and builds the program. The names a handle gets are the emitter's business.
/// </summary>
public sealed class ProgramBuilder
{
    private readonly List<Parameter> parameters = [];
    private readonly List<SlotDecl> slots = [];
    private readonly List<SupportKind> requires = [];
    private readonly HashSet<int> declared = [];
    private int locals, levels, edges;

    public Parameter AddParameter(string hint, TypeRef type, bool exact = false)
    {
        var parameter = new Parameter(parameters.Count, hint, type, exact);
        parameters.Add(parameter);
        return parameter;
    }

    public LocalVar NewLocal(string hint, TypeRef type) => new(locals++, hint, type);

    public Declare DeclareLocal(LocalVar local, Expr? initializer)
    {
        if (!declared.Add(local.Id)) throw new InvalidOperationException($"the local {local.Hint}#{local.Id} is declared twice");
        return new Declare(local, initializer);
    }

    public LevelId NewLevel() => new(levels++);

    public Edge NewEdge(EdgeKind kind, LevelId? level = null) => new(edges++, kind, level);

    public SlotDecl AddSlot(SlotId id, TypeRef delegateType, CodeFragment? inline)
    {
        if (slots.Any(s => s.Id == id)) throw new InvalidOperationException($"the slot {id.Value} is declared twice");
        var slot = new SlotDecl(id, delegateType, inline);
        slots.Add(slot);
        return slot;
    }

    public void Require(SupportKind kind)
    {
        if (!requires.Contains(kind)) requires.Add(kind);
    }

    public Program Build(
        TypeRef returns,
        IEnumerable<Stmt> checks,
        IEnumerable<Stmt> body,
        IEnumerable<TypeParameterDecl>? typeParameters = null,
        IEnumerable<ProgramStage>? stages = null) =>
        new([.. parameters], [.. slots], [.. checks], [.. body], returns, [.. requires], [.. typeParameters ?? []])
        {
            Stages = [.. stages ?? []],
        };
}
