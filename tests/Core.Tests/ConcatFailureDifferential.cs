using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

internal static class ConcatFailureDifferential
{
    private static readonly string[] Modes = ["none", "dispose", "movenext", "enumerator"];

    private static IEnumerable<int> Make(bool failing, string mode, int[] data, List<string> trace, int place) =>
        failing ? new FailingList(data, trace, mode, "s" + place + ":") : data;

    private static IEnumerable<bool[]> Shapes(int parts)
    {
        IEnumerable<bool[]> all = [[]];
        for (var i = 0; i < parts; i++) all = all.SelectMany(s => new[] { false, true }.Select(f => (bool[])[.. s, f]));
        return all.Where(s => s.Any(f => f));
    }

    private static StaticSource[] Layout(bool[] shape) =>
        [.. shape.Select(f => f ? StaticSource.UserSealedIList : StaticSource.Array)];

    private static Differential.Outcome Linq(bool[] shape, string[] modes, int[][] data)
    {
        var trace = new List<string>();
        var parts = shape.Select((f, i) => Make(f, modes[i], data[i], trace, i)).ToArray();
        var chain = parts.Skip(1).Aggregate(parts[0], (left, right) => left.Concat(right));
        return RulesDifferential.Answer(() => chain.LongCount(), trace);
    }

    private static Differential.Outcome Interpreted(Program program, bool[] shape, string[] modes, int[][] data)
    {
        var trace = new List<string>();
        var arguments = shape.Select((f, i) => (object?)Make(f, modes[i], data[i], trace, i)).ToArray();
        return RulesDifferential.Answer(() => new Interpreter(program, arguments, (_, _) => null).Run(), trace);
    }

    public static void Disposal()
    {
        var found = new List<string>();
        foreach (var parts in new[] { 2, 3 })
            foreach (var shape in Shapes(parts))
            {
                var program = Compiled(shape, "LongCount");
                foreach (var modes in Combinations(shape))
                    foreach (var data in ConcatDifferential.Data(parts, false))
                        Compare(program, shape, modes, data, found);
            }
        Harness.Require(found.Count == 0, found.Count + " differences: " + string.Join(Environment.NewLine, found));
    }

    private static Program Compiled(bool[] shape, string name)
    {
        var outcome = SiteCompiler.Compile(ConcatDifferential.Plan(Layout(shape), name));
        var site = string.Join(",", shape) + " " + name;
        Harness.Require(outcome is Compiled, "the Concat site " + site + " was not compiled");
        return ((Compiled)outcome).Program;
    }

    private static IEnumerable<string[]> Combinations(bool[] shape)
    {
        IEnumerable<string[]> all = [[]];
        foreach (var failing in shape)
        {
            var modes = failing ? Modes : ["none"];
            all = all.SelectMany(m => modes.Select(x => (string[])[.. m, x]));
        }
        return all;
    }

    private static void Compare(Program program, bool[] shape, string[] modes, int[][] data, List<string> found)
    {
        var expected = Linq(shape, modes, data);
        var actual = Interpreted(program, shape, modes, data);
        if (expected != actual && found.Count < 12)
            found.Add($"{string.Join(",", shape)} {string.Join(",", modes)}: linq {expected} / program {actual}");
    }

    private static object? Terminal(IEnumerable<int> chain, string name) => name switch
    {
        "Count" => chain.Count(),
        "Any" => chain.Any(),
        "ToArray" => chain.ToArray(),
        _ => chain.ToList(),
    };

    public static void Overflow()
    {
        foreach (var name in new[] { "Count", "Any", "ToArray", "ToList" })
        {
            var program = Compiled([true, true], name);
            var expectedTrace = new List<string>();
            var second = new FailingList([2], expectedTrace, "count");
            var chain = new FailingList([1], expectedTrace, "count").Concat(second);
            var expected = RulesDifferential.Answer(() => Terminal(chain, name), expectedTrace);
            var trace = new List<string>();
            object?[] arguments = [new FailingList([1], trace, "count"), new FailingList([2], trace, "count")];
            var run = new Interpreter(program, arguments, (_, _) => null);
            var actual = RulesDifferential.Answer(() => run.Run(), trace);
            Harness.Require(expected.Answer == "OverflowException", name + " did not overflow: " + expected);
            Harness.Require(expected == actual, name + ": linq " + expected + " / program " + actual);
        }
    }

    public static void Nulls() => NullSets(single: true);

    public static void NullsMany() => NullSets(single: false);

    private static void NullSets(bool single)
    {
        foreach (var parts in new[] { 2, 3 })
            for (var mask = 1; mask < 1 << parts; mask++)
                if (single == (int.PopCount(mask) == 1))
                    NullAt(parts, mask);
    }

    private static void NullAt(int parts, int mask)
    {
        var program = Compiled(new bool[parts], "Count");
        int[]?[] operands = [.. Enumerable.Range(0, parts).Select(i => (mask >> i & 1) == 1 ? null : new[] { i })];
        IEnumerable<int> Chain() =>
            operands.Skip(1).Aggregate((IEnumerable<int>)operands[0]!, (left, right) => left.Concat(right!));
        var expected = RulesDifferential.Answer(() => Chain().Count(), []);
        object?[] arguments = [.. operands];
        var actual = RulesDifferential.Answer(() => new Interpreter(program, arguments, (_, _) => null).Run(), []);
        var thrown = expected.Answer.StartsWith("ArgumentNullException", StringComparison.Ordinal);
        Harness.Require(thrown, "System.Linq did not throw: " + expected);
        Harness.Require(expected == actual, $"{parts} operands, null set {mask}: linq {expected} / program {actual}");
    }
}
