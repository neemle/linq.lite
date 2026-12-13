using System.Globalization;

namespace LinqLite.Integration.Tests;

internal static class TraceOps
{
    public static readonly IReadOnlyDictionary<string, (string Code, Func<TraceModel, string> Model)> All =
        new Dictionary<string, (string, Func<TraceModel, string>)>
        {
            ["reset"] = ("Act(() => Trace.Reset())", m => Act(() => m.Reset(null, null, null))),
            ["resetP7"] = ("Act(() => Trace.Reset(predicateThrowsOn: 7))", m => Act(() => m.Reset(7, null, null))),
            ["resetS7"] = ("Act(() => Trace.Reset(selectorThrowsOn: 7))", m => Act(() => m.Reset(null, 7, null))),
            ["resetT1"] = ("Act(() => Trace.Reset(terminalThrowsAt: 1))", m => Act(() => m.Reset(null, null, 1))),
            ["resetT2"] = ("Act(() => Trace.Reset(terminalThrowsAt: 2))", m => Act(() => m.Reset(null, null, 2))),
            ["resetAll"] = ("Act(() => Trace.Reset(7, 7, 2))", m => Act(() => m.Reset(7, 7, 2))),
            ["disarm"] = ("Act(() => Trace.Disarm())", m => Act(m.Disarm)),
            ["round1"] = ("Act(() => Trace.Round = 1)", m => Act(() => m.Round = 1)),
            ["dirty"] = (
                "Act(() => { Trace.Reset(3, 3, 3); Trace.Pred(\"d\", 1, true); Trace.PredT(\"d\", 1, true);"
                + " Trace.Round = 5; Trace.Equality(\"Eq\"); })",
                m => Act(() =>
                {
                    m.Reset(3, 3, 3);
                    m.Predicate("d", 1, true);
                    m.Terminal("d", 1, true);
                    m.Round = 5;
                    m.Equality("Eq");
                })),
            ["eq"] = ("Act(() => Trace.Equality(\"Eq\"))", m => Act(() => m.Equality("Eq"))),
            ["round"] = ("Try(() => Trace.Round)", m => m.Round.ToString(CultureInfo.InvariantCulture)),
            ["pick"] = ("Try(() => Trace.Pick(false, 9))", _ => "9"),
            ["touch"] = ("Try(() => Trace.Touch(\"x\"))", _ => "0"),
            ["pred7"] = ("Try(() => Trace.Pred(\"p\", 7, true))", m => m.Predicate("p", 7, true)),
            ["pred0"] = ("Try(() => Trace.Pred(\"p\", 0, false))", m => m.Predicate("p", 0, false)),
            ["predT7"] = ("Try(() => Trace.PredT(\"t\", 7, true))", m => m.Terminal("t", 7, true)),
            ["predT0"] = ("Try(() => Trace.PredT(\"t\", 0, false))", m => m.Terminal("t", 0, false)),
            ["predKT7"] = ("Try(() => Trace.PredKT(\"kt\", \"s\", 7, true))", m => m.TerminalKeyed("kt", "s", 7, true)),
            ["predKT0"] = (
                "Try(() => Trace.PredKT(\"kt\", \"s\", 0, false))",
                m => m.TerminalKeyed("kt", "s", 0, false)),
            ["map7"] = ("Try(() => Trace.Map(\"m\", 7, 5))", m => m.Map("m", 7, 5)),
            ["map0"] = ("Try(() => Trace.Map(\"m\", 0, 6))", m => m.Map("m", 0, 6)),
            ["predK7"] = (
                "Try(() => Trace.PredK(\"pk\", \"s\", 7, false))",
                m => m.PredicateKeyed("pk", "s", 7, false)),
            ["predK0"] = ("Try(() => Trace.PredK(\"pk\", \"s\", 0, true))", m => m.PredicateKeyed("pk", "s", 0, true)),
            ["mapK7"] = ("Try(() => Trace.MapK(\"mk\", \"s\", 7, 5))", m => m.MapKeyed("mk", "s", 7, 5)),
            ["mapK0"] = ("Try(() => Trace.MapK(\"mk\", \"s\", 0, 6))", m => m.MapKeyed("mk", "s", 0, 6)),
        };

    public static readonly string[] Setups = ["reset", "resetP7", "resetS7", "resetT1", "resetT2", "resetAll"];

    public static readonly string[] Prefixes = ["", "dirty ", "round1 eq "];

    public static readonly string[] Probes =
    [
        "eq", "round", "pick", "touch", "pred7", "pred0", "predT7", "predT0", "predKT7", "predKT0",
        "map7", "map0", "predK7", "predK0", "mapK7", "mapK0",
    ];

    private static string Act(Action action)
    {
        action();
        return string.Empty;
    }
}
