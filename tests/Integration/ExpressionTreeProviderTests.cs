using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ExpressionTreeProviderTests
{
    private const string Rows =
        "int[][] rows = { new[] { 1, 2, 3 }, new[] { 4, 5 }, Array.Empty<int>() };\n"
        + "var source = Provider.Over(rows);\n";

    private const string Provider = """
        static class Provider
        {
            public static IQueryable<T> Over<T>(IEnumerable<T> items)
            {
                var queryable = items.AsQueryable();
                return new Strict<T>(queryable.Expression, queryable.Provider);
            }
        }

        sealed class Strict<T>(Expression expression, IQueryProvider inner) : IOrderedQueryable<T>, IQueryProvider
        {
            public Type ElementType => typeof(T);

            public Expression Expression => expression;

            IQueryProvider IQueryable.Provider => this;

            public IQueryable CreateQuery(Expression tree) => throw new NotSupportedException();

            public IQueryable<TElement> CreateQuery<TElement>(Expression tree) =>
                new Strict<TElement>(Guard.Accepted(tree), inner);

            public object? Execute(Expression tree) => inner.Execute(Guard.Accepted(tree));

            public TResult Execute<TResult>(Expression tree) => inner.Execute<TResult>(Guard.Accepted(tree));

            public IEnumerator<T> GetEnumerator() => inner.CreateQuery<T>(expression).GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        sealed class Guard : ExpressionVisitor
        {
            public static Expression Accepted(Expression tree)
            {
                new Guard().Visit(tree);
                return tree;
            }

            protected override Expression VisitMethodCall(MethodCallExpression node)
            {
                var type = node.Method.DeclaringType;
                return type == typeof(Enumerable) || type == typeof(Queryable)
                    ? base.VisitMethodCall(node)
                    : throw new NotSupportedException("unknown method " + type!.Name + "." + node.Method.Name);
            }
        }
        """;

    public static TheoryData<string, string, int> MethodSyntax => new()
    {
        { "Where", "source.Where(r => r.Where(x => x > 1).Count() > 0)", 1 },
        { "Select", "source.Select(r => r.Where(x => x > 1).Select(x => x * 3).Sum())", 1 },
        { "OrderBy", "source.OrderByDescending(r => r.Where(x => x > 1).Count())", 1 },
        { "SelectMany", "source.SelectMany(r => r.Where(x => x > 1).ToList())", 1 },
    };

    public static TheoryData<string, string, int> QuerySyntax => new()
    {
        { "where", "from r in source where r.Where(x => x > 1).Count() > 0 select r", 1 },
        { "let", "from r in source let n = r.Where(x => x > 1).Count() select n", 1 },
        { "orderby", "from r in source orderby r.Where(x => x > 1).Count() descending select r", 1 },
        { "second from", "from r in source from x in r.Where(x => x > 1).ToList() select x", 1 },
        { "select", "from r in source select r.Where(x => x > 1).ToList()", 1 },
        { "group", "from r in source group r.Where(x => x > 1).ToList() by r.Where(x => x > 2).Count() "
            + "into g select g.Key", 2 },
        { "join keys", "from a in source join b in source on a.Where(x => x > 1).Count() "
            + "equals b.Where(x => x > 1).Count() select a.Length + b.Length", 2 },
        { "into", "from r in source select r.Where(x => x > 1).Count() into n where n > 0 select n", 1 },
        { "select of a second from", "from r in source from n in new[] { 1, 2 } "
            + "select r.Where(x => x > n).Count()", 1 },
        { "select of a join", "from a in source join b in source on a.Length equals b.Length "
            + "select a.Where(x => x > 1).Count() + b.Where(x => x > 2).Count()", 2 },
    };

    [Theory]
    [MemberData(nameof(MethodSyntax))]
    [MemberData(nameof(QuerySyntax))]
    public void ProviderThatKnowsOnlySystemLinqAnswersTheSameWithTheGeneratorOn(string name, string query, int chains)
    {
        Assert.NotEmpty(name);
        var source = Program(Rows + "var q = " + query + ";");

        var names = ReportReader.Chains(Harness.Report(source).Report)
            .Where(entry => entry.Chain != "query")
            .Select(entry => entry.Chain)
            .ToArray();

        Assert.Equal(chains, names.Length);
        ExpressionTreePrograms.StaysOnSystemLinq(source, names);
    }

    [Fact]
    public void ProviderCallThatExecutesAtOnceStaysOnSystemLinq() => ExpressionTreePrograms.StaysOnSystemLinq(
        ExpressionTreePrograms.Source(
            Rows + "Console.WriteLine(source.Count(r => r.Where(x => x > 1).Any()));", Provider),
        "Where.Any");

    [Fact]
    public void ProviderQueryOverListRowsStaysOnSystemLinq() => ExpressionTreePrograms.StaysOnSystemLinq(
        Program("List<int>[] rows = { new() { 1, 2 }, new() };\n"
            + "var q = Provider.Over(rows).Where(r => r.Where(x => x > 1).Count() > 0);"),
        "Where.Count");

    [Fact]
    public void ProviderQueryWithoutAnInnerChainIsUnchanged() =>
        ExpressionTreePrograms.StaysOnSystemLinq(Program(Rows + "var q = source.Where(r => r.Length > 0);"));

    [Theory]
    [InlineData("rows.AsQueryable()", true)]
    [InlineData("rows", false)]
    public void SelectClauseIsATreeOverAQueryableAndADelegateOverMemory(string from, bool quoted)
    {
        var source = ExpressionTreePrograms.Source(
            "int[][] rows = { new[] { 1, 2, 3 }, new[] { 4 } };\n"
            + "var q = from r in " + from + " select r.Where(x => x > 1).Count();\n"
            + (quoted ? "Dump.Tree(q.Expression);\n" : string.Empty)
            + "Console.WriteLine(Dump.Value(q));");

        if (quoted)
        {
            ExpressionTreePrograms.StaysOnSystemLinq(source, "Where.Count");
            Assert.Contains("System.Linq.Enumerable.Count", Harness.Run(source).Output, StringComparison.Ordinal);
        }
        else
        {
            ExpressionTreePrograms.IsIntercepted(source, "Where.Count");
        }
    }

    private static string Program(string statements) => ExpressionTreePrograms.Source(
        statements + "\nDump.Tree(q.Expression);\nConsole.WriteLine(Dump.Value(q));", Provider);
}
