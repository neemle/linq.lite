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
            .LastOrDefault(pair => pair.stage.Operator == OperatorKind.Select, (null!, -1)).index;
        foreach (var (stage, index) in plan.Stages.Select((stage, index) => (stage, index)))
        {
            var input = signatures[^1];
            var isSelect = stage.Operator == OperatorKind.Select;
            var output = isSelect ? Parameter(++selects) : input;
            var counted = TerminalForms.OverInt(plan.Terminal.Kind) && lastSelect >= 0 && index >= lastSelect;
            var element = counted ? Int : output;
            signatures.Add(output);
            var argument = isSelect ? Func(input, element) : Func(counted ? Int : input, "bool");
            stages.Add(stage with { ArgumentType = argument, ResultElementType = element });
        }

        var positional = plan with
        {
            ElementType = Parameter(0),
            Stages = [.. stages],
            Terminal = Terminal(plan.Terminal, signatures[^1]),
            TypeParameters = [.. signatures.Distinct().Select(name => new TypeParameter(name))],
        };
        var first = stages.FindIndex(stage => stage.Operator == OperatorKind.Select);
        return first < 0 ? WhereOnly(positional, signatures) : Selected(positional, signatures, first);
    }

    private static Terminal Terminal(Terminal terminal, string last) => terminal with
    {
        ResultType = TerminalForms.ResultType(terminal.Kind, last),
        Arguments = Arguments(terminal, last),
    };

    private static EquatableArray<TerminalArgument> Arguments(Terminal terminal, string last) =>
        EquatableArray.From(
            terminal.Arguments.Select(argument => argument with { TypeText = Argument(terminal, last) }));

    private static string Argument(Terminal terminal, string last) => TerminalForms.Argument(terminal.Kind) switch
    {
        TerminalArgumentForm.Predicate => Func(last, "bool"),
        TerminalArgumentForm.Value => last,
        _ => Int,
    };

    private static ChainShape WhereOnly(ChainPlan plan, List<string> signatures) => ObjectLayout.Of(
        plan,
        new ObjectSpec("Carrier", [Parameter(0)], signatures, false, plan.Stages.Length, [Parameter(0)]));

    private static ChainShape Selected(ChainPlan plan, List<string> signatures, int first)
    {
        ChainShape? prefix = first > 0
            ? ObjectLayout.Of(plan, new ObjectSpec("Prefix", [Parameter(0)], signatures, true, first, [Parameter(0)]))
            : null;
        return Carried(plan, signatures, prefix, first);
    }

    private static ChainShape Carried(ChainPlan plan, List<string> signatures, ChainShape? prefix, int first)
    {
        var count = plan.Stages.Length - first;
        var carriers = new List<ChainShape>();
        ChainShape? next = null;
        for (var level = count; level >= 1; level--)
        {
            var stage = first + level - 1;
            var isSelect = plan.Stages[stage].Operator == OperatorKind.Select;
            var selects = plan.Stages.Take(stage + 1).Count(item => item.Operator == OperatorKind.Select);
            var last = level == count;
            next = new ChainShape(plan)
            {
                ClassName = isSelect ? "Carrier" : "Held" + stage,
                Parameters = [.. Enumerable.Range(0, selects + 1).Select(Parameter)],
                Implemented = [Parameter(selects)],
                Signatures = signatures,
                Prefix = prefix,
                ThroughInterface = last,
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
            carriers.Insert(0, next);
        }

        return carriers[^1];
    }

    private static string Parameter(int index) => "T" + index;

    private static string Func(string input, string output) => "global::System.Func<" + input + ", " + output + ">";
}
