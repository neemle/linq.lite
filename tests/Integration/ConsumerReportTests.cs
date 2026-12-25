using System.Diagnostics;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ConsumerReportTests
{
    private const string Program = """
        int[] a = [1, 2, 3, 4, 5];
        Console.WriteLine(a.Where(x => x % 2 == 1).Select(x => x * 3).Sum());
        Console.WriteLine(a.Where(x => x > 1).Where(x => x < 5).Count());
        IEnumerable<int> e = a;
        Console.WriteLine(e.Where(x => x > 1).Count());
        Console.WriteLine(a.Where(x => x > 1).Cast<int>().Count());
        foreach (var v in a.Where(x => x > 1).Select(x => x * 2)) Console.WriteLine(v);
        Console.WriteLine((from x in a where x > 1 select x * 2).Count());
        // The query above is taken by the query step; a hidden line has no place it can be recorded at.
        #line hidden
        Console.WriteLine((from x in a where x > 2 select x).Count());
        #line default
        """;

    private static int Count(string log, string id) =>
        log.Split('\n').Count(line => line.Contains("\"ruleId\": \"" + id + "\"", StringComparison.Ordinal));

    [Fact]
    public void ConsumerBuildWithTheReportEnabledStaysGreenUnderWarningsAsErrorsAndListsEveryChain()
    {
        var result = ConsumerBuild.Run(Program);

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("0 Warning(s)", result.BuildLog, StringComparison.Ordinal);
        Assert.Equal(3, Count(result.ErrorLog, ReportDescriptors.InterceptedId));
        Assert.Equal(5, Count(result.ErrorLog, ReportDescriptors.RefusedId));
        Assert.Equal(1, Count(result.ErrorLog, ReportDescriptors.SummaryId));
        Assert.Equal(2, result.ErrorLog.Split('\n')
            .Count(line => line.Contains("Refused [RootTypeNotSupported]", StringComparison.Ordinal)));
        foreach (var reason in new[] { "LinkOutsideUnitTable", "NoTerminal", "QuerySyntax" })
        {
            Assert.Equal(1, result.ErrorLog.Split('\n')
                .Count(line => line.Contains("Refused [" + reason + "]", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void ErrorLogOfTheConsumerBuildIsCountedByGrepOnOneFile()
    {
        var result = ConsumerBuild.Run(Program);
        var directory = Directory.CreateTempSubdirectory("linqlite-report-").FullName;
        var path = Path.Join(directory, "report.sarif");
        File.WriteAllText(path, result.ErrorLog);
        try
        {
            Assert.Equal("3", Grep("\"ruleId\": \"LQL0001\"", path));
            Assert.Equal("5", Grep("\"ruleId\": \"LQL0002\"", path));
            Assert.Equal("1", Grep("Refused \\[NoTerminal\\]", path));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ReportIsHiddenByDefaultAndTheGeneratedFilesAreTheSameWithOrWithoutIt()
    {
        var shown = ConsumerBuild.Run(Program);
        var hidden = ConsumerBuild.Run(Program, "-p:ReportOn=false");

        Assert.True(hidden.ExitCode == 0, hidden.BuildLog);
        Assert.Equal(0, Count(hidden.ErrorLog, ReportDescriptors.InterceptedId)
            + Count(hidden.ErrorLog, ReportDescriptors.RefusedId)
            + Count(hidden.ErrorLog, ReportDescriptors.SummaryId));
        Assert.NotEmpty(shown.GeneratedFiles);
        Assert.Equal(shown.GeneratedFiles.Order(StringComparer.Ordinal),
            hidden.GeneratedFiles.Order(StringComparer.Ordinal));
        Assert.Equal(shown.Output, hidden.Output);
    }

    private static string Grep(string pattern, string path)
    {
        var start = new ProcessStartInfo("grep", ["-c", pattern, path]) { RedirectStandardOutput = true };
        using var process = Process.Start(start)!;
        var text = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return text;
    }

    // Review provenance: LINQ-349, FULL pass, round 1.
    [Fact]
    public void GlobalAnalyzerConfigEnablesTheReport()
    {
        const string program = """
            using System;
            using System.Linq;

            Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());
            """;

        var result = ConsumerBuild.Run(program);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("\"ruleId\": \"LQL0001\"", result.ErrorLog,
            StringComparison.Ordinal);
        Assert.Contains("\"ruleId\": \"LQL0003\"", result.ErrorLog,
            StringComparison.Ordinal);
    }
}
