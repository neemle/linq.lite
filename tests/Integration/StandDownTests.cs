using System.Xml.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// With the size-optimised System.Linq on, every intercepted call is System.Linq's own call (LINQ-175, D6 point 3).
public sealed class StandDownTests
{
    private const string Test = "Mode.IsSizeOptimized";

    private static readonly string[] ClosedHeads =
    [
        "a.Where(p)", "list.Select(s)", "a.Where(p).Select(s)", "a.Skip(1)", "list.Take(2)", "a.Where(p).Skip(1)",
        "list.Append(4)", "a.Prepend(0)", "a.Where(q)", "list.Select(t)", "a.Where(q).Select(s)", "a.Concat(list)",
    ];

    private static readonly string[] OpenHeads =
    [
        "a.Where(p)", "a.Select(s)", "list.Where(p).Select(s).Where(p)", "list.Where(p).Where(p)", "a.Skip(1)",
        "a.Select(s).Take(2)",
    ];

    private static readonly string[] AnyElement =
    [
        "Count()", "Count(p)", "ToList()", "ToArray()", "Any()", "Any(p)", "All(p)", "First()", "First(p)",
        "FirstOrDefault()", "FirstOrDefault(p)", "Last()", "Last(p)", "LastOrDefault()", "LastOrDefault(p)",
        "Single()", "Single(p)", "SingleOrDefault()", "SingleOrDefault(p)", "ElementAt(1)", "ElementAtOrDefault(1)",
        "Contains(v)", "Aggregate(f)", "Aggregate(0L, (n, _) => n + 1)",
        "Aggregate(0L, (n, _) => n + 1, n => n.ToString())",
    ];

    private static readonly string[] IntElement = [.. AnyElement, "Sum()", "Min()", "Max()"];

