using System.Xml.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// With the size-optimised System.Linq on, a call that has no compact form is System.Linq's own (LINQ-175, D6 point 3).
public sealed class StandDownTests
{
    private const string Test = "Mode.IsSizeOptimized";

    private const string SystemLinq = "global::System.Linq.Enumerable.";

    private static readonly string[] ClosedHeads =
    [
        "a.Where(p)", "list.Select(s)", "a.Where(p).Select(s)", "a.Skip(1)", "list.Take(2)", "a.Where(p).Skip(1)",
        "list.Skip(1)", "list.Append(4)", "list.Prepend(0)", "a.Prepend(0)", "a.Where(q)", "list.Select(t)",
        "a.Where(q).Select(s)", "a.Concat(list)",
    ];

    private static readonly string[] OpenHeads =
    [
        "a.Where(p)", "a.Select(s)", "list.Where(p).Select(s).Where(p)", "list.Where(p).Where(p)", "a.Skip(1)",
        "a.Select(s).Take(2)",
    ];

    private static readonly string[] AnyElement =
    [
        "Count()", "Count(p)", "LongCount()", "ToList()", "ToArray()", "Any()", "Any(p)", "All(p)", "First()",
        "First(p)", "FirstOrDefault()", "FirstOrDefault(p)", "Last()", "Last(p)", "LastOrDefault()",
        "LastOrDefault(p)", "Single()", "Single(p)", "SingleOrDefault()", "SingleOrDefault(p)", "ElementAt(1)",
        "ElementAtOrDefault(1)", "Contains(v)", "Aggregate(f)", "Aggregate(0L, (n, _) => n + 1)",
        "Aggregate(0L, (n, _) => n + 1, n => n.ToString())", "ToHashSet()", "ToDictionary(x => x)",
        "ToDictionary(x => x, x => x)", "SequenceEqual(a)",
    ];

    private static readonly string[] IntElement = [.. AnyElement, "Sum()", "Min()", "Max()"];

