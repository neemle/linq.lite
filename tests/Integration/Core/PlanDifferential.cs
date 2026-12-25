using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The chains of the core's roles, their data situations, and the comparison of a plan's run with System.Linq's.
internal static class PlanDifferential
{
    public const string Letters = "WS";

    private const int ExhaustiveSize = 3;

    // The plan the adapter of the core gives for the chain over an int source; null where it leaves the chain.
    public static CorePlan? Plan(string links, TerminalKind sink, SourceKind source = SourceKind.Array)
    {
        var element = typeof(int);
        List<Stage> stages = [];
        foreach (var letter in links)
        {
            var result = letter == 'W' ? element : PlanWorld.Mapped(sink, element);
            var returned = letter == 'W' ? "bool" : Name(result);
            var kind = letter == 'W' ? OperatorKind.Where : OperatorKind.Select;
            var taken = "global::System.Func<" + Name(element) + ", " + returned + ">";
            stages.Add(new Stage(kind, ArgumentKind.Delegate, taken, Name(result), EmitterPlans.At(stages.Count)));
            element = result;
        }

        var arguments = EmitterPlans.Arguments(sink, Name(element), "long", "string");
        var terminal = new Terminal(sink, "int", EmitterPlans.At(links.Length), arguments);
        var root = Enum.Parse<RootKind>(source.ToString());
        return CorePlanner.Of(new ChainPlan(root, "int", [.. stages], terminal, []) with { Core = true });
    }

    public static IEnumerable<string> Chains(int longest)
    {
        List<string> grown = [string.Empty];
        for (var length = 0; length <= longest; length++)
        {
            foreach (var links in grown)
            {
                yield return links;
            }

            grown = [.. grown.SelectMany(links => Letters.Select(letter => links + letter))];
        }
    }

    public static string? FirstDifference(
        CorePlan plan,
        string links,
        IEnumerable<PlanSituation> situations,
        PlanLaws laws)
    {
        var sink = plan.Sink.Kind;
        foreach (var situation in situations)
        {
            var real = new PlanWorld(links, sink, situation);
            var wanted = PlanAnswer.Of(real, () => PlanReference.Run(links, sink, real));
            var own = new PlanWorld(links, sink, situation);
            var got = PlanAnswer.Of(own, () => new PlanInterpreter(laws).Run(plan, own));
            if (wanted != got)
            {
                return $"{links} into {sink}, {situation}\n  System.Linq: {wanted}\n  the plan:    {got}";
            }
        }

        return null;
    }

    // Sources up to three: each null argument; every filter answer, every call throwing, the source left or written.
    public static IEnumerable<PlanSituation> Exhaustive(
        string links,
        TerminalKind sink,
        SourceKind source = SourceKind.Array)
    {
        for (var size = 0; size <= ExhaustiveSize; size++)
        {
            foreach (var absent in Absent(links, sink, source))
            {
                yield return new PlanSituation(size, ulong.MaxValue, absent) { Source = source };
            }

            foreach (var calm in Calm(links, sink, new PlanSituation(size) { Source = source }))
            {
                foreach (var situation in Throwing(links, sink, calm)
                    .Concat(Throwing(links, sink, calm with { Disturbs = true })))
                {
                    yield return situation;
                }
            }
        }
    }

    public static PlanSituation Draw(Random random, string links, TerminalKind sink, SourceKind source)
    {
        var size = random.Next(13);
        var verdicts = random.Next(4) == 0 ? ulong.MaxValue : (ulong)(random.NextInt64() | random.NextInt64());
        var nulls = Absent(links, sink, source).ToArray();
        int? absent = random.Next(8) == 0 ? random.GetItems(nulls, 1)[0] : null;
        var throwAt = random.Next(3) == 0 ? random.Next((size * links.Length) + 1) : -1;
        return new PlanSituation(size, verdicts, absent, throwAt, random.Next(4) == 0)
        {
            Source = source,
            Second = random.Next(4),
        };
    }

    // What may be null: an array or a list, each link's lambda, and each terminal argument with a null.
    private static IEnumerable<int> Absent(string links, TerminalKind sink, SourceKind source)
    {
        if (source is SourceKind.Array or SourceKind.List)
        {
            yield return PlanWorld.NoSource;
        }

        for (var link = 0; link < links.Length; link++)
        {
            yield return link;
        }

        var arguments = EmitterPlans.Arguments(sink, "int", "long", "string");
        for (var at = 0; at < arguments.Length; at++)
        {
            if (PlanInterpreter.MayBeNull(arguments[at].Name))
            {
                yield return links.Length + at;
            }
        }
    }

    // Every answer of the filters, a predicate of the terminal among them, every second sequence and index.
    private static IEnumerable<PlanSituation> Calm(string links, TerminalKind sink, PlanSituation bare)
    {
        var filters = links.Count(letter => letter == 'W') + (TerminalForms.TakesPredicate(sink) ? 1 : 0);
        var seconds = sink == TerminalKind.SequenceEqual ? 3
            : TerminalForms.Argument(sink) == TerminalArgumentForm.Index ? 4 : 1;
        for (var verdicts = 0UL; verdicts < 1UL << (bare.Size * filters); verdicts++)
        {
            for (var second = 0; second < seconds; second++)
            {
                yield return bare with { Verdicts = verdicts, Second = second };
            }
        }
    }

    private static string Name(Type element) =>
        element == typeof(string) ? "string" : element == typeof(int) ? "int" : "long?";

    // The run as it is, then one for each lambda call System.Linq makes in it, throwing there.
    private static IEnumerable<PlanSituation> Throwing(string links, TerminalKind sink, PlanSituation calm)
    {
        var world = new PlanWorld(links, sink, calm);
        PlanAnswer.Of(world, () => PlanReference.Run(links, sink, world));
        yield return calm;
        for (var at = 0; at < world.Calls; at++)
        {
            yield return calm with { ThrowAt = at };
        }
    }
}
