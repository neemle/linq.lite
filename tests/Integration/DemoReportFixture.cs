namespace LinqLite.Integration.Tests;

internal static class DemoReportFixture
{
    private const string Rows = "new(OperatorKind.Where), new(OperatorKind.WhereIndexed), new(TerminalKind.Count), "
        + "new(TerminalKind.CountPredicate), new(TerminalKind.Sum), new(TerminalKind.SumSelector), "
        + "new(TerminalKind.Aggregate), new(TerminalKind.AggregateSeed)";

    public static string Root(string source, string expected)
    {
        var root = Directory.CreateTempSubdirectory("demo-report").FullName;
        Write(root, "src/Emit/UnitRows.cs", Rows);
        Write(root, "samples/Demo/Scenarios.cs", source);
        Write(root, "samples/Demo/expected.txt", expected);
        return root;
    }

    public static string Sarif(IEnumerable<(string Rule, string File, int Line)> results)
    {
        var entries = results.Select(result =>
            $$"""
            {
              "ruleId": "{{result.Rule}}",
              "locations": [ {
                  "uri": "file:///src/samples/Demo/{{result.File}}",
                  "startLine": {{result.Line}},
              } ]
            },
            """);
        return "{ \"results\": [\n" + string.Join('\n', entries) + "\n] }\n";
    }

    public static void Write(string root, string path, string content)
    {
        var file = Path.Join(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }
}
