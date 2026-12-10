using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

internal static class EmitterPlans
{
    public static readonly string[] Chains = ["W", "S", "WS", "WW", "SS"];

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

            var result = terminal == TerminalKind.Sum || element == "string" ? "int" : "string";
            stages.Add(new Stage(OperatorKind.Select, "global::System.Func<" + element + ", " + result + ">", result, At(index)));
            element = result;
        }

        var resultType = terminal == TerminalKind.ToList ? "global::System.Collections.Generic.List<" + element + ">" : "int";
        return new ChainPlan(RootKind.Array, "int", [.. stages], new Terminal(terminal, resultType, At(stages.Count)), []);
    }

    public static ChainPlan Generic(string chain)
    {
        var stages = chain.Select((_, index) => new Stage(OperatorKind.Where, "global::System.Func<T, bool>", "T", At(index))).ToArray();
        return new ChainPlan(
            RootKind.Array,
            "T",
            [.. stages],
            new Terminal(TerminalKind.Count, "int", At(stages.Length)),
            [new TypeParameter("T", ["class", "global::System.IDisposable", "new()"])]);
    }

    public static Location At(int index) => new(1, "data-" + index, "Program.cs(5," + (10 + index) + ")");
}
