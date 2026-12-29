using LinqLite.Emit;

namespace LinqLite.Oracle;

// The arguments of a spelled chain's terminal; the lambdas it takes are added to the locals of its links.
internal static class SpelledTerminals
{
    public static string Argument(Shape shape, SpelledKind kind, SpelledLinks links) => shape.Terminal switch
    {
        TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault or TerminalKind.Contains =>
            Sought(shape.Terminal, kind, links),
        TerminalKind.Aggregate => Fold(links),
        TerminalKind.AggregateSeed => Seeded(kind, links),
        TerminalKind.AggregateSelector => Seeded(kind, links) + ", " + Selector(kind, links),
        TerminalKind.ToDictionary => Keys(links, "keys", "row.NullsTerminal"),
        TerminalKind.ToDictionaryElements => Keys(links, "keys", "row.NullsTerminal") + ", "
            + Keys(links, "elements", "row.NullsResult"),
        TerminalKind.SequenceEqual =>
            "Trace.Projected(source, row.NullsTerminal, " + links.Projection() + ")",
        _ => Otherwise(shape.Terminal, links),
    };

    private static string Sought(TerminalKind terminal, SpelledKind kind, SpelledLinks links) => terminal switch
    {
        TerminalKind.ElementAt => kind.Index,
        TerminalKind.ElementAtOrDefault => kind.Beyond,
        _ => links.Element("3"),
    };

    private static string Otherwise(TerminalKind terminal, SpelledLinks links) =>
        TerminalForms.TakesPredicate(terminal) ? Predicate(terminal, links) : string.Empty;

    private static string Predicate(TerminalKind terminal, SpelledLinks links)
    {
        var key = links.Key("x");
        var condition = terminal switch
        {
            TerminalKind.AllPredicate => " < 4",
            TerminalKind.LastPredicate or TerminalKind.LastOrDefaultPredicate => " < 5",
            TerminalKind.SinglePredicate or TerminalKind.SingleOrDefaultPredicate => " == 3",
            _ => " > 2",
        };
        links.Locals.Add("term = Trace.Test(" + links.Witness + ", row.NullsTerminal, x => Trace.Pred(\"term\", "
            + key + ", " + key + condition + "))");
        return "term";
    }

    private static string Fold(SpelledLinks links)
    {
        links.Locals.Add("step = Trace.Step(Trace.One(" + links.Witness + "), " + links.Witness
            + ", row.NullsTerminal, (t, x) => Trace.Fold(\"fold\", Trace.Shown(t) + \",\" + Trace.Shown(x), "
            + links.Key("x") + " > 2 ? x : t))");
        return "step";
    }

    private static string Seeded(SpelledKind kind, SpelledLinks links)
    {
        var total = SpelledKind.Of(kind.AccumulatorKey, "t");
        var key = links.Key("x");
        var next = SpelledKind.Of(kind.Accumulator, "unchecked(" + total + " * 3 + " + key + ")");
        var seed = SpelledKind.Of(kind.Accumulator, "1");
        links.Locals.Add("step = Trace.Step(" + seed + ", " + links.Witness
            + ", row.NullsTerminal, (t, x) => Trace.Fold(\"fold\", \"\" + " + total + " + \",\" + " + key + ", "
            + next + "))");
        return "Trace.Seed(" + seed + "), step";
    }

    private static string Selector(SpelledKind kind, SpelledLinks links)
    {
        var total = SpelledKind.Of(kind.AccumulatorKey, "t");
        links.Locals.Add("end = Trace.End(" + SpelledKind.Of(kind.Accumulator, "1")
            + ", row.NullsResult, t => Trace.Fold(\"result\", \"\" + " + total + ", "
            + SpelledKind.Of(kind.Result, total) + "))");
        return "end";
    }

    private static string Keys(SpelledLinks links, string name, string flag)
    {
        var key = links.Key("x");
        links.Locals.Add(name + " = Trace.Make(" + links.Witness + ", " + flag + ", x => Trace.Made(\"" + name + "\", "
            + key + ", " + key + "))");
        return name;
    }
}
