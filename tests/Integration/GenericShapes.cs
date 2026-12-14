namespace LinqLite.Integration.Tests;

internal static class GenericShapes
{
    private static readonly (string Name, string Chain, string Argument, bool Second)[] PredicateChains =
    [
        ("where", "a.Where(p)", "p", false),
        ("select", "a.Select(g)", "p", false),
        ("where-select", "a.Where(p).Select(g)", "p", false),
        ("select-select", "a.Select(g).Select(g)", "p", false),
        ("select-where", "a.Select(g).Where(p)", "p", false),
        ("where-select-select-where", "a.Where(p).Select(g).Select(g).Where(p)", "p", false),
        ("to-int-select", "a.Select(i)", "r", false),
        ("second-select", "a.Select(h)", "q", true),
        ("second-select-select", "a.Select(h).Select(k)", "r", true),
        ("second-select-where", "a.Select(h).Where(q)", "q", true),
    ];

    private static readonly (string Name, string Terminal, string Result)[] PredicateTerminals =
    [
        ("countp", "Count", "int"),
        ("any", "Any", "bool"),
        ("all", "All", "bool"),
    ];

    public static readonly GenericShape[] All =
    [
        .. Basic,
        .. PredicateShapes(),
    ];

    private static readonly (string Name, string Method)[] EarlyExitTerminals =
    [
        ("any-plain", "Any"),
        ("first", "First"),
        ("firstordefault", "FirstOrDefault"),
        ("last", "Last"),
        ("lastordefault", "LastOrDefault"),
    ];

    public static readonly GenericShape[] EarlyExit =
    [
        .. from terminal in EarlyExitTerminals
           from chain in PredicateChains
           select new GenericShape(
               chain.Name + "-" + terminal.Name,
               chain.Chain,
               terminal.Method,
               EarlyExitResult(terminal.Method, chain.Argument),
               chain.Second),
    ];

    private static GenericShape[] Basic =>
    [
        .. Leading,
        .. Interleaved,
    ];

    private static GenericShape[] Leading =>
    [
        new("select-count", "a.Select(g)", "Count", "int"),
        new("where-count", "a.Where(p)", "Count", "int"),
        new("where-where-count", "a.Where(p).Where(p)", "Count", "int"),
        new("where-select-count", "a.Where(p).Select(g)", "Count", "int"),
        new("where-where-select-count", "a.Where(p).Where(p).Select(g)", "Count", "int"),
        new("select-select-count", "a.Select(g).Select(g)", "Count", "int"),
        new("where-select-select-count", "a.Where(p).Select(g).Select(g)", "Count", "int"),
        new("select-sum", "a.Select(i)", "Sum", "int"),
        new("where-select-sum", "a.Where(p).Select(i)", "Sum", "int"),
        new("where-where-select-sum", "a.Where(p).Where(p).Select(i)", "Sum", "int"),
        new("select-select-sum", "a.Select(g).Select(i)", "Sum", "int"),
        new("where-select-select-sum", "a.Where(p).Select(g).Select(g).Select(i)", "Sum", "int"),
        new("select-tolist", "a.Select(g)", "ToList", "List<@E>"),
        new("where-tolist", "a.Where(p)", "ToList", "List<@E>"),
        new("where-select-tolist", "a.Where(p).Select(g)", "ToList", "List<@E>"),
        new("where-where-select-tolist", "a.Where(p).Where(p).Select(g)", "ToList", "List<@E>"),
        new("select-select-tolist", "a.Select(g).Select(g)", "ToList", "List<@E>"),
        new("where-select-select-tolist", "a.Where(p).Select(g).Select(g)", "ToList", "List<@E>"),
        new("second-select-count", "a.Select(h)", "Count", "int", true),
        new("second-where-select-tolist", "a.Where(p).Select(h)", "ToList", "List<@U>", true),
        new("second-select-tolist", "a.Select(h)", "ToList", "List<@U>", true),
        new("second-select-select-count", "a.Select(h).Select(k)", "Count", "int", true),
        new("second-select-select-sum", "a.Select(h).Select(k)", "Sum", "int", true),
        new("second-where-select-select-tolist", "a.Where(p).Select(h).Select(k)", "ToList", "List<int>", true),
        new("to-int-select-tolist", "a.Select(i)", "ToList", "List<int>"),
    ];

    private static GenericShape[] Interleaved =>
    [
        new("select-where-count", "a.Select(g).Where(p)", "Count", "int"),
        new("select-where-tolist", "a.Select(g).Where(p)", "ToList", "List<@E>"),
        new("select-where-select-sum", "a.Select(g).Where(p).Select(i)", "Sum", "int"),
        new("select-int-where-sum", "a.Select(i).Where(r)", "Sum", "int"),
        new("select-int-where-where-sum", "a.Select(i).Where(r).Where(r)", "Sum", "int"),
        new("select-where-where-count", "a.Select(g).Where(p).Where(p)", "Count", "int"),
        new("where-select-where-count", "a.Where(p).Select(g).Where(p)", "Count", "int"),
        new("where-select-where-tolist", "a.Where(p).Select(g).Where(p)", "ToList", "List<@E>"),
        new("select-select-where-tolist", "a.Select(g).Select(g).Where(p)", "ToList", "List<@E>"),
        new("select-where-select-where-tolist", "a.Select(g).Where(p).Select(g).Where(p)", "ToList", "List<@E>"),
        new("where-select-where-select-where-sum", "a.Where(p).Select(g).Where(p).Select(i).Where(r)", "Sum", "int"),
        new("second-select-where-count", "a.Select(h).Where(q)", "Count", "int", true),
        new("second-select-where-tolist", "a.Select(h).Where(q)", "ToList", "List<@U>", true),
        new("second-select-where-select-sum", "a.Select(h).Where(q).Select(k)", "Sum", "int", true),
    ];

    private static IEnumerable<GenericShape> PredicateShapes() =>
        from terminal in PredicateTerminals
        from chain in PredicateChains
        select new GenericShape(
            chain.Name + "-" + terminal.Name,
            chain.Chain,
            terminal.Terminal,
            terminal.Result,
            chain.Second,
            chain.Argument);

    public static GenericShape Named(string name) =>
        All.Concat(EarlyExit).Single(shape => shape.Name == name);

    private static string EarlyExitResult(string method, string lastElementArgument)
    {
        var last = lastElementArgument switch { "p" => "@E", "r" => "int", _ => "@U" };
        return method switch
        {
            "Any" => "bool",
            "First" or "Last" => last,
            _ => last == "int" ? last : last + "?",
        };
    }
}
