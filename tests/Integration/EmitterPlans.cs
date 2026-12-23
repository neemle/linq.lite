using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

internal static class EmitterPlans
{
    public static readonly string[] Chains =
        ["W", "S", "WS", "WW", "SS", "SW", "WSW", "SWS", "SWW", "SSW", "SWSW", "WSWS", "WSWSW"];

    public static ChainPlan Build(string chain, TerminalKind terminal)
    {
        var stages = new List<Stage>();
        var element = "int";
        foreach (var letter in chain)
        {
            var index = stages.Count;
            if (letter == 'W')
            {
                stages.Add(new Stage(OperatorKind.Where, "global::System.Func<" + element + ", bool>", element, At(index)));
                continue;
            }

            var result = TerminalForms.OverInt(terminal) || element == "string" ? "int" : "string";
            stages.Add(new Stage(OperatorKind.Select, "global::System.Func<" + element + ", " + result + ">", result, At(index)));
            element = result;
        }

        var list = "global::System.Collections.Generic.List<" + element + ">";
        var resultType = Result(terminal, element, list);
        var closed = new Terminal(terminal, resultType, At(stages.Count), Arguments(terminal, element));
        return new ChainPlan(RootKind.Array, "int", [.. stages], closed, []);
    }

    public static ChainPlan Generic(string chain, TerminalKind terminal = TerminalKind.Count)
    {
        string[] names = ["T", "U", "V", "W", "X"];
        var stages = new List<Stage>();
        var used = 0;
        var lastSelect = chain.LastIndexOf('S');
        foreach (var letter in chain)
        {
            var counted = TerminalForms.OverInt(terminal) && lastSelect >= 0 && stages.Count >= lastSelect;
            var element = counted && stages.Count > lastSelect ? "int" : names[used];
            if (letter == 'W')
            {
                stages.Add(GenericStage(OperatorKind.Where, element, "bool", element, stages.Count));
                continue;
            }

            used++;
            var result = counted ? "int" : names[used];
            stages.Add(GenericStage(OperatorKind.Select, element, result, result, stages.Count));
        }

        var last = stages.Count == 0 ? names[0] : stages[^1].ResultElementType;
        var list = "global::System.Collections.Generic.List<" + last + ">";
        var resultType = Result(terminal, last, list);
        return new ChainPlan(
            RootKind.Array,
            "T",
            [.. stages],
            new Terminal(terminal, resultType, At(stages.Count), Arguments(terminal, last)),
            [.. names.Take(used + 1).Select(name => new TypeParameter(name))]);
    }

    private static string Result(TerminalKind terminal, string element, string list) =>
        terminal == TerminalKind.ToList ? list
        : terminal == TerminalKind.ToArray ? TerminalForms.ResultType(terminal, element)
        : TerminalForms.ReturnsBool(terminal) ? "bool"
        : TerminalForms.ReturnsElement(terminal) ? element
        : "int";

    public static EquatableArray<TerminalArgument> Arguments(TerminalKind terminal, string element) =>
        TerminalForms.Argument(terminal) switch
        {
            TerminalArgumentForm.Predicate =>
                [new TerminalArgument("predicate", "global::System.Func<" + element + ", bool>")],
            TerminalArgumentForm.Index => [new TerminalArgument("index", "int")],
            TerminalArgumentForm.Value => [new TerminalArgument("value", element)],
            _ => [],
        };

    private static Stage GenericStage(OperatorKind kind, string element, string returned, string result, int index) =>
        new(kind, "global::System.Func<" + element + ", " + returned + ">", result, At(index));

    public static Location At(int index) => new(1, "data-" + index, "Program.cs(5," + (10 + index) + ")");
}
