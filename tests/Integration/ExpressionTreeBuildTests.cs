using System.Text.Json;
using System.Text.RegularExpressions;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed partial class ExpressionTreeBuildTests
{
    private const string Consumer = """
        using System.Linq.Expressions;
        int[] data = [1, 2, 3];
        Expression<Func<int[], int>> count = v => v.Where(x => x > 1).Count();
        LambdaExpression sum = (int[] v) => v.Select(x => x * 3).Sum();
        var query = from r in new[] { data }.AsQueryable() select r.Where(x => x > 1).ToList();
        Console.WriteLine(count);
        Console.WriteLine(sum);
        Console.WriteLine(query.Expression);
        Console.WriteLine(data.Where(x => x > 1).Count());
        """;

    public static TheoryData<string> BrokenTrees =>
    [
        "Expression<int> e = (int[] v) => v.Where(x => x > 1).Count();",
        "Expression<Func<int[], string>> e = v => v.Where(x => x > 1).Count();",
        "Expression<Missing> e = v => v.Where(x => x > 1).Count();",
        "var e = v => v.Where(x => x > 1).Count();",
        "LambdaExpression e = v => v.Where(x => x > 1).Count();",
        "Expression<Func<int[], int>> e = v => { return v.Where(x => x > 1).Count(); };",
    ];

    [Fact]
    public void ConsumerBuildWithChainsInTreesIsCleanWithTheGeneratorOffAndOn()
    {
        var off = ConsumerBuild.Run(Consumer, "-p:LinqLiteEnabled=false");
        var on = ConsumerBuild.Run(Consumer);

        Assert.True(off.ExitCode == 0, off.BuildLog);
        Assert.True(on.ExitCode == 0, on.BuildLog);
        Assert.Contains("0 Warning(s)", off.BuildLog, StringComparison.Ordinal);
        Assert.Contains("0 Warning(s)", on.BuildLog, StringComparison.Ordinal);
        Assert.Equal(off.Output, on.Output);
        var plain = ConsumerBuild.Run(Consumer, "-p:LinqLiteQueryRewrite=false");
        Assert.True(plain.ExitCode == 0, plain.BuildLog);
        Assert.Contains("0 Warning(s)", plain.BuildLog, StringComparison.Ordinal);
        Assert.Equal(off.Output, plain.Output);
        (string, string)[] chains =
        [
            ("data.Where(x => x > 1).Count()", "Intercepted Where.Count"),
            ("v.Where(x => x > 1).Count()", "Refused [ChainShapeNotSupported] Where.Count"),
            ("v.Select(x => x * 3).Sum()", "Refused [ChainShapeNotSupported] Select.Sum"),
            ("r.Where(x => x > 1).ToList()", "Refused [ChainShapeNotSupported] Where.ToList"),
        ];
        Assert.Equal(
            Ordered(chains.Append(("from r in new[] { data }.AsQueryable() select r.Where(x => x > 1).ToList()",
                "Refused [QuerySyntax] query"))),
            Ordered(Reported(plain.ErrorLog, Consumer)));
        // With the query step on, a query is reported as its method chain is, and a Queryable chain is not.
        Assert.Equal(Ordered(chains), Ordered(Reported(on.ErrorLog, Consumer)));
        Assert.Subset(
            new HashSet<string>
            {
                ReportDescriptors.InterceptedId, ReportDescriptors.RefusedId, ReportDescriptors.SummaryId,
            },
            ReportRule().Matches(on.ErrorLog).Select(match => match.Groups[1].Value).ToHashSet());
    }

    [Theory]
    [MemberData(nameof(BrokenTrees))]
    public void TreeThatDoesNotCompileGivesOnlyTheErrorsOfTheCompiler(string statement)
    {
        var source = ExpressionTreePrograms.Source(statement);

        var classic = Harness.Classic(source);
        var run = Harness.Report(source);

        Assert.NotEmpty(classic.Diagnostics);
        Assert.Equal(Text(classic), Text(run.Result));
    }

    private static IEnumerable<string> Text(HarnessResult result) =>
        result.Diagnostics.Select(diagnostic => diagnostic.ToString()).Order(StringComparer.Ordinal);

    private static IEnumerable<(string, string)> Ordered(IEnumerable<(string Site, string Message)> entries) =>
        entries.OrderBy(entry => entry.Site, StringComparer.Ordinal);

    private static List<(string, string)> Reported(string log, string program)
    {
        var lines = program.Split('\n');
        using var document = JsonDocument.Parse(log);
        return
        [
            .. document.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray()
                .Where(result => result.GetProperty("ruleId").GetString()!.StartsWith("LQL", StringComparison.Ordinal))
                .Where(result => result.TryGetProperty("locations", out _))
                .Select(result => (Site(lines, result), result.GetProperty("message").GetString()!)),
        ];
    }

    private static string Site(string[] lines, JsonElement result)
    {
        var region = result.GetProperty("locations")[0].GetProperty("resultFile").GetProperty("region");
        var start = region.GetProperty("startColumn").GetInt32();
        var length = region.GetProperty("endColumn").GetInt32() - start;
        Assert.Equal(region.GetProperty("startLine").GetInt32(), region.GetProperty("endLine").GetInt32());
        return lines[region.GetProperty("startLine").GetInt32() - 1].Substring(start - 1, length);
    }

    [GeneratedRegex("\"ruleId\": \"(LQL[0-9]+)\"")]
    private static partial Regex ReportRule();
}
