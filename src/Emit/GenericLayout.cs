using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class GenericLayout
{
    private const string Int = "int";

    public static ChainShape Of(ChainPlan plan)
    {
        var (signatures, positions, stages) = Placed(plan);
        var positional = plan with
        {
            ElementType = Parameter(0),
            Stages = [.. stages],
            Terminal = Positional(plan.Terminal, signatures[^1]),
            TypeParameters = [.. signatures.Distinct().Select(name => new TypeParameter(name))],
        };
        var first = stages.FindIndex(stage => OperatorTraits.Maps(stage.Operator));
        if (first < 0)
        {
            return WhereOnly(positional, signatures);
        }

        var shape = NamesTheCarrier(plan)
            ? Named(plan, positional, signatures, first)
            : Selected(positional, plan.Terminal, signatures, first, SteppedForm.Chosen(true, plan));
        return positions.SequenceEqual(signatures) ? shape : shape.LinkedBy(positions);
    }

    // The parameters the carriers use and those an interceptor names, position by position, and the stages over them.
    private static (List<string> Signatures, List<string> Positions, List<Stage> Stages) Placed(ChainPlan plan)
    {
        var signatures = new List<string> { Parameter(0) };
        var positions = new List<string> { Parameter(0) };
        var named = new Dictionary<CsType, string> { [TypeText.RunTimeType(plan.ElementType)] = Parameter(0) };
        var stages = new List<Stage>();
        var reuses = plan.Stages.Length > Emitter.ShortChain && !NamesTheCarrier(plan);
        var selects = 0;
        var lastSelect = plan.Stages.Select((stage, index) => (stage, index))
            .LastOrDefault(pair => OperatorTraits.Maps(pair.stage.Operator), (null!, -1)).index;
        foreach (var (stage, index) in plan.Stages.Select((stage, index) => (stage, index)))
        {
            var input = signatures[^1];
            var isSelect = OperatorTraits.Maps(stage.Operator);
            positions.Add(isSelect ? Parameter(++selects) : positions[^1]);
            var output = isSelect ? Output(signatures, named, stage.ResultElementType, reuses) : input;
            var counted = TerminalForms.OverInt(plan.Terminal.Kind) && lastSelect >= 0 && index >= lastSelect;
            var element = counted ? Int : output;
            signatures.Add(output);
            var argument = Argument(stage, isSelect || !counted ? input : Int, element);
            stages.Add(stage with { ArgumentType = argument, ResultElementType = element, Consumed = null });
        }

        return (signatures, positions, stages);
    }

    // Past the short chain an element type behind a Select keeps the parameter it already has.
    private static string Output(
        List<string> signatures,
        Dictionary<CsType, string> named,
        string element,
        bool reuses)
    {
        var type = TypeText.RunTimeType(element);
        var parameter = Parameter(signatures.Distinct().Count());
        if (reuses && parameter != Parameter(1) && named.TryGetValue(type, out var kept))
        {
            return kept;
        }

        if (!named.ContainsKey(type))
        {
            named.Add(type, parameter);
        }

        return parameter;
    }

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
        var last = TerminalForms.OverInt(plan.Terminal.Kind) ? Int : signatures[^1];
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
        var carriers = new ChainShape[count];
        var fold = new PlanFold(plan);
        ChainShape? next = null;
        for (var level = count; level >= 1; level--)
        {
            var stage = first + level - 1;
            var isSelect = OperatorTraits.Maps(plan.Stages[stage].Operator);
            var reused = signatures.Take(stage + 1).Contains(signatures[stage + 1]);
            var last = level == count;
            next = new ChainShape(plan, fold)
            {
                ClassName = !isSelect ? "Held" + stage : reused ? "Carrier" + stage : "Carrier",
                Parameters = [.. signatures.Take(stage + 2).Distinct()],
                Implemented = [signatures[stage + 1]],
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
                Next = next,
                StageCount = last ? -1 : stage + 1,
                Carriers = carriers,
            };
            carriers[level - 1] = next;
        }

        return carriers[^1];
    }

    private static string Parameter(int index) => "T" + index;
}
