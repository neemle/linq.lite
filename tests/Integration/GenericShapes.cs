namespace LinqLite.Integration.Tests;

internal static class GenericShapes
{
    public static readonly GenericShape[] All =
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

    public static GenericShape Named(string name) => All.Single(shape => shape.Name == name);
}
