using System.Collections.Immutable;
using System.Reflection.Metadata;
using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// A query walked as the chain of its lowered calls when the patch step is on (LINQ-512).
public sealed class QueryFrontEndTests
{
    private const string Members = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public static class Program
        {
            private static readonly int[] a = { 1, 2, 3, 4 };

            private static readonly int[] b = { 2, 3 };

            private static readonly List<int> list = new() { 1, 2, 3 };

            private static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }

            private static int F(int x) { Console.WriteLine("f" + x); return x * 3; }

            private static void Each(IEnumerable<int> all) { foreach (var one in all) { Console.WriteLine(one); } }

            public static void Main()
            {
        """;

    private static readonly Dictionary<string, string> Rewriting = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteQueryRewrite"] = "true",
    };

    public static TheoryData<string, string, int> Taken => new()
    {
        { "(from x in a where P(x) select x).Count()", "a.Where(x => P(x)).Count()", 1 },
        { "(from x in a where P(x) select F(x)).Sum()", "a.Where(x => P(x)).Select(x => F(x)).Sum()", 2 },
        { "(from x in a where x > 1 where P(x) select x).Count()", "a.Where(x => x > 1).Where(x => P(x)).Count()", 2 },
        { "(from x in a.Where(x => x > 1) where P(x) select x).Count()", "a.Where(x => x > 1).Where(x => P(x)).Count()",
            1 },
        { "(from x in a where P(x) select x).Select(x => F(x)).Sum()", "a.Where(x => P(x)).Select(x => F(x)).Sum()",
            1 },
        { "(from x in list where P(x) select F(x)).ToList().Count", "list.Where(x => P(x)).Select(x => F(x)).ToList()"
            + ".Count", 2 },
        { "(from x in a select F(x) into y where P(y) select y).Count()", "a.Select(x => F(x)).Where(y => P(y))"
            + ".Count()", 2 },
    };

    [Theory]
    [MemberData(nameof(Taken))]
    public void AQueryIsPlannedAsItsMethodChain(string query, string twin, int clauses)
    {
        var walked = Planned(query, queries: true);
        var written = Planned(twin, queries: false);

        Assert.NotNull(walked);
        Assert.Equal(Stripped(written!), Stripped(walked));
        Assert.Equal(clauses, walked.Stages.Count(stage => stage.Location.Kind == SiteKind.QueryClause));
        var run = Harness.Report(Program("Console.WriteLine(" + query + ");"), Rewriting);
        Assert.Contains(ReportReader.Chains(run.Report), item => item.Outcome == nameof(ChainOutcome.Intercepted));
        Assert.Equal(clauses,
            run.Result.GeneratedSources.Sum(text => text.Split("[QuerySiteAttribute(").Length - 1));
    }

    [Theory]
    [MemberData(nameof(Taken))]
    public void WithoutThePatchStepATakenQueryAnswersAsSystemLinq(string query, string twin, int clauses)
    {
        Assert.NotEmpty(twin);
        Assert.True(clauses > 0);
        foreach (var source in new[] { query, query.Replace("P(x)", "P(x / (x - 3))", StringComparison.Ordinal) })
        {
            AssertUnpatched("Console.WriteLine(" + source + ");");
        }
    }

    [Theory]
    [InlineData("int[] none = Array.Empty<int>(); Console.WriteLine((from x in none where P(x) select x).Count());")]
    [InlineData("int[] none = null!; Console.WriteLine((from x in none where P(x) select F(x)).Sum());")]
    [InlineData("List<int> none = null!; Console.WriteLine((from x in none where P(x) select x).Count());")]
    public void WithoutThePatchStepAnEmptyAndANullSourceAnswerAsSystemLinq(string statement)
    {
        AssertUnpatched(statement);
    }

    [Theory]
    [InlineData("Console.WriteLine((from x in a where P(x) select x).Count());")]
    [InlineData("Console.WriteLine((from x in a where P(x) select F(x)).Sum());")]
    public void TheRecordOfAClauseNamesTheSequencePointOfItsLambda(string statement)
    {
        var compilation = QuerySites.Encoded((CSharpCompilation)Harness.Compiled([Program(statement)]).Output);
        var tree = compilation.SyntaxTrees.Single();
        var plan = Planned(compilation, compilation.GetSemanticModel(tree), queries: true)!;
        var (_, symbols) = QuerySites.Emitted(compilation);
        using var provider = MetadataReaderProvider.FromPortablePdbImage(ImmutableArray.Create(symbols!));
        var pdb = provider.GetMetadataReader();

        foreach (var stage in plan.Stages)
        {
            var fields = stage.Location.Data.Split(';');
            Assert.Equal(8, fields.Length);
            Assert.Contains(pdb.Documents, handle =>
                Convert.ToHexStringLower(pdb.GetBlobBytes(pdb.GetDocument(handle).Hash)) == fields[5]);
            Assert.Contains(pdb.MethodDebugInformation, handle =>
            {
                var information = pdb.GetMethodDebugInformation(handle);
                return !information.SequencePointsBlob.IsNil && information.GetSequencePoints().Any(point =>
                    !point.IsHidden && point.StartLine == int.Parse(fields[6])
                    && point.StartColumn == int.Parse(fields[7]));
            });
        }
    }

    // The front end takes where and select clauses alone, also where the method of another clause is taken.
    [Theory]
    [InlineData("(from x in a from y in b select x + y).Count()", "a.SelectMany(x => b, (x, y) => x + y).Count()",
        "SelectMany")]
    [InlineData("(from x in a join y in b on x equals y select x).Count()",
        "a.Join(b, x => x, y => y, (x, y) => x).Count()", "Join")]
    [InlineData("(from x in a orderby x select x).Count()", "a.OrderBy(x => x).Count()", "OrderBy")]
    [InlineData("(from x in a group x by x % 2).Count()", "a.GroupBy(x => x % 2).Count()", "GroupBy")]
    public void AQueryOfAClauseTheFrontEndDoesNotTakeIsRefusedWhereItsMethodChainIsTaken(
        string query, string twin, string link)
    {
        var walked = Harness.Report(Program(query + ";"), Rewriting);

        Assert.Contains(("LinkOutsideUnitTable", link),
            ReportReader.Chains(walked.Report).Select(item => (item.Reason, item.Link)));
        Assert.DoesNotContain(walked.Result.GeneratedSources,
            text => text.Contains("QuerySite", StringComparison.Ordinal));
        Assert.Equal((string.Empty, string.Empty), Assert.Single(Entries(twin + ";", Rewriting)));
    }

    [Theory]
    [InlineData("(from x in a group x by x % 2).Count()", "a.Append(1).GroupBy(x => x % 2).Count()",
        "LinkOutsideUnitTable", "GroupBy")]
    [InlineData("Each(from x in a where P(x) select x)", "Each(a.Where(x => P(x)))", "NoTerminal", "")]
    public void AQueryIsRefusedAsItsMethodChain(string query, string twin, string reason, string link)
    {
        var walked = Entries(query + ";", Rewriting);
        var written = Entries(twin + ";", Rewriting);

        Assert.Contains((reason, link), walked);
        Assert.Contains((reason, link), written);
    }

    [Theory]
    [InlineData("(from int x in a where P(x) select x).Count()", "Cast")]
    [InlineData("(from x in a let y = x * 2 where y > 2 select y).Count()", "Select")]
    [InlineData("(from x in a orderby x select x).Count()", "OrderBy")]
    public void AClauseOutsideTheFirstScopeIsRefusedByItsLoweredMethod(string query, string link)
    {
        Assert.Contains(("LinkOutsideUnitTable", link), Entries("Console.WriteLine(" + query + ");", Rewriting));
    }

    [Theory]
    [InlineData("#line 100 \"Other.cs\"\nConsole.WriteLine((from x in a where P(x) select x).Count());")]
    [InlineData("#line hidden\nConsole.WriteLine((from x in a where P(x) select x).Count());")]
    public void AQueryOfAHiddenLineOrOfAnotherFileStaysRefused(string statement)
    {
        Assert.Contains(("QuerySyntax", string.Empty), Entries(statement, Rewriting));
    }

    [Fact]
    public void AQueryBehindALineDirectiveOfItsOwnFileIsRecordedAtThePositionThePdbStates()
    {
        var statement = "#line 100\nConsole.WriteLine((from x in a where P(x) select x).Count());";
        var compilation = QuerySites.Encoded((CSharpCompilation)Harness.Compiled([Program(statement)]).Output);
        var tree = compilation.SyntaxTrees.Single();

        var plan = Planned(compilation, compilation.GetSemanticModel(tree), queries: true)!;

        Assert.Equal("100", Assert.Single(plan.Stages).Location.Data.Split(';')[6]);
    }

    [Fact]
    public void AQueryOfAGenericSiteStaysRefused()
    {
        var source = Program("Console.WriteLine(Count(a));")
            + "\npublic static class Other { public static int Count<T>(T[] all) => "
            + "(from x in all where x != null select x).Count(); }";
        source = source.Replace("Console.WriteLine(Count(a));", "Console.WriteLine(Other.Count(a));",
            StringComparison.Ordinal);

        var run = Harness.Report(source, Rewriting);

        Assert.Contains(ReportReader.Chains(run.Report), item => item.Reason == nameof(RefusalReason.QuerySyntax));
        Assert.DoesNotContain(run.Result.GeneratedSources,
            text => text.Contains("QuerySite", StringComparison.Ordinal));
    }

    [Fact]
    public void AQueryableQueryHasNoEntry()
    {
        var statement = "IQueryable<int> q = a.AsQueryable(); "
            + "Console.WriteLine((from x in q where x > 1 select x).Count());";

        Assert.Empty(Entries(statement, Rewriting));
    }

    [Fact]
    public void AQueryInsideAnExpressionTreeStaysRefused()
    {
        var statement = "System.Linq.Expressions.Expression<Func<int[], int>> tree = "
            + "v => (from x in v where x > 1 select x).Count(); Console.WriteLine(tree.Compile()(a));";

        var run = Harness.Report(Program(statement), Rewriting);

        var item = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(nameof(ChainOutcome.Refused), item.Outcome);
        Assert.Equal(nameof(RefusalReason.ChainShapeNotSupported), item.Reason);
        Assert.DoesNotContain(run.Result.GeneratedSources,
            text => text.Contains("QuerySite", StringComparison.Ordinal));
        AssertUnpatched(statement);
    }

    [Fact]
    public void AQueryOfADuplicatedTreeStaysRefused()
    {
        const string twin = """
            using System.Linq;

            file static class Twin
            {
                public static int Run(int[] a) => (from x in a where x > 1 select x).Count();
            }
            """;

        var run = Harness.Report([Program("Console.WriteLine(a.Length);"), twin, twin], Rewriting);

        var items = ReportReader.Chains(run.Report).ToList();
        Assert.Equal(2, items.Count);
        Assert.All(items, item => Assert.Equal(nameof(RefusalReason.QuerySyntax), item.Reason));
        Assert.DoesNotContain(run.Result.GeneratedSources,
            text => text.Contains("QuerySite", StringComparison.Ordinal));
    }

    [Fact]
    public void WithTheSwitchOffNothingOfTheOutputChanges()
    {
        var source = Program("Console.WriteLine((from x in a where P(x) select F(x)).Sum());");
        var off = new Dictionary<string, string>(Rewriting) { ["LinqLiteQueryRewrite"] = "false" };

        var absent = Harness.Report(source);
        var switched = Harness.Report(source, off);

        Assert.Equal(absent.Result.GeneratedSources, switched.Result.GeneratedSources);
        Assert.Equal(ReportReader.Chains(absent.Report), ReportReader.Chains(switched.Report));
        Assert.Contains(ReportReader.Chains(switched.Report),
            item => item.Reason == nameof(RefusalReason.QuerySyntax));
    }

    // MSBuild shows no key container a source names, and the patch step could not sign the assembly again.
    [Theory]
    [InlineData("", true)]
    [InlineData("[assembly: System.Reflection.AssemblyDelaySign(true)]", false)]
    public void AQueryIsNotTakenWhereASourceNamesAKeyContainer(string delayed, bool left)
    {
        var source = Program("Console.WriteLine((from x in a where P(x) select F(x)).Sum());").Replace(
            "public static class Program",
            "[assembly: System.Reflection.AssemblyKeyName(\"held\")]\n" + delayed + "\npublic static class Program",
            StringComparison.Ordinal);

        var run = Harness.Report(source, Rewriting);

        Assert.Equal(left, ReportReader.Chains(run.Report)
            .Any(item => item.Reason == nameof(RefusalReason.QuerySyntax)));
        Assert.Equal(!left, run.Result.GeneratedSources
            .Any(text => text.Contains("QuerySite", StringComparison.Ordinal)));
    }

    private static void AssertUnpatched(string statement)
    {
        var source = Program(statement);

        Parity.AssertSame(Harness.Classic(source), Harness.Run(source, Rewriting));
    }

    private static string Program(string statement) => Members + "\n        " + statement + "\n    }\n}\n";

    private static List<(string Reason, string Link)> Entries(
        string statement,
        IReadOnlyDictionary<string, string> properties) =>
        [.. ReportReader.Chains(Harness.Report(Program(statement), properties).Report)
            .Select(item => (item.Reason, item.Link))];

    private static ChainPlan? Planned(string expression, bool queries)
    {
        var compilation = Harness.Compiled([Program("Console.WriteLine(" + expression + ");")]).Output;
        return Planned(compilation, compilation.GetSemanticModel(compilation.SyntaxTrees.Single()), queries);
    }

    // The plan of the chain that ends at the outermost call of a terminal name in Main.
    private static ChainPlan? Planned(Compilation compilation, SemanticModel model, bool queries)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var main = compilation.SyntaxTrees.Single().GetRoot(cancellation).DescendantNodes()
            .OfType<MethodDeclarationSyntax>().Single(method => method.Identifier.Text == "Main");
        var end = main.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(call => LinkName.Of(call) is "Count" or "Sum" or "ToList");
        var walk = ChainWalk.Of(model, end, cancellation, queries);
        return PlanBuilder.Build(model, walk, cancellation);
    }

    private static ChainPlan Stripped(ChainPlan plan)
    {
        var nowhere = new Emit.Location(1, string.Empty, string.Empty);
        return plan with
        {
            Stages = [.. plan.Stages.Select(stage => stage with { Location = nowhere })],
            Terminal = plan.Terminal with { Location = nowhere },
        };
    }
}
