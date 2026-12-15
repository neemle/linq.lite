using System;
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
        var pushes = Pushes(plan);
        foreach (var (stage, index) in plan.Stages.Select((stage, index) => (stage, index)))
        {
            var input = signatures[^1];
            var isSelect = stage.Operator == OperatorKind.Select;
            var output = isSelect ? Parameter(++selects) : input;
            var counted = plan.Terminal.Kind == TerminalKind.Sum && lastSelect >= 0 && index >= lastSelect;
            var element = counted ? Int : output;
            signatures.Add(output);
            var argument = isSelect ? Func(input, element) : Func(counted && !pushes ? Int : input, "bool");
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
        return first < 0 ? WhereOnly(positional, signatures) : Selected(positional, signatures, first, pushes);
    }

    private static bool Pushes(ChainPlan plan)
    {
        var first = Array.FindIndex(plan.Stages.ToArray(), stage => stage.Operator == OperatorKind.Select);
        return plan.Terminal.Kind != TerminalKind.Contains
            && first >= 0
            && plan.Stages.Skip(first + 1).Any(stage => stage.Operator == OperatorKind.Select);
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

    private static ChainShape WhereOnly(ChainPlan plan, List<string> signatures) => new(plan)
    {
        Parameters = [Parameter(0)],
        Implemented = [Parameter(0)],
        Signatures = signatures,
    };

    private static ChainShape Selected(ChainPlan plan, List<string> signatures, int first, bool pushes)
    {
        ChainShape? prefix = null;
        if (first > 0)
        {
            prefix = new ChainShape(plan)
            {
                ClassName = "Prefix",
                PerSite = true,
                Parameters = [Parameter(0)],
                Implemented = [Parameter(0)],
                Signatures = signatures,
                StageCount = first,
            };
        }

        return pushes ? Pushing(plan, signatures, prefix, first) : Carried(plan, signatures, prefix);
    }

    private static ChainShape Pushing(ChainPlan plan, List<string> signatures, ChainShape? prefix, int first) =>
        new(plan)
        {
            Parameters = [Parameter(0), Parameter(1)],
            Implemented = [Parameter(1)],
            Signatures = signatures,
            Prefix = prefix,
            ThroughInterface = true,
            PerSite = true,
            Pushes = true,
            SelectStage = first,
            StageCount = first + 1,
        };

    private static ChainShape Carried(ChainPlan plan, List<string> signatures, ChainShape? prefix)
    {
        var selects = Enumerable.Range(0, plan.Stages.Length)
            .Where(stage => plan.Stages[stage].Operator == OperatorKind.Select)
            .ToArray();
        var carriers = new List<ChainShape>();
        ChainShape? next = null;
        for (var level = selects.Length; level >= 1; level--)
        {
            var last = level == selects.Length;
            var end = last ? plan.Stages.Length : selects[level];
            next = new ChainShape(plan)
            {
                Parameters = [.. Enumerable.Range(0, level + 1).Select(Parameter)],
                Implemented = [Parameter(level)],
                Signatures = signatures,
                Prefix = prefix,
                ThroughInterface = last,
                PerSite = true,
                Level = level,
                SelectStage = selects[level - 1],
                Steps = next is not null || end > selects[level - 1] + 1,
                Next = next,
                StageCount = last ? -1 : end,
                Carriers = carriers,
            };
            carriers.Insert(0, next);
        }

        return carriers[^1];
    }

    private static string Parameter(int index) => "T" + index;

    private static string Func(string input, string output) => "global::System.Func<" + input + ", " + output + ">";
}
