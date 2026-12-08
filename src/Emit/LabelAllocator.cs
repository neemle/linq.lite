using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

/// <summary>
/// Derives every jump of a program from the nesting of its loops (docs/design-stage-composition.md, 8.4). Next goes to the end of the level's body, Stop to the statement after the level's loop, Done to the statement after the
/// top-level statement that holds the edge. An edge that targets the innermost loop is a <c>continue</c> or a <c>break</c> and needs no label; any other edge is a <c>goto</c>, and a label exists only where such a goto exists.
/// </summary>
public sealed class LabelAllocator
{
    private readonly NameAllocator names;
    private readonly string prefix;
    private readonly Dictionary<int, Jump> jumps = [];
    private readonly Dictionary<int, string> nextLabels = [];
    private readonly Dictionary<int, string> stopLabels = [];
    private readonly List<LevelId> open = [];
    private int topLevel = -1;
    private int doneAfter = -1;

    public LabelAllocator(NameAllocator names, string prefix)
    {
        this.names = names;
        this.prefix = prefix;
    }

    public string? DoneLabel { get; private set; }

    /// <summary>Index in the program body after which the done label is placed, or -1.</summary>
    public int DoneAfter => doneAfter;

    public Jump JumpFor(Edge edge) => jumps.TryGetValue(edge.Id, out var jump) ? jump : throw new InvalidOperationException($"edge {edge.Id} is not part of the analysed program");

    public string? NextLabelOf(LevelId level) => nextLabels.GetValueOrDefault(level.Value);

    public string? StopLabelOf(LevelId level) => stopLabels.GetValueOrDefault(level.Value);

    public void Analyse(Program program)
    {
        for (topLevel = 0; topLevel < program.Body.Length; topLevel++) Walk(program.Body[topLevel]);
    }

    private void Walk(Stmt statement)
    {
        switch (statement)
        {
            case Edge edge:
                jumps[edge.Id] = Resolve(edge);
                break;
            case If branch:
                foreach (var inner in branch.Then.Concat(branch.Else)) Walk(inner);
                break;
            case EnumerateLoop loop:
                WalkLoop(loop.Level, loop.Body);
                break;
            case WhileLoop loop:
                WalkLoop(loop.Level, loop.Body);
                break;
            case TryFinally guarded:
                foreach (var inner in guarded.Body.Concat(guarded.Finally)) Walk(inner);
                break;
        }
    }

    private void WalkLoop(LevelId level, IEnumerable<Stmt> body)
    {
        open.Add(level);
        foreach (var inner in body) Walk(inner);
        open.RemoveAt(open.Count - 1);
    }

    private Jump Resolve(Edge edge)
    {
        if (edge.Kind == EdgeKind.Done) return Done();
        var level = edge.Level ?? (open.Count > 0 ? open[^1] : throw new InvalidOperationException($"edge {edge.Id} is outside every loop"));
        if (!open.Contains(level)) throw new InvalidOperationException($"edge {edge.Id} names level {level.Value}, which is not open here");
        var innermost = open[^1] == level;
        if (edge.Kind == EdgeKind.Next) return innermost ? new Jump(JumpKind.Continue, null) : new Jump(JumpKind.Goto, Label(nextLabels, level, "next"));
        return innermost ? new Jump(JumpKind.Break, null) : new Jump(JumpKind.Goto, Label(stopLabels, level, "stop"));
    }

    private Jump Done()
    {
        DoneLabel ??= names.Claim(prefix + "done");
        doneAfter = Math.Max(doneAfter, topLevel);
        return new Jump(JumpKind.Goto, DoneLabel);
    }

    private string Label(Dictionary<int, string> map, LevelId level, string kind)
    {
        if (!map.TryGetValue(level.Value, out var label)) map[level.Value] = label = names.Claim(prefix + kind + level.Value);
        return label;
    }
}
