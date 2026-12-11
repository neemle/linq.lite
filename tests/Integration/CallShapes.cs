using Xunit;

namespace LinqLite.Integration.Tests;

internal static class CallShapes
{
    private const string None = "";

    private const string Variables = "Func<int, bool> p = x => T.P(x);\nFunc<int, int> f = x => T.F(x);";

    private const string GroupVariables = "Func<int, bool> p = T.P;\nFunc<int, int> f = T.F;";

    private const string Fields =
        "private static readonly Func<int, bool> Keep = x => T.P(x);\n"
        + "private static readonly Func<int, int> Map = x => T.F(x);";

    private const string Instance = "private bool Odd(int x) => T.P(x);\nprivate int Triple(int x) => T.F(x);";

    private const string Local = "bool Odd(int x) => T.P(x);\nint Triple(int x) => T.F(x);";

    private const string StaticLocal = "static bool Odd(int x) => T.P(x);\nstatic int Triple(int x) => T.F(x);";

    public static readonly CallShape[] All =
    [
        new("lambda", None, None, "x => T.P(x)", "x => T.F(x)", true),
        new("static-group", None, None, "T.P", "T.F", true),
        new("variable", None, Variables, "p", "f", true),
        new("variable-of-group", None, GroupVariables, "p", "f", true),
        new("field", Fields, None, "Keep", "Map", true),
        new("parameter", None, None, "pp", "ff", true),
        new("capturing", None, None, "x => T.P(x + bias)", "x => T.F(x + bias)", false),
        new("this-capture", None, None, "x => T.P(x + Bias)", "x => T.F(x + Bias)", false),
        new("instance-group", Instance, None, "Odd", "Triple", false),
        new("local-function-group", None, Local, "Odd", "Triple", false),
        new("static-local-function-group", None, StaticLocal, "Odd", "Triple", true),
    ];

    public static TheoryData<string> Names => [.. All.Select(shape => shape.Name)];

    public static CallShape Named(string name) => All.Single(shape => shape.Name == name);
}
