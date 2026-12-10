using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private const string Inline = "global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining";

    private sealed record Cut(int Parameters, int Delegates, int Checks);

    internal static string StageName(string methodName, int index) => methodName + "Stage" + (index + 1);

    internal IReadOnlyList<(int Parameters, int Delegates)> StageCuts() =>
        [.. Cuts().Select(cut => (cut.Parameters, cut.Delegates))];

    private const int ParameterLimit = 5;

    private List<Cut>? cached;

    private List<Cut> Cuts() => cached ??= Computed();

    private List<Cut> Computed()
    {
        var cuts = new List<Cut>();
        if (program.Stages.IsEmpty) return cuts;
        var from = new Cut(0, 0, 0);
        var targets = program.Stages
            .Select(stage => new Cut(stage.Parameters, DelegatesChecked(stage.Checks), stage.Checks))
            .Append(new Cut(program.Parameters.Length, DelegateSlots().Count, program.Checks.Length));
        foreach (var target in targets)
        {
            from = Split(cuts, from, target);
            if (target.Parameters < program.Parameters.Length || target.Checks < program.Checks.Length) cuts.Add(from);
        }
        return cuts;
    }

    private Cut Split(List<Cut> cuts, Cut from, Cut to)
    {
        while (true)
        {
            var room = ParameterLimit - (cuts.Count == 0 ? 0 : 1);
            var (parameters, delegates) = (to.Parameters - from.Parameters, to.Delegates - from.Delegates);
            if (parameters + delegates <= room) return to;
            from = parameters > 0
                ? new Cut(from.Parameters + Math.Min(parameters, room), from.Delegates, from.Checks)
                : CheckedThrough(from, from.Delegates + Math.Min(delegates, room));
            cuts.Add(from);
        }
    }

    private Cut CheckedThrough(Cut from, int delegates)
    {
        var checks = from.Checks;
        while (DelegatesChecked(checks) < delegates) checks++;
        return new Cut(from.Parameters, delegates, checks);
    }

    private IReadOnlyList<CsMethod> Methods(string methodName)
    {
        if (program.Stages.IsEmpty) return [Method(methodName)];
        Prepare();
        var state = names.New("state");
        var methods = new List<CsMethod>();
        var from = new Cut(0, 0, 0);
        foreach (var (to, index) in Cuts().Select((cut, index) => (cut, index)))
        {
            methods.Add(Stage(StageName(methodName, index), state, from, to));
            from = to;
        }
        var rest = Parameters(from.Parameters, program.Parameters.Length)
            .Concat(Delegates(from.Delegates, int.MaxValue));
        var parameters = StateParameter(state, from).Concat(rest).ToArray();
        var body = MethodStatements(from.Checks, Restored(state, from));
        methods.Add(Build(methodName, Type(program.Returns), parameters, body.ToArray()));
        return methods;
    }

    private CsMethod Stage(string name, string state, Cut from, Cut to)
    {
        if (Bagged) return BagStage(name, state, from, to);
        var added = Parameters(from.Parameters, to.Parameters).Concat(Delegates(from.Delegates, to.Delegates));
        var body = new List<CsStatement>();
        if (from.Parameters > 0) body.Add(Deconstruct(state, from));
        foreach (var check in program.Checks.Skip(from.Checks).Take(to.Checks - from.Checks)) Lower(check, body);
        body.Add(Cs.Return(Cs.RawExpression(Tuple(Names(to)))));
        var parameters = StateParameter(state, from).Concat(added).ToArray();
        var stage = Build(name, Cs.RawType(StateType(to)), parameters, body.ToArray());
        return stage with { Attributes = new[] { Inlining() } };
    }

    private static CsAttribute Inlining() => Cs.Attribute(
        Cs.RawType("global::System.Runtime.CompilerServices.MethodImpl"),
        Cs.Arg(Cs.RawExpression(Inline), null));

    private List<SlotDecl> DelegateSlots() => [.. program.Slots.Where(IsDelegate)];

    private int DelegatesChecked(int checks) => DelegateSlots().Count(slot => program.Checks.Take(checks)
        .Any(check => check is NullCheck { Value: SlotRef reference } && reference.Slot == slot.Id));

    private IEnumerable<CsParameter> StateParameter(string state, Cut cut) => cut.Parameters == 0 ? [] :
        [new CsParameter(Cs.RawType(Bagged ? BagType : StateType(cut)), state) { Modifier = Bagged ? "this" : null }];

    private IEnumerable<CsParameter> Parameters(int from, int to) => program.Parameters.Skip(from).Take(to - from)
        .Select(p => new CsParameter(Type(p.Type), parameterNames[p.Id]));

    private IEnumerable<CsParameter> Delegates(int from, int to) => DelegateSlots().Skip(from).Take(to - from)
        .Select(slot => new CsParameter(Type(slot.DelegateType), slotNames[slot.Id.Value]));

    private string[] Names(Cut cut) => [.. program.Parameters.Take(cut.Parameters).Select(p => parameterNames[p.Id]),
        .. DelegateSlots().Take(cut.Delegates).Select(slot => slotNames[slot.Id.Value])];

    private static string Tuple(string[] parts) => parts.Length == 1 ? parts[0] : "(" + string.Join(", ", parts) + ")";

    private string StateType(Cut cut) => Tuple([.. program.Parameters.Take(cut.Parameters).Select(p => p.Type.Display),
        .. DelegateSlots().Take(cut.Delegates).Select(slot => slot.DelegateType.Display)]);

    private CsStatement Deconstruct(string state, Cut cut) => Cs.RawStatement($"var {Tuple(Names(cut))} = {state};");

    private IEnumerable<CsStatement> Restored(string state, Cut cut) =>
        Bagged ? BagReads(state, cut, null) : [Deconstruct(state, cut)];
}