    [Fact]
    public void WhatAnInterceptorLeavesToSystemLinqUnderTheSwitchIsTheCallItReplaces()
    {
        var run = Harness.Generate([Program()]);

        Assert.Empty(run.Output.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
        var reached = new HashSet<(string, int)>();
        var interceptors = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        foreach (var (call, interceptor, model) in Intercepted(run))
        {
            var targets = Targets(run, interceptor).ToList();
            interceptors.Add(interceptor);
            Assert.True(targets.Count > 0 || Rooted(call, model) is IArrayTypeSymbol || AddsOne(call),
                call + " keeps every list");
            var replaced = (IMethodSymbol)model.GetSymbolInfo(call, TestContext.Current.CancellationToken).Symbol!;
            foreach (var target in targets)
            {
                Assert.Equal(replaced.ReducedFrom!.OriginalDefinition, target.OriginalDefinition,
                    SymbolEqualityComparer.Default);
                Assert.Equal(Types(interceptor), Types(target));
                Assert.True(SameSymbols(interceptor, target), interceptor + " leaves to " + target);
                reached.Add((target.Name, target.Parameters.Length));
            }
        }

        Assert.Empty(Expected().Except(reached));
        Assert.Equal(GeneratedShapes.Locations(run.Sources).Length, Intercepted(run).Count());
        Assert.Contains(interceptors, method => method.IsGenericMethod && method.Name.StartsWith("Select"));
        Assert.Contains(interceptors, method => method.Name.StartsWith("Where") && !method.IsGenericMethod);
    }

    // A reversed guard would hand the chain to System.Linq in the mode that has the compact one off.
    [Fact]
    public void ABranchThatLeavesToSystemLinqAsksForTheSwitchToBeOn()
    {
        var run = Harness.Generate([Program()]);

        var guards = run.Sources.SelectMany(source => CSharpSyntaxTree.ParseText(source,
                cancellationToken: TestContext.Current.CancellationToken).GetRoot(
                TestContext.Current.CancellationToken).DescendantNodes())
            .OfType<IfStatementSyntax>()
            .Where(test => Asks(test).Any() && Leaves(test.Statement))
            .ToList();

        Assert.NotEmpty(guards);
        Assert.All(guards, test => Assert.All(Asks(test), asked => Assert.All(
            asked.Ancestors().TakeWhile(node => node != test),
            node => Assert.Contains(node.Kind(),
                new[] { SyntaxKind.LogicalAndExpression, SyntaxKind.LogicalOrExpression }))));
    }

    private static IEnumerable<SyntaxNode> Asks(IfStatementSyntax test) =>
        test.Condition.DescendantNodesAndSelf().Where(node => node.ToString() == Test);

    private static bool Leaves(StatementSyntax branch) => branch.DescendantNodesAndSelf()
        .OfType<ReturnStatementSyntax>().Any(returned =>
            returned.Expression is InvocationExpressionSyntax made && IsSystemLinq(made));

    [Fact]
    public void ADocumentThatAsksForTheSwitchReadsItThroughAPropertyTheTrimmersSubstitute()
    {
        var run = Harness.Generate([Program()]);

        var asking = run.Sources.Count(source => source.Contains(Test, StringComparison.Ordinal));
        var switches = run.Output.GetSymbolsWithName("IsSizeOptimized", SymbolFilter.Member,
            TestContext.Current.CancellationToken).Cast<IPropertySymbol>().ToList();

        Assert.InRange(asking, 1, run.Sources.Length - 1);
        Assert.Equal(asking, switches.Count);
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

                // The key of a ToDictionary is a T that may be null: the warning is of this program, not of the output.
            #pragma warning disable CS8714
                static void Open<T>(T[] a, List<T> list, Func<T, bool> p, Func<T, T> s, Func<T, T, T> f, T v)
                {
                    OPEN
                    _ = a.Select(x => 1).Sum();
                }
            #pragma warning restore CS8714

                static void Main() { }
            }
            """.Replace("CLOSED", string.Join("\n", closed)).Replace("OPEN", string.Join("\n", open));
    }

    private static IEnumerable<(string, int)> Expected() =>
        new[] { "Where", "Select", "Skip", "Take", "Append", "Prepend", "Concat" }.Select(name => (name, 2))
            .Concat(TerminalForms.Tabled.Select(kind => (TerminalForms.Method(kind),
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

    // The count of an Append or a Prepend asks the list itself, a subclass too, and adds one as System.Linq does.
    private static bool AddsOne(InvocationExpressionSyntax call) =>
        call.FirstAncestorOrSelf<StatementSyntax>()!.ToString() is var chain
        && chain.Contains("pend(", StringComparison.Ordinal)
        && chain.EndsWith(".Count();", StringComparison.Ordinal);

    private static ITypeSymbol? Rooted(InvocationExpressionSyntax call, SemanticModel model)
    {
        ExpressionSyntax root = call;
        while (root is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member })
        {
            root = member.Expression;
        }

        return model.GetTypeInfo(root, TestContext.Current.CancellationToken).Type;
    }

    // An interceptor leaves from its own body or from the body of its link that it returns.
    private static IEnumerable<IMethodSymbol> Targets(GeneratedRun run, IMethodSymbol interceptor)
    {
        var method = (MethodDeclarationSyntax)interceptor.DeclaringSyntaxReferences.Single().GetSyntax();
        var model = run.Output.GetSemanticModel(method.SyntaxTree);
        var names = method.ParameterList.Parameters.Select(parameter => parameter.Identifier.Text).ToList();
        var bodies = new List<SyntaxNode>();
        foreach (var made in Returned(method).Where(made => !IsSystemLinq(made)))
        {
            var symbol = model.GetSymbolInfo(made, TestContext.Current.CancellationToken).Symbol;
            foreach (var reference in symbol?.OriginalDefinition.DeclaringSyntaxReferences ?? [])
            {
                var body = reference.GetSyntax();
                if (Returned(body).Any(IsSystemLinq))
                {
                    Assert.Equal(names, Written(made).Take(names.Count));
                    Assert.Equal(names,
                        Declared(body).Parameters.Select(parameter => parameter.Identifier.Text).Take(names.Count));
                }

                bodies.Add(body);
            }
        }

        foreach (var call in bodies.Prepend(method).SelectMany(Returned).Where(IsSystemLinq))
        {
            Assert.Equal(names, Written(call));
            yield return (IMethodSymbol)run.Output.GetSemanticModel(call.SyntaxTree)
                .GetSymbolInfo(call, TestContext.Current.CancellationToken).Symbol!;
        }
    }

    // A walk may be a local function of the method that returns its call (LINQ-653); both kinds are read alike.
    private static ParameterListSyntax Declared(SyntaxNode body) => body is LocalFunctionStatementSyntax local
        ? local.ParameterList
        : ((MethodDeclarationSyntax)body).ParameterList;

    private static IEnumerable<InvocationExpressionSyntax> Returned(SyntaxNode method) =>
        method.DescendantNodes().OfType<ReturnStatementSyntax>().Select(statement => statement.Expression)
            .OfType<InvocationExpressionSyntax>();

    private static bool IsSystemLinq(InvocationExpressionSyntax made) =>
        made.Expression.ToString().StartsWith(SystemLinq, StringComparison.Ordinal);

    private static IEnumerable<string> Written(InvocationExpressionSyntax call) =>
        call.ArgumentList.Arguments.Select(argument => argument.ToString().TrimEnd('!'));

    private static IEnumerable<ITypeSymbol> Signature(IMethodSymbol method) =>
        method.Parameters.Select(parameter => parameter.Type).Append(method.ReturnType);

    private static IEnumerable<string> Types(IMethodSymbol method) =>
        Signature(method).Select(type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

    // The type parameters of a body are not the symbols of those of its interceptor: each stands for one of them.
    private static bool SameSymbols(IMethodSymbol interceptor, IMethodSymbol target)
    {
        var stands = new Dictionary<ISymbol, ISymbol>(SymbolEqualityComparer.Default);
        return Signature(interceptor).Count() == Signature(target).Count()
            && Signature(interceptor).Zip(Signature(target)).All(pair => Same(pair.First, pair.Second, stands));
    }

    private static bool Same(ITypeSymbol one, ITypeSymbol other, Dictionary<ISymbol, ISymbol> stands) =>
        (one, other) switch
        {
            (ITypeParameterSymbol, ITypeParameterSymbol) =>
                stands.TryAdd(one, other) || SymbolEqualityComparer.Default.Equals(stands[one], other),
            (IArrayTypeSymbol array, IArrayTypeSymbol to) =>
                array.Rank == to.Rank && Same(array.ElementType, to.ElementType, stands),
            (INamedTypeSymbol named, INamedTypeSymbol to) =>
                SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, to.OriginalDefinition)
                && named.TypeArguments.Zip(to.TypeArguments).All(pair => Same(pair.First, pair.Second, stands)),
            _ => false,
        };
}
