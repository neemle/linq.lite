using System.Globalization;
using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ArgumentSweep
{
    public const string Name = "argument";

    public const string Boundary = "Trace.Equality(\"#\");";

    private const int Absent = 1_000_003;

    private const string NoElement = "100";

    private static readonly string[] Indexes =
        ["int.MinValue", "-1", "0", "1", "2", "3", "4", "5", "int.MaxValue"];

    private static readonly Func<int, bool>[] Predicates = [x => x % 2 != 0, x => x > 0, x => x != 7];

    private static readonly Func<int, int>[] Selectors = [x => unchecked(x * 2), x => unchecked(x - 1), x => x + 10];

    public static bool Applies(TerminalKind kind) => TerminalForms.Argument(kind)
        is TerminalArgumentForm.Index or TerminalArgumentForm.Value
        or TerminalArgumentForm.SeededFold or TerminalArgumentForm.SelectedFold;

    public static bool Sweeps(ChainSpec chain) =>
        Applies(chain.Terminal) || ArgumentSlots.Of(chain.Shape).Count > 0;

    public static string Declaration(ChainSpec chain) => Applies(chain.Terminal)
        ? "        " + ArgumentType(chain.Shape) + " " + Name + " = " + Fixed(chain.Shape) + ";\n"
        : string.Empty;

    public static string Fixed(Shape shape) => TerminalForms.Argument(shape.Terminal) == TerminalArgumentForm.Index
        ? "0"
        : TerminalForms.Folds(shape.Terminal) ? FoldShapes.Accumulator(shape).Make(NoElement)
        : shape.At(shape.Operators.Count).Make("0");

    public static string Statements(string id, ChainSpec chain, string expression, string counts)
    {
        var counted = ArgumentSlots.Of(chain.Shape).Count > 0;
        var text = new StringBuilder("            var outcomes = new List<string>();\n");
        text.Append(Loops(chain, counted, counts)).Append("            {\n");
        text.Append(counted ? "                Trace.Rearm();\n" : string.Empty);
        text.Append("                " + Boundary + "\n                try\n                {\n");
        text.Append("                    var result = " + expression + ";\n");
        text.Append("                    outcomes.Add(Trace.Show(result) + Trace.Guard(source, result, before));\n");
        text.Append("                }\n                catch (Exception e)\n                {\n");
        text.Append("                    outcomes.Add(Trace.Failure(e));\n                }\n            }\n\n");
        return text.Append("            return Trace.Record(" + id + ", string.Join(\"|\", outcomes));\n").ToString();
    }

    public static IReadOnlyList<string> Arguments(ChainSpec chain) =>
        TerminalForms.Argument(chain.Terminal) == TerminalArgumentForm.Index ? Indexes
        : TerminalForms.Folds(chain.Terminal) ? Seeds(chain.Shape)
        : Values(chain);

    private static string[] Seeds(Shape shape)
    {
        var domain = FoldShapes.Accumulator(shape);
        return [domain.Make("0"), domain.Make(NoElement)];
    }

    public static IReadOnlyList<int> Results(ChainSpec chain)
    {
        var current = (chain.Entry.Values ?? []).ToList();
        var accepts = chain.Entry.Arming.Contains("whereAccepts: true", StringComparison.Ordinal);
        var seen = new Dictionary<OperatorKind, int>();
        foreach (var op in chain.Operators)
        {
            var occurrence = seen.GetValueOrDefault(op);
            seen[op] = occurrence + 1;
            current = op switch
            {
                _ when OperatorTraits.Filters(op) =>
                    [.. current.Where((x, i) => accepts || Predicates[occurrence % Predicates.Length](Read(op, x, i)))],
                _ when OperatorTraits.Maps(op) =>
                    [.. current.Select((x, i) => Selectors[occurrence % Selectors.Length](Read(op, x, i)))],
                _ => current,
            };
        }

        return current;
    }

    // What the lambda of a link computes from: an index lambda reads its element plus its index.
    private static int Read(OperatorKind op, int x, int i) => OperatorTraits.Indexed(op) ? unchecked(x + i) : x;

    private static string Loops(ChainSpec chain, bool counted, string rows)
    {
        var counts = counted ? "            foreach (var counts in " + rows + ")\n" : string.Empty;
        if (!Applies(chain.Terminal))
        {
            return counts;
        }

        var values = string.Join(", ", Arguments(chain));
        return counts + "            foreach (var " + Name + " in new " + ArgumentType(chain.Shape)
            + "[] { " + values + " })\n";
    }

    private static string ArgumentType(Shape shape) =>
        TerminalForms.Argument(shape.Terminal) == TerminalArgumentForm.Index
            ? "int"
            : TerminalForms.Folds(shape.Terminal) ? FoldShapes.Accumulator(shape).Type
            : shape.At(shape.Operators.Count).Type;

    private static List<string> Values(ChainSpec chain)
    {
        var results = Results(chain);
        var picked = new List<int> { 0, Absent };
        if (results.Count > 0)
        {
            picked.AddRange([results[0], results[results.Count / 2], results[^1]]);
        }

        var domain = chain.Shape.At(chain.Operators.Count);
        return [.. picked.Distinct().Select(number => domain.Make(number.ToString(CultureInfo.InvariantCulture)))];
    }
}
