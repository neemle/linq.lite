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
            stages.Add(stage with { ArgumentType = argument, ResultElementType = element, Consumed = null });
        }

        var positional = plan with
        {
            ElementType = Parameter(0),
            Stages = [.. stages],
            Terminal = Positional(plan.Terminal, signatures[^1]),
            TypeParameters = [.. signatures.Distinct().Select(name => new TypeParameter(name))],
        };
        var first = stages.FindIndex(stage => OperatorTraits.Maps(stage.Operator));
        return Formed(plan, new PartSpec(positional, signatures, first, upstream, pulled));
    }

    private static ChainShape Formed(ChainPlan plan, PartSpec part)
    {
        if (part.First < 0)
        {
            return WhereOnly(part.Plan, part.Signatures);
        }

        return part.Upstream is null && !part.Pulled && NamesTheCarrier(plan)
            ? Named(plan, part)
            : Selected(part, plan);
    }

    private static bool Carries(ChainPlan plan) => plan.TypeParameters.Any(parameter => parameter.Carried);

    private static bool NamesTheCarrier(ChainPlan plan) => Carries(plan)
        && !ChainParts.Of(plan).Skip(1).Any()
        && Elements(plan)
            .All(text => text == plan.Stages[^1].ResultElementType || AccumulatorTypes.IsClosed(plan, text));

    private static IEnumerable<string> Elements(ChainPlan plan) =>
        plan.Stages.Select(stage => stage.ResultElementType).Prepend(plan.ElementType);

    private static ChainShape Named(ChainPlan plan, PartSpec part)
    {
        var last = TerminalForms.OverInt(plan.Terminal.Kind) ? Int : part.Signatures[^1];
        var spelled = Spelled(plan, last);
        return Carried(Prefixed(part, false), SelectForm.Named).NamedAtTheTerminal(
            spelled,
            [
                spelled.ElementType,
                .. spelled.Stages.Where(stage => OperatorTraits.Maps(stage.Operator))
                    .Select(stage => stage.ResultElementType),
            ]);
    }

    private static ChainPlan Spelled(ChainPlan plan, string last)
    {
        string Text(string type) => type == plan.Stages[^1].ResultElementType ? last : type;
        var stages = new List<Stage>();
        var input = Text(plan.ElementType);
        foreach (var stage in plan.Stages)
        {
            var output = Text(stage.ResultElementType);
            stages.Add(stage with { ArgumentType = Argument(stage, input, output), ResultElementType = output });
            input = output;
        }

        return plan with
        {
            ElementType = Text(plan.ElementType),
            Stages = [.. stages],
            Terminal = Positional(plan.Terminal, last),
        };
    }

    // A part that is pulled through MoveNext, or a walk whose steps the interceptor folds, is stepped.
    public static bool Steps(ChainPlan plan) => plan.TypeParameters.Length > 0
        && plan.Stages.Any(stage => OperatorTraits.Maps(stage.Operator))
        && !NamesTheCarrier(plan)
        && (ChainParts.Of(plan).Skip(1).Any() || SteppedForm.Chosen(true, plan));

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
        ResultType = bound.ResultType,
        Arguments = Arguments(positional, last, bound.Arguments[0].TypeText, bound.ResultType),
    };

    private static ChainShape WhereOnly(ChainPlan plan, IReadOnlyList<string> signatures) => ObjectLayout.Of(
        plan,
        new ObjectSpec("Carrier", [Parameter(0)], signatures, false, plan.Stages.Length, [Parameter(0)]));

    private static ChainShape Selected(PartSpec part, ChainPlan bound)
    {
        var plan = part.Plan;
        var stepped = part.Pulled || SteppedForm.Chosen(true, bound);
        part = Prefixed(part, stepped);
        if (stepped)
        {
            return Carried(part, SelectForm.ByElement(plan.Terminal));
        }

        if (FormSignatures.Of(TerminalForms.Argument(bound.Terminal.Kind)).TypeParameters.Count == 0)
        {
            return Carried(part, SelectForm.Fused(null));
        }

        var closed = plan with { Terminal = Closed(plan.Terminal, bound.Terminal, part.Signatures[^1]) };
        return Carried(part with { Plan = closed }, SelectForm.Fused(plan.Terminal));
    }

    private static PartSpec Prefixed(PartSpec part, bool stepped)
    {
        if (part.First == 0)
        {
            return part;
        }

        var before = new ObjectSpec(
            "Prefix", [Parameter(0)], part.Signatures, true, part.First, [Parameter(0)], stepped);
        return part with { Prefix = ObjectLayout.Of(part.Plan, before) };
    }

    private static ChainShape Carried(PartSpec part, SelectForm form)
    {
        var (plan, first) = (part.Plan, part.First);
        int[] held =
        [
            .. Enumerable.Range(first, plan.Stages.Length - first)
                .Where(stage => !PartitionGroup.Partitions(plan.Stages[stage])),
        ];
        var carriers = new ChainShape[held.Length];
        var fold = new PlanFold(plan, part.Upstream is not null);
        ChainShape? next = null;
        for (var level = held.Length; level >= 1; level--)
        {
            var stage = held[level - 1];
            var isSelect = OperatorTraits.Maps(plan.Stages[stage].Operator);
            var selects = plan.Stages.Take(stage + 1).Count(item => OperatorTraits.Maps(item.Operator));
            var last = level == held.Length;
            next = new ChainShape(plan, fold, part.Upstream)
            {
                ClassName = isSelect ? "Carrier" : "Held" + stage,
                Parameters = [.. Enumerable.Range(0, selects + 1).Select(Parameter)],
                Implemented = [Parameter(selects)],
                Signatures = part.Signatures,
                Prefix = part.Prefix,
                Pulled = part.Pulled,
                ThroughInterface = last && form.ThroughInterface,
                Declared = form.Declared,
                Stepped = form.Stepped,
                PerSite = true,
                Level = level,
                LevelStage = stage,
                Kind = isSelect ? LevelKind.Select : LevelKind.Held,
                FirstSelect = first,
                Steps = plan.Stages.Length - first > 1,
                FirstStage = level == 1 ? 0 : stage,
                Next = next,
                StageCount = last ? -1 : held[level],
                Carriers = carriers,
            };
            carriers[level - 1] = next;
        }

        return carriers[^1];
    }

    private static string Parameter(int index) => "T" + index;
}
