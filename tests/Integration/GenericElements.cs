namespace LinqLite.Integration.Tests;

internal static class GenericElements
{
    private const string Cell = "readonly record struct Cell(int V);";

    public static readonly GenericElement[] All =
    [
        new(
            "int",
            "int",
            ["1", "2", "3", "4", "5", "6"],
            "x => Calls.Tick(x % 2 == 0)",
            "x => Calls.Tick(x + 1)",
            "x => Calls.Tick(x * 3)",
            "x => Calls.Tick(Calls.Names[Calls.N % 3])"),
        new(
            "string",
            "string",
            ["\"a\"", "\"bb\"", "\"ccc\"", "\"dd\"", "\"e\"", "\"ffff\""],
            "x => Calls.Tick(x.Length > 1)",
            "x => Calls.Tick(x.Length > 2 ? x : \"z\")",
            "x => Calls.Tick(x.Length * 3)",
            "x => Calls.Tick(Calls.Names[Calls.N % 3])"),
        new(
            "object",
            "object",
            ["\"a\"", "\"bb\"", "\"ccc\"", "\"dd\"", "\"e\"", "\"ffff\""],
            "x => Calls.Tick(((string)x).Length > 1)",
            "x => Calls.Tick(x)",
            "x => Calls.Tick(((string)x).Length * 3)",
            "x => Calls.Tick(Calls.Names[Calls.N % 3])",
            Covariant: true),
        new(
            "nullable",
            "int?",
            ["1", "null", "3", "4", "5", "null"],
            "x => Calls.Tick(x.HasValue && x.Value > 2)",
            "x => Calls.Tick(x + 1)",
            "x => Calls.Tick(x ?? 7)",
            "x => Calls.Tick(Calls.Names[Calls.N % 3])"),
        new(
            "struct",
            "Cell",
            ["new Cell(1)", "new Cell(2)", "new Cell(3)", "new Cell(4)", "new Cell(5)", "new Cell(6)"],
            "x => Calls.Tick(x.V % 2 == 0)",
            "x => Calls.Tick(new Cell(x.V + 1))",
            "x => Calls.Tick(x.V * 3)",
            "x => Calls.Tick(Calls.Names[Calls.N % 3])",
            Cell),
    ];

    public static GenericElement Named(string name) => All.Single(element => element.Name == name);
}
