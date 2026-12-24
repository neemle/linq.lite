using Xunit;

namespace LinqLite.Integration.Tests;

internal static class ExpressionTreePrograms
{
    private const string Usings =
        "using System;\nusing System.Collections;\nusing System.Collections.Generic;\n"
        + "using System.Linq;\nusing System.Linq.Expressions;\n\n";

    private const string Dump = """
        static class Dump
        {
            public static void Tree(Expression tree)
            {
                Console.WriteLine(tree);
                new Calls().Visit(tree);
            }

            public static string Value(object value)
            {
                if (value is not IEnumerable items)
                {
                    return value.ToString()!;
                }

                var text = "[";
                foreach (var item in items)
                {
                    text += Value(item!) + ";";
                }

                return text + "]";
            }

            private sealed class Calls : ExpressionVisitor
            {
                protected override Expression VisitMethodCall(MethodCallExpression node)
                {
                    Console.WriteLine(node.Method.DeclaringType!.FullName + "." + node.Method.Name);
                    return base.VisitMethodCall(node);
                }
            }
        }
        """;

    public static string Source(string statements, string declarations = "") =>
        Usings + statements + "\n\n" + Dump + "\n" + declarations + "\n";

    public static void StaysOnSystemLinq(string source, params string[] chains)
    {
        var classic = Harness.Classic(source);
        var run = Harness.Report(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Parity.AssertSame(classic, run.Result);
        Assert.Null(run.Result.Failure);
        Assert.Empty(run.Result.GeneratedSources);
        var entries = ReportReader.Chains(run.Report).Where(entry => entry.Chain != "query");
        Assert.Equal(
            chains.Select(chain => ("Refused", "ChainShapeNotSupported", string.Empty, chain)),
            entries.Select(entry => (entry.Outcome, entry.Reason, entry.Link, entry.Chain)));
    }

    public static void IsIntercepted(string source, params string[] chains) =>
        IsIntercepted(source, Harness.Report(source), chains);

    public static void IsIntercepted(string source, ReportRun run, params string[] chains)
    {
        var classic = Harness.Classic(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Parity.AssertSame(classic, run.Result);
        Assert.Null(run.Result.Failure);
        var entries = ReportReader.Chains(run.Report).Where(entry => entry.Chain != "query");
        Assert.Equal(
            chains.Select(chain => ("Intercepted", chain)),
            entries.Select(entry => (entry.Outcome, entry.Chain)));
        ReportAgreementTests.AssertAgreement(source, run);
    }
}