    [Fact]
    public void EveryInterceptorFirstMakesTheCallItReplacesWhenTheSwitchIsOn()
    {
        var run = Harness.Generate([Program()]);

        Assert.Empty(run.Output.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
        var reached = new HashSet<(string, int)>();
        var interceptors = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        foreach (var (call, interceptor, model) in Intercepted(run))
        {
            var target = Target(run, interceptor);
            var replaced = (IMethodSymbol)model.GetSymbolInfo(call, TestContext.Current.CancellationToken).Symbol!;

            Assert.Equal(replaced.ReducedFrom!.OriginalDefinition, target.OriginalDefinition,
                SymbolEqualityComparer.Default);
            Assert.Equal(Types(interceptor), Types(target), SymbolEqualityComparer.Default);
            reached.Add((target.Name, target.Parameters.Length));
            interceptors.Add(interceptor);
        }

        Assert.Empty(Expected().Except(reached));
        Assert.Equal(GeneratedShapes.Locations(run.Sources).Length, Intercepted(run).Count());
        Assert.Contains(interceptors, method => method.IsGenericMethod && method.Name.StartsWith("Select"));
        Assert.Contains(interceptors, method => method.Name.StartsWith("Where") && Indexed(method));
        Assert.Contains(interceptors, method => method.Name.StartsWith("Select") && Indexed(method));
    }

    [Fact]
    public void EveryDocumentReadsTheSwitchThroughAPropertyTheTrimmersSubstitute()
    {
        var run = Harness.Generate([Program()]);

        var switches = run.Output.GetSymbolsWithName("IsSizeOptimized", SymbolFilter.Member,
            TestContext.Current.CancellationToken).Cast<IPropertySymbol>().ToList();

        Assert.Equal(run.Sources.Length, switches.Count);
        Assert.All(switches, property =>
        {
            Assert.True(property.IsStatic);
            Assert.Null(property.SetMethod);
            Assert.Equal(SpecialType.System_Boolean, property.Type.SpecialType);
            var attribute = Assert.Single(property.GetAttributes());
            Assert.Equal("System.Diagnostics.CodeAnalysis.FeatureSwitchDefinitionAttribute",
                attribute.AttributeClass!.ToDisplayString());
            Assert.Equal("System.Linq.Enumerable.IsSizeOptimized", attribute.ConstructorArguments[0].Value);
        });
    }

    [Fact]
    public void ThePackageSetsTheSpeedOptimisedLinqOnlyWhereTheConsumerSetNothing()
    {
        var props = XDocument.Load(Path.Join(RepoRoot.Find(), "src", "Package", "buildTransitive",
            "Neemle.LinqLite.props"));

        var property = Assert.Single(props.Descendants("UseSizeOptimizedLinq"));

        Assert.Equal("false", property.Value);
        Assert.Equal("'$(UseSizeOptimizedLinq)' == ''", (string?)property.Attribute("Condition"));
    }

    [Fact]
    public void TheApplicationGetsWhatItsOwnSystemLinqGivesInBothModes()
    {
        var unset = OffAndOn.Run(StandDownPrograms.Application);
        var compact = OffAndOn.Run(StandDownPrograms.Application, "-p:UseSizeOptimizedLinq=true");

        Assert.NotEmpty(unset.GeneratedFiles);
        Assert.NotEmpty(compact.GeneratedFiles);
        Assert.StartsWith(StandDownPrograms.Unswitched, unset.Output, StringComparison.Ordinal);
        Assert.StartsWith(StandDownPrograms.Switched, compact.Output, StringComparison.Ordinal);
        Assert.NotEqual(Rows(unset), Rows(compact));
    }

    private static IEnumerable<string> Rows(ConsumerResult result) => result.Output.Split('\n').Skip(1);

    // Every operator and terminal the generator substitutes, at closed and at generic call sites.
    private static string Program()
    {
        var closed = ClosedHeads.SelectMany(head => IntElement.Select(end => "_ = " + head + "." + end + ";"));
        var open = OpenHeads.SelectMany(head => AnyElement.Select(end => "_ = " + head + "." + end + ";"));
        return """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            static class Calls
            {
                static void Closed(int[] a, List<int> list, Func<int, bool> p, Func<int, int> s,
                    Func<int, int, int> f, int v, Func<int, int, bool> q, Func<int, int, int> t)
                {
                    CLOSED
                }

                static void Open<T>(T[] a, List<T> list, Func<T, bool> p, Func<T, T> s, Func<T, T, T> f, T v)
                {
                    OPEN
                    _ = a.Select(x => 1).Sum();
                }

                static void Main() { }
            }
            """.Replace("CLOSED", string.Join("\n", closed)).Replace("OPEN", string.Join("\n", open));
    }

    private static IEnumerable<(string, int)> Expected() =>
        new[] { "Where", "Select", "Skip", "Take", "Append", "Prepend", "Concat" }.Select(name => (name, 2))
            .Concat(Enum.GetValues<TerminalKind>().Select(kind => (TerminalForms.Method(kind),
                1 + FormSignatures.Of(TerminalForms.Argument(kind)).Arguments.Count)));

    private static IEnumerable<(InvocationExpressionSyntax Call, IMethodSymbol Interceptor, SemanticModel Model)>
        Intercepted(GeneratedRun run)
    {
        foreach (var tree in run.Output.SyntaxTrees)
        {
            var model = run.Output.GetSemanticModel(tree);
            foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (model.GetInterceptorMethod(call, TestContext.Current.CancellationToken) is { } interceptor)
                {
                    yield return (call, interceptor, model);
                }
            }
        }
    }

    private static bool Indexed(IMethodSymbol method) => method.Parameters.Length == 2
        && method.Parameters[1].Type is INamedTypeSymbol { Name: "Func", Arity: 3 };

    // The call of the first statement; its arguments are the interceptor's parameters, in their order.
    private static IMethodSymbol Target(GeneratedRun run, IMethodSymbol interceptor)
    {
        var method = (MethodDeclarationSyntax)interceptor.DeclaringSyntaxReferences.Single().GetSyntax();
        var guard = Assert.IsType<IfStatementSyntax>(method.Body!.Statements[0]);
        Assert.Equal(Test, guard.Condition.ToString());
        var taken = Assert.Single(guard.Statement.DescendantNodesAndSelf().OfType<ReturnStatementSyntax>());
        var call = Assert.IsType<InvocationExpressionSyntax>(taken.Expression);
        Assert.Equal(
            method.ParameterList.Parameters.Select(parameter => parameter.Identifier.Text),
            call.ArgumentList.Arguments.Select(argument => argument.ToString()));
        var model = run.Output.GetSemanticModel(method.SyntaxTree);
        return (IMethodSymbol)model.GetSymbolInfo(call, TestContext.Current.CancellationToken).Symbol!;
    }

    private static IEnumerable<ITypeSymbol> Types(IMethodSymbol method) =>
        method.Parameters.Select(parameter => parameter.Type).Append(method.ReturnType);
}
