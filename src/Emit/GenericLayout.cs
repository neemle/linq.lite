using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal static class GenericLayout
{
    private const string Int = "int";

    public static ChainShape Of(ChainPlan plan)
    {
        var parameters = new List<string> { Parameter(0) };
        var signatures = new List<string> { Parameter(0) };
        var stages = new List<Stage>();
        var sumLast = plan.Terminal.Kind == TerminalKind.Sum;
        foreach (var (stage, index) in plan.Stages.Select((stage, index) => (stage, index)))
        {
            var input = signatures[^1];
            if (stage.Operator == OperatorKind.Where)
            {
                signatures.Add(input);
                stages.Add(stage with { ArgumentType = Func(input, "bool"), ResultElementType = input });
                continue;
            }

            var output = Parameter(parameters.Count);
            parameters.Add(output);
            signatures.Add(output);
            var element = sumLast && index == plan.Stages.Length - 1 ? Int : output;
            stages.Add(stage with { ArgumentType = Func(input, element), ResultElementType = element });
        }

        var last = signatures[^1];
        var resultType = plan.Terminal.Kind == TerminalKind.ToList
            ? "global::System.Collections.Generic.List<" + last + ">"
            : Int;
        var positional = plan with
        {
            ElementType = Parameter(0),
            Stages = [.. stages],
            Terminal = plan.Terminal with { ResultType = resultType },
            TypeParameters = [.. parameters.Select(name => new TypeParameter(name))],
        };
        var selects = stages.Count(stage => stage.Operator == OperatorKind.Select);
        return selects == 0
            ? new ChainShape(positional)
            {
                Parameters = [Parameter(0)],
                Implemented = [Parameter(0)],
                Signatures = signatures,
            }
            : Selected(positional, signatures, parameters);
    }

    private static ChainShape Selected(ChainPlan plan, List<string> signatures, List<string> parameters)
    {
        var first = plan.Stages.Select(stage => stage.Operator).ToList().IndexOf(OperatorKind.Select);
        ChainShape? prefix = null;
        if (first > 0)
        {
            var kept = plan with { Stages = [.. plan.Stages.Take(first)] };
            prefix = new ChainShape(kept)
            {
                ClassName = "Prefix",
                Parameters = [Parameter(0)],
                Implemented = [Parameter(0)],
                Signatures = signatures.Take(first + 1).ToList(),
            };
        }

        return new ChainShape(plan)
        {
            Parameters = parameters,
            Implemented = [parameters[^1]],
            Signatures = signatures,
            Prefix = prefix,
            ThroughInterface = true,
        };
    }

    private static string Parameter(int index) => "T" + index;

    private static string Func(string input, string output) => "global::System.Func<" + input + ", " + output + ">";
}
