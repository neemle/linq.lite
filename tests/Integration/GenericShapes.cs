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
    ];

    public static GenericShape Named(string name) => All.Single(shape => shape.Name == name);
}
