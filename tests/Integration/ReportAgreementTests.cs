using System.Collections.Immutable;
using System.Text.RegularExpressions;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed partial class ReportAgreementTests
{
    private const string P = "x => T.P(x)";

    private const string F = "x => T.F(x)";

    private static readonly string[] Corpus =
    [
        "Console.WriteLine(a.Where(" + P + ").Select(" + F + ").Sum());",
        "Console.WriteLine(a.Where(" + P + ").Count());",
        "Console.WriteLine(a.Select(" + F + ").Count());",
        "Console.WriteLine(a.Where(" + P + ").Where(x => T.Q(x)).Count());",
        "Console.WriteLine(a.Where(" + P + ").ToList().Count);",
        "Console.WriteLine(a.Where(" + P + ").ToArray().Select(" + F + ").Count());",
        "Console.WriteLine(a.ToArray().Where(" + P + ").Count());",
        "var kept = a.Where(" + P + ").ToArray(); Console.WriteLine(kept.Length);",
        "Console.WriteLine((a.Where(" + P + ")).Count());",
        "Console.WriteLine((a).Where(" + P + ").Count());",
        "Console.WriteLine(a.Where(" + P + ").Distinct().Count());",
        "Console.WriteLine(a.Distinct().Where(" + P + ").Count());",
        "Console.WriteLine(a.Where(" + P + ").Cast<int>().Count());",
        "Console.WriteLine(a.Cast<int>().Where(" + P + ").Count());",
        "foreach (var v in a.Where(" + P + ").Select(" + F + ")) Console.WriteLine(v);",
        "IEnumerable<int> e = a; Console.WriteLine(e.Where(" + P + ").Count());",
        "Console.WriteLine((from x in a where T.P(x) select T.F(x)).Count());",
        "foreach (var v in from x in a select T.F(x)) Console.WriteLine(v);",
        "Console.WriteLine(a.Select(x => new[] { x, x }.Where(y => T.P(y)).Count()).Sum());",
        "Console.WriteLine(a.Where(" + P + ").ToList().Select(" + F + ").Count());",
        "Console.WriteLine(a.Where(" + P + ").Count().ToString());",
        "int[]? n = a; Console.WriteLine(n?.Where(" + P + ").Count());",
        "Console.WriteLine(a.Where(" + P + ")?.Select(" + F + ")?.Count());",
        "int[]? n = a; Console.WriteLine((n?.Where(" + P + "))!.Count());",
        "Console.WriteLine(a.Where((x, i) => T.P(x) && i >= 0).Count());",
        "Console.WriteLine(a.Select(x => (long)T.F(x)).Sum());",
        "Console.WriteLine(Enumerable.Where(a, " + P + ").Count());",
        "Console.WriteLine(Enumerable.Range(1, 4).Where(" + P + ").Count());",
        "Console.WriteLine((Enumerable.Range(1, 4)).Sum());",
        "Console.WriteLine(Enumerable.Range(1, 4).Distinct().Where(" + P + ").Count());",
        "Console.WriteLine(Enumerable.Count(a.Where(" + P + ")));",
        "Console.WriteLine(Enumerable.Sum(source: Enumerable.Select(selector: " + F + ", source: a)));",
        "Console.WriteLine(Enumerable.Count(H.Keep(a.Where(" + P + "))));",
    ];

    public static TheoryData<string> Statements => [.. Corpus];

    [Theory]
    [MemberData(nameof(Statements))]
    public void EntryIsInterceptedExactlyWhenAnInterceptorExistsAtItsLocation(string statement) =>
        AssertAgreement(ChainPrograms.Wrap(ChainPrograms.Array(3), statement));

    [Fact]
    public void WholeCorpusInOneProgramAgrees() =>
        AssertAgreement(ChainPrograms.Wrap(ChainPrograms.Array(3),
            string.Join("\n", Corpus.Select(statement => "{ " + statement + " }"))));

    [Theory]
    [InlineData(
        "Console.WriteLine(a.Where(" + P + ").ToArray().Select(" + F + ").Count());",
        2,
        "Where.ToArray,Select.Count")]
    [InlineData("Console.WriteLine(a.ToArray().Where(" + P + ").Count());", 2, "Where.Count")]
    [InlineData("var kept = a.Where(" + P + ").ToArray();", 1, "Where.ToArray")]
    public void ChainThroughToArrayIsSplitThereAndEachPartHasItsOwnOutcome(string statement, int entries,
        string intercepted)
    {
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), statement));
        var chains = ReportReader.Chains(run.Report);

        Assert.Equal(entries, chains.Length);
        var found = chains.Where(chain => chain.Outcome == "Intercepted").Select(chain => chain.Chain);
        Assert.Equal(intercepted.Length == 0 ? [] : intercepted.Split(','), found);
        Assert.All(chains.Where(chain => chain.Outcome == "Refused"),
            chain => Assert.Equal("LinkOutsideUnitTable", chain.Reason));
    }

    internal static void AssertAgreement(string source) => AssertAgreement(source, Harness.Report(source));

    // For a caller that already holds the report run of this source: there is no second report run.
    internal static void AssertAgreement(string source, ReportRun run)
    {
        var interceptors = Interceptors(run.Result.GeneratedSources);
        var sites = Harness.CallSites(source);
        var entries = run.Report.Where(d => d.Id != ReportDescriptors.SummaryId).ToList();

        Assert.NotEmpty(entries);
        foreach (var entry in entries)
        {
            var site = sites.SingleOrDefault(candidate => candidate.Span == entry.Location.SourceSpan);
            var exists = site is not null && interceptors.Contains(site.Data);
            Assert.Equal(exists, entry.Id == ReportDescriptors.InterceptedId);
        }

        var intercepted = entries.Where(entry => entry.Id == ReportDescriptors.InterceptedId).ToList();
        var links = intercepted.Sum(entry =>
            entry.Properties[ReportDescriptors.ChainProperty]!.Split('.').Length);
        // The call that makes a generated root is no link of the entry: it is taken with the chain that starts at it.
        var starts = intercepted.Select(entry => Start(source, entry.Location.SourceSpan.Start)).ToHashSet();
        var roots = sites
            .Where(site => RootPattern().IsMatch(source.Substring(site.Span.Start, site.Span.Length))
                && starts.Contains(site.Span.Start))
            .ToList();
        Assert.All(roots, site => Assert.Contains(site.Data, interceptors));
        Assert.Equal(links + roots.Count, interceptors.Count);
    }

    private static int Start(string source, int at)
    {
        while (source[at] == '(')
        {
            at++;
        }

        return at;
    }

    private static ImmutableHashSet<string> Interceptors(ImmutableArray<string> generated) =>
        [.. generated.SelectMany(text => DataPattern().Matches(text)).Select(match => match.Groups[1].Value)];

    [GeneratedRegex("InterceptsLocation\\(\\d+, \"([^\"]+)\"\\)")]
    private static partial Regex DataPattern();

    [GeneratedRegex("^Enumerable\\.(Range|Repeat)\\([^()]*\\)$")]
    private static partial Regex RootPattern();
}
