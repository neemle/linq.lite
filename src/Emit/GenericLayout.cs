using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal static class GenericLayout
{
    private const string Int = "int";

    public static ChainShape Of(ChainPlan plan)
    {
        ChainPlan[] parts = [.. ChainParts.Of(plan)];
        ChainShape? upstream = null;
        foreach (var part in parts[..^1])
        {
            upstream = Laid(part, upstream, true);
        }

        return Laid(parts[^1], upstream, false);
    }

    private static ChainShape Laid(ChainPlan plan, ChainShape? upstream, bool pulled)
    {
        var signatures = new List<string> { Parameter(0) };
        var stages = new List<Stage>();
        var selects = 0;
        var lastSelect = plan.Stages.Select((stage, index) => (stage, index))
            .LastOrDefault(pair => OperatorTraits.Maps(pair.stage.Operator), (null!, -1)).index;
        foreach (var (stage, index) in plan.Stages.Select((stage, index) => (stage, index)))
        {
            var input = signatures[^1];
            var isSelect = OperatorTraits.Maps(stage.Operator);
            var output = isSelect ? Parameter(++selects) : input;
            var counted = TerminalForms.OverInt(plan.Terminal.Kind) && lastSelect >= 0 && index >= lastSelect;
            var element = counted ? Int : output;
            signatures.Add(output);
            var argument = Argument(stage, isSelect || !counted ? input : Int, element);
            stages.Add(stage with { ArgumentType = argument, ResultElementType = element });
        }

        var positional = plan with
        {
            ElementType = Parameter(0),
            Stages = [.. stages],
            Terminal = Positional(plan.Terminal, signatures[^1]),
            TypeParameters = [.. signatures.Distinct().Select(name => new TypeParameter(name))],
        };
        var first = stages.FindIndex(stage => OperatorTraits.Maps(stage.Operator));
        return first < 0
            ? WhereOnly(positional, signatures)
            : Selected(new PartSpec(positional, signatures, first, upstream, pulled), plan);
    }

    public static bool ThroughInterface(ChainPlan plan) =>
        plan.TypeParameters.Length > 0 && plan.Stages.Any(stage => OperatorTraits.Maps(stage.Operator));

    // A part that is pulled through MoveNext, or an accumulator of the caller's types, is stepped.
    public static bool Steps(ChainPlan plan) => ThroughInterface(plan)
        && (ChainParts.Of(plan).Skip(1).Any()
            || (FormSignatures.Of(TerminalForms.Argument(plan.Terminal.Kind)).TypeParameters.Count > 0
                && !AccumulatorTypes.AreClosed(plan)));

    private static string Argument(Stage stage, string input, string output) => stage.ArgumentKind switch
    {
        ArgumentKind.Count or ArgumentKind.Range => stage.ArgumentType,
        ArgumentKind.Item => input,
        ArgumentKind.Sequence => FormSignatures.Sequence(stage.OperandRoot!.Value, input),
        _ => FormSignatures.Link(stage.Operator, input, OperatorTraits.Maps(stage.Operator) ? output : "bool"),
    };

    private static Terminal Positional(Terminal terminal, string last) => terminal with
    {
        ResultType = TerminalForms.ResultType(terminal.Kind, last),
        Arguments = Arguments(terminal, last, FormSignatures.Accumulated, FormSignatures.Selected),
        SourceElement = terminal.SourceElement is null ? null : last,
    };

    private static EquatableArray<TerminalArgument> Arguments(
        Terminal terminal,
        string last,
        string accumulated,
        string selected) => EquatableArray.From(terminal.Arguments.Zip(
            FormSignatures.Of(TerminalForms.Argument(terminal.Kind)).Arguments,
            (argument, row) => argument with { TypeText = row.Type(last, accumulated, selected) }));

    private static Terminal Closed(Terminal positional, Terminal bound, string last) => positional with
    {
        ResultType = TerminalForms.Result(bound.Kind) == ResultForm.Selected
            ? bound.Arguments[0].TypeText
            : bound.ResultType,
        Arguments = Arguments(positional, last, bound.Arguments[0].TypeText, bound.ResultType),
    };

    private static ChainShape WhereOnly(ChainPlan plan, List<string> signatures) => ObjectLayout.Of(
        plan,
        new ObjectSpec("Carrier", [Parameter(0)], signatures, false, plan.Stages.Length, [Parameter(0)]));

    private static ChainShape Selected(PartSpec part, ChainPlan bound)
    {
        var (plan, signatures, first) = (part.Plan, part.Signatures, part.First);
        var plain = FormSignatures.Of(TerminalForms.Argument(bound.Terminal.Kind)).TypeParameters.Count == 0;
        var stepped = !plain && SteppedForm.Chosen(true, !part.Pulled && AccumulatorTypes.AreClosed(bound));
        if (first > 0)
        {
            var before = new ObjectSpec("Prefix", [Parameter(0)], signatures, true, first, [Parameter(0)], stepped);
            part = part with { Prefix = ObjectLayout.Of(plan, before) };
        }

        if (plain || stepped)
        {
            return Carried(part, plain ? null : plan.Terminal, stepped);
        }

        var closed = plan with { Terminal = Closed(plan.Terminal, bound.Terminal, signatures[^1]) };
        return Carried(part with { Plan = closed }, plan.Terminal, false);
    }

    private static ChainShape Carried(PartSpec part, Terminal? declared, bool stepped)
    {
        var (plan, first) = (part.Plan, part.First);
        int[] held =
        [
            .. Enumerable.Range(first, plan.Stages.Length - first)
                .Where(stage => !PartitionGroup.Partitions(plan.Stages[stage])),
        ];
        var carriers = new List<ChainShape>();
        for (var level = held.Length; level >= 1; level--)
        {
            var stage = held[level - 1];
            var isSelect = OperatorTraits.Maps(plan.Stages[stage].Operator);
            var selects = plan.Stages.Take(stage + 1).Count(item => OperatorTraits.Maps(item.Operator));
            var last = level == held.Length;
            carriers.Insert(0, new ChainShape(plan, part.Upstream)
            {
                ClassName = isSelect ? "Carrier" : "Held" + stage,
                Parameters = [.. Enumerable.Range(0, selects + 1).Select(Parameter)],
                Implemented = [Parameter(selects)],
                Signatures = part.Signatures,
                Prefix = part.Prefix,
                Pulled = part.Pulled,
                ThroughInterface = last,
                Declared = declared,
                Stepped = stepped,
                PerSite = true,
                Level = level,
                LevelStage = stage,
                Kind = isSelect ? LevelKind.Select : LevelKind.Held,
                FirstSelect = first,
                Steps = plan.Stages.Length - first > 1,
                FirstStage = level == 1 ? 0 : stage,
                Next = carriers.FirstOrDefault(),
                StageCount = last ? -1 : held[level],
                Carriers = carriers,
            });
        }

        return carriers[^1];
    }

    private static string Parameter(int index) => "T" + index;
}
