using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal static class GenericLayout
{
    private const string Int = "int";

    public static ChainShape Of(ChainPlan plan)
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
            var counted = TerminalForms.OverNumber(plan.Terminal.Kind) && lastSelect >= 0 && index >= lastSelect;
            var element = counted ? Number(plan) : output;
            signatures.Add(output);
            var argument = Argument(stage, isSelect || !counted ? input : Number(plan), element);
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
        return first < 0 ? WhereOnly(positional, signatures)
            : NamesTheCarrier(plan) ? Named(plan, positional, signatures, first)
            : Selected(positional, plan.Terminal, signatures, first, SteppedForm.Chosen(true, plan));
    }

    private static string Number(ChainPlan plan) =>
        TerminalForms.OverInt(plan.Terminal.Kind) ? Int : plan.Stages[^1].ResultElementType;

    public static bool ThroughInterface(ChainPlan plan) =>
        plan.TypeParameters.Length > 0
        && plan.Stages.Any(stage => OperatorTraits.Maps(stage.Operator))
        && !NamesTheCarrier(plan);

    // An accumulator or a result never reaches the carrier, so one that is carried hides nothing.
    public static bool HidesACarriedType(ChainPlan plan) => ThroughInterface(plan)
        && Elements(plan).SelectMany(TypeText.Names)
            .Any(name => plan.TypeParameters.Any(parameter => parameter.Carried && parameter.Name == name));

    private static bool Carries(ChainPlan plan) => plan.TypeParameters.Any(parameter => parameter.Carried);

    private static bool NamesTheCarrier(ChainPlan plan) => Carries(plan)
        && Elements(plan)
            .All(text => text == plan.Stages[^1].ResultElementType || AccumulatorTypes.IsClosed(plan, text));

    private static IEnumerable<string> Elements(ChainPlan plan) =>
        plan.Stages.Select(stage => stage.ResultElementType).Prepend(plan.ElementType);

    private static ChainShape Named(ChainPlan plan, ChainPlan positional, List<string> signatures, int first)
    {
        var prefix = Prefixed(positional, signatures, first);
        var last = TerminalForms.OverNumber(plan.Terminal.Kind) ? Number(plan) : signatures[^1];
        var spelled = Spelled(plan, last);
        return Carried(positional, SelectForm.Named, signatures, prefix, first).NamedAtTheTerminal(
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

    private static string Argument(Stage stage, string input, string output) => stage.ArgumentKind switch
    {
        ArgumentKind.Count => stage.ArgumentType,
        ArgumentKind.Item => input,
        ArgumentKind.Sequence => FormSignatures.Sequence(stage.OperandRoot!.Value, input),
        _ => FormSignatures.Link(stage.Operator, input, OperatorTraits.Maps(stage.Operator) ? output : "bool"),
    };

    private static Terminal Positional(Terminal terminal, string last) => terminal with
    {
        ResultType = TerminalForms.Result(terminal.Kind) == ResultForm.Declared ? terminal.ResultType
            : TerminalForms.Fallback(terminal) is null ? TerminalForms.ResultType(terminal.Kind, last)
            : last,
        Arguments = Arguments(terminal, last, Open(terminal), FormSignatures.Selected),
        SourceElement = terminal.SourceElement is null ? null : last,
    };

    private static EquatableArray<TerminalArgument> Arguments(
        Terminal terminal,
        string last,
        string accumulated,
        string selected) => TerminalForms.CountsFromEnd(terminal) ? terminal.Arguments : EquatableArray.From(terminal
            .Arguments.Zip(
                FormSignatures.Of(TerminalForms.Argument(terminal.Kind)).Arguments,
                (argument, row) => argument with { TypeText = row.Type(last, accumulated, selected) })
            .Concat(TerminalForms.Trailing(terminal) is { } given
                ? [given with { TypeText = TerminalForms.TrailingType(terminal.Kind, last, accumulated) }]
                : []));

    private static string Open(Terminal terminal) =>
        TerminalForms.Argument(terminal.Kind) == TerminalArgumentForm.Selector
            ? Reductions.Accumulated(terminal)
            : FormSignatures.Accumulated;

    private static Terminal Closed(Terminal positional, Terminal bound, string last) => positional with
    {
        ResultType = TerminalForms.Result(bound.Kind) switch
        {
            ResultForm.Selected => bound.Arguments[0].TypeText,
            ResultForm.ElementOrDefault => positional.ResultType,
            _ => bound.ResultType,
        },
        Arguments = Arguments(positional, last, Reductions.Accumulated(bound), bound.ResultType),
    };

    private static ChainShape WhereOnly(ChainPlan plan, List<string> signatures) => ObjectLayout.Of(
        plan,
        new ObjectSpec("Carrier", [Parameter(0)], signatures, false, plan.Stages.Length, [Parameter(0)]));

    private static ChainShape Selected(
        ChainPlan plan,
        Terminal bound,
        List<string> signatures,
        int first,
        bool stepped)
    {
        var prefix = Prefixed(plan, signatures, first);
        if (stepped)
        {
            return Carried(plan, SelectForm.ByElement(plan.Terminal), signatures, prefix, first);
        }

        if (FormSignatures.Of(TerminalForms.Argument(bound.Kind)).TypeParameters.Count == 0)
        {
            return Carried(plan, SelectForm.Fused(null), signatures, prefix, first);
        }

        var closed = plan with { Terminal = Closed(plan.Terminal, bound, signatures[^1]) };
        return Carried(closed, SelectForm.Fused(plan.Terminal), signatures, prefix, first);
    }

    private static ChainShape? Prefixed(ChainPlan plan, List<string> signatures, int first) => first > 0
        ? ObjectLayout.Of(plan, new ObjectSpec("Prefix", [Parameter(0)], signatures, true, first, [Parameter(0)]))
        : null;

    private static ChainShape Carried(
        ChainPlan plan,
        SelectForm form,
        List<string> signatures,
        ChainShape? prefix,
        int first)
    {
        var count = plan.Stages.Length - first;
        var carriers = new List<ChainShape>();
        for (var level = count; level >= 1; level--)
        {
            var stage = first + level - 1;
            var isSelect = OperatorTraits.Maps(plan.Stages[stage].Operator);
            var selects = plan.Stages.Take(stage + 1).Count(item => OperatorTraits.Maps(item.Operator));
            var last = level == count;
            carriers.Insert(0, new ChainShape(plan)
            {
                ClassName = isSelect ? "Carrier" : "Held" + stage,
                Parameters = [.. Enumerable.Range(0, selects + 1).Select(Parameter)],
                Implemented = [Parameter(selects)],
                Signatures = signatures,
                Prefix = prefix,
                ThroughInterface = last && form.ThroughInterface,
                Declared = form.Declared,
                Stepped = form.Stepped,
                PerSite = true,
                Level = level,
                LevelStage = stage,
                Kind = isSelect ? LevelKind.Select : LevelKind.Held,
                FirstSelect = first,
                Steps = count > 1,
                FirstStage = level == 1 ? 0 : stage,
                Next = carriers.FirstOrDefault(),
                StageCount = last ? -1 : stage + 1,
                Carriers = carriers,
            });
        }

        return carriers[^1];
    }

    private static string Parameter(int index) => "T" + index;
}
