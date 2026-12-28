using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

internal static class EmitterPlans
{
    public static readonly string[] Chains =
        ["W", "S", "WS", "WW", "SS", "SW", "WSW", "SWS", "SWW", "SSW", "SWSW", "WSWS", "WSWSW"];

    // A chain that begins with R stands over Enumerable.Range, one that begins with E over Enumerable.Repeat;
    // a leading dot keeps the array root, so that the R behind it is the Take(Range) link.
    public static (RootKind Root, string Links) Rooted(string chain) => chain.FirstOrDefault() switch
    {
        'R' => (RootKind.Range, chain[1..]),
        'E' => (RootKind.Repeat, chain[1..]),
        '.' => (RootKind.Array, chain[1..]),
        _ => (RootKind.Array, chain),
    };

    public static ChainPlan Build(string chain, TerminalKind terminal, string root = "int")
    {
        var (kind, links) = Rooted(chain);
        var stages = new List<Stage>();
        var element = root;
        foreach (var letter in links)
        {
            var index = stages.Count;
            if (letter is 'K' or 'T')
            {
                var partition = letter == 'K' ? OperatorKind.Skip : OperatorKind.Take;
                stages.Add(new Stage(partition, ArgumentKind.Count, "int", element, At(index)));
                continue;
            }

            if (letter == 'R')
            {
                stages.Add(new Stage(
                    OperatorKind.TakeRange, ArgumentKind.Range, "global::System.Range", element, At(index)));
                continue;
            }

            if (Wrapper(letter) is { } wrapper)
            {
                stages.Add(ItemStage(wrapper, element, index));
                continue;
            }

            if (letter is 'C' or 'L')
            {
                stages.Add(OperandStage(letter == 'C' ? RootKind.Array : RootKind.List, element, index));
                continue;
            }

            var stage = Delegated(letter, element, terminal, index);
            stages.Add(stage);
            element = stage.ResultElementType;
        }

        var list = "global::System.Collections.Generic.List<" + element + ">";
        var resultType = Result(terminal, element, list, "long", "string");
        var arguments = Arguments(terminal, element, "long", "string");
        var closed = new Terminal(terminal, resultType, At(stages.Count), arguments);
        return new ChainPlan(kind, root, [.. stages], closed, [], RootLocation: Call(kind));
    }

    // The location of the call that makes a generated root.
    private static Location? Call(RootKind kind) =>
        RootTraits.Generated(kind) ? new Location(1, "data-root", "Program.cs(5,1)") : null;

    // X and Y are the index forms of W and S.
    private static Stage Delegated(char letter, string element, TerminalKind terminal, int index)
    {
        if (letter is 'W' or 'X')
        {
            var filter = letter == 'X' ? OperatorKind.WhereIndexed : OperatorKind.Where;
            return LambdaStage(filter, element, "bool", element, index);
        }

        var map = letter == 'Y' ? OperatorKind.SelectIndexed : OperatorKind.Select;
        var result = TerminalForms.OverInt(terminal) || element == "string" ? "int" : "string";
        return LambdaStage(map, element, result, result, index);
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
            if (Wrapper(letter) is { } wrapper)
            {
                stages.Add(ItemStage(wrapper, element, stages.Count));
                continue;
            }

            if (letter == 'W')
            {
                stages.Add(LambdaStage(OperatorKind.Where, element, "bool", element, stages.Count));
                continue;
            }

            used++;
            var result = counted ? "int" : names[used];
            stages.Add(LambdaStage(OperatorKind.Select, element, result, result, stages.Count));
        }

        var last = stages.Count == 0 ? names[0] : stages[^1].ResultElementType;
        var list = "global::System.Collections.Generic.List<" + last + ">";
        var own = FormSignatures.Of(TerminalForms.Argument(terminal)).TypeParameters;
        var resultType = Result(terminal, last, list, FormSignatures.Accumulated, FormSignatures.Selected);
        var arguments = Arguments(terminal, last, FormSignatures.Accumulated, FormSignatures.Selected);
        return new ChainPlan(
            RootKind.Array,
            "T",
            [.. stages],
            new Terminal(terminal, resultType, At(stages.Count), arguments),
            [.. names.Take(used + 1).Concat(own).Select(name => new TypeParameter(name))]);
    }

    private static string Result(
        TerminalKind terminal,
        string element,
        string list,
        string accumulated,
        string selected) =>
        terminal == TerminalKind.ToList ? list
        : terminal is TerminalKind.ToArray or TerminalKind.ToHashSet ? TerminalForms.ResultType(terminal, element)
        : TerminalForms.ReturnsBool(terminal) ? "bool"
        : TerminalForms.ReturnsElement(terminal) ? element
        : TerminalForms.Keys(terminal) ? Keyed(terminal, element, accumulated, selected)
        : TerminalForms.Folds(terminal) ? Folded(terminal, accumulated, selected)
        : "int";

    private static string Keyed(TerminalKind terminal, string element, string key, string value) =>
        "global::System.Collections.Generic.Dictionary<" + key + ", "
        + (terminal == TerminalKind.ToDictionary ? element : value) + ">";

    private static string Folded(TerminalKind terminal, string accumulated, string selected) =>
        TerminalForms.Argument(terminal) == TerminalArgumentForm.SeededFold ? accumulated : selected;

    public static EquatableArray<TerminalArgument> Arguments(
        TerminalKind terminal,
        string element,
        string accumulated,
        string selected) => EquatableArray.From(FormSignatures.Of(TerminalForms.Argument(terminal)).Arguments
            .Select(row => new TerminalArgument(row.Name, row.Type(element, accumulated, selected))));

    private static OperatorKind? Wrapper(char letter) => letter switch
    {
        'A' => OperatorKind.Append,
        'P' => OperatorKind.Prepend,
        _ => null,
    };

    private static Stage ItemStage(OperatorKind kind, string element, int index) =>
        new(kind, ArgumentKind.Item, element, element, At(index));

    private static Stage OperandStage(RootKind operand, string element, int index)
    {
        var type = operand == RootKind.Array
            ? element + "[]"
            : "global::System.Collections.Generic.List<" + element + ">";
        return new Stage(OperatorKind.Concat, ArgumentKind.Sequence, type, element, At(index), operand);
    }

    private static Stage LambdaStage(OperatorKind kind, string element, string returned, string result, int index)
    {
        var taken = OperatorTraits.Indexed(kind) ? element + ", int" : element;
        var function = "global::System.Func<" + taken + ", " + returned + ">";
        return new Stage(kind, ArgumentKind.Delegate, function, result, At(index));
    }

    public static Location At(int index) => new(1, "data-" + index, "Program.cs(5," + (10 + index) + ")");
}
