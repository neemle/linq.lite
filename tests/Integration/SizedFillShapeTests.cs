using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SizedFillShapeTests
{
    private const string Jit = "global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported";

    private const StringComparison Ordinal = StringComparison.Ordinal;

    private const string Behaviour = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] numbers = [1, 2, 3, 4, 5];
        string[] words = ["a", "bb", "ccc"];
        for (var round = 0; round < 2; round++)
        {
            for (var at = 0; at <= numbers.Length; at++)
            {
                var stop = at;
                Counted(numbers.Length, counting => numbers.Select(x => counting(x, stop)).ToArray());
                Counted(numbers.Length, counting => numbers.Select(x => counting(x, stop)).ToList());
                Counted(numbers.Length, counting => numbers.ToList().Select(x => counting(x, stop)).ToArray());
                Counted(numbers.Length, counting => new List<int>(numbers).Select(x => counting(x, stop)).ToArray());
                Counted(numbers.Length, counting => new List<int>(numbers).Select(x => counting(x, stop)).ToList());
                Counted(numbers.Length, counting => Mapped(numbers, x => counting(x, stop)));
                Counted(numbers.Length, counting => Listed(new List<int>(numbers), x => counting(x, stop)));
            }

            Console.WriteLine(string.Join(",", Mapped(words, x => x + x)) + string.Join(",", Mapped(numbers, x => x)));
            Console.WriteLine(string.Join(",", words.Select(x => x.Length).Select(x => x * 2).ToArray()));
            Console.WriteLine(string.Join(",", new int[0].Select(x => x + 1).ToArray()));
            Console.WriteLine(string.Join(",", new List<int>().Select(x => x + 1).ToList()));
            object[] covariant = new string[] { "x", "y" };
            Console.WriteLine(string.Join(",", covariant.Select(x => x.GetType().Name).ToArray()));
            Changed(source => source.Select(x => { source.Add(x); return x; }).ToArray());
            Changed(source => source.Select(x => { source[^1] = 9; return x; }).ToArray());
            Changed(source => source.Select(x => { source.Clear(); return x; }).ToList());
            Changed(source => source.Select(x => { source.RemoveAt(0); return x; }).ToList());
        }

        static U[] Mapped<T, U>(T[] source, Func<T, U> selector) => source.Select(selector).ToArray();

        static List<U> Listed<T, U>(List<T> source, Func<T, U> selector) => source.Select(selector).ToList();

        static void Counted(int length, Func<Func<int, int, int>, IEnumerable<int>> run)
        {
            var calls = 0;
            int Counting(int x, int stop)
            {
                calls++;
                return calls > stop ? throw new InvalidOperationException("at " + x) : x * 10;
            }

            try
            {
                Console.WriteLine(string.Join(",", run(Counting)) + " calls " + calls + " of " + length);
            }
            catch (InvalidOperationException thrown)
            {
                Console.WriteLine(thrown.GetType().Name + " calls " + calls + " of " + length);
            }
        }

        static void Changed(Func<List<int>, IEnumerable<int>> run)
        {
            var source = new List<int> { 1, 2, 3 };
            try
            {
                Console.WriteLine(string.Join(",", run(source)) + " left " + source.Count);
            }
            catch (Exception thrown)
            {
                Console.WriteLine(thrown.GetType().Name + " left " + source.Count);
            }
        }
        """;

    public static TheoryData<RootKind, string, TerminalKind, string> Closed()
    {
        var data = new TheoryData<RootKind, string, TerminalKind, string>();
        foreach (var root in CorpusRoots.All)
        {
            foreach (var kind in new[] { TerminalKind.ToArray, TerminalKind.ToList })
            {
                data.Add(root, "S", kind, "int");
                data.Add(root, "S", kind, "string");
                data.Add(root, "SS", kind, "int");
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Closed))]
    public void AClosedSizedBodyFillsInAStaticKernelInEveryHost(
        RootKind root,
        string chain,
        TerminalKind kind,
        string element) => AssertKernel(Rooted(root, EmitterPlans.Build(chain, kind, element)), chain.Length);

    [Theory]
    [InlineData(RootKind.Array, "S", TerminalKind.ToArray)]
    [InlineData(RootKind.Array, "SS", TerminalKind.ToList)]
    [InlineData(RootKind.List, "S", TerminalKind.ToList)]
    [InlineData(RootKind.List, "SS", TerminalKind.ToArray)]
    public void APerSiteSizedBodyFillsInAStaticKernelInEveryHost(RootKind root, string chain, TerminalKind kind) =>
        AssertKernel(Rooted(root, EmitterPlans.Generic(chain, kind)), chain.Length);

    [Theory]
    [InlineData("W")]
    [InlineData("WS")]
    [InlineData("SW")]
    [InlineData("Y")]
    [InlineData("ST")]
    public void ABodyThatIsNoSizedSelectHasNoFillKernelAndNoJitTest(string chain)
    {
        foreach (var root in CorpusRoots.All)
        {
            foreach (var kind in new[] { TerminalKind.ToArray, TerminalKind.ToList })
            {
                var methods = Methods(Rooted(root, EmitterPlans.Build(chain, kind)));

                Assert.DoesNotContain(methods, method => method.Identifier.Text.EndsWith("Fill", Ordinal));
                Assert.All(
                    methods.Where(method => !IsOfTheSlotGate(method)),
                    method => Assert.DoesNotContain(Jit, method.ToString(), Ordinal));
            }
        }
    }

    [Theory]
    [InlineData("SK", 1)]
    [InlineData("SKK", 1)]
    [InlineData("SKS", 1)]
    [InlineData("SKSK", 1)]
    [InlineData("SKT", 0)]
    [InlineData("SKW", 0)]
    [InlineData("KS", 0)]
    public void AListWhoseSkipsMayAllBeDeadCallsAKernelThatIsDeclaredOnce(string chain, int kernels)
    {
        foreach (var kind in new[] { TerminalKind.ToArray, TerminalKind.ToList })
        {
            var methods = Methods(Rooted(RootKind.List, EmitterPlans.Build(chain, kind)));
            var name = kind.ToString() + chain.Length + "Fill";
            var calls = methods.SelectMany(method => method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                .Count(call => call.Expression.ToString() == name);

            Assert.Equal(kernels, calls);
            Assert.Equal(kernels, methods.Count(method => method.Identifier.Text == name));
        }
    }

    [Fact]
    public void ASelectorIsCalledAndAChangedSourceIsReadAsSystemLinqDoes()
    {
        var generated = Parity.Intercepted(Behaviour, left: ["ToList LinkOutsideUnitTable"]);

        Assert.Contains(generated.GeneratedSources, text => text.Contains("ToArray1Fill(", Ordinal));
        Assert.Contains(generated.GeneratedSources, text => text.Contains("ToList1Fill(", Ordinal));
        Assert.Contains(generated.GeneratedSources, text => text.Contains("ToArray2Fill(", Ordinal));
    }

    // The gate's wide arm tests for a JIT too: it picks the stripes, not a fill.
    private static bool IsOfTheSlotGate(MethodDeclarationSyntax method)
    {
        var name = method.Identifier.Text.TrimEnd("0123456789".ToCharArray());
        return name is SlotStripes.Later or SlotStripes.Miss or SlotStripes.Return;
    }

    private static void AssertKernel(ChainPlan plan, int stages)
    {
        var name = plan.Terminal.Kind.ToString() + stages;
        var methods = Methods(plan);
        var kernel = Assert.Single(methods, method => method.Identifier.Text == name + "Fill");
        var parameters = kernel.ParameterList.Parameters;

        Assert.Equal("private static", kernel.Modifiers.ToString());
        Assert.Equal("void", kernel.ReturnType.ToString());
        Assert.Empty(kernel.AttributeLists);
        Assert.Null(kernel.TypeParameterList);
        Assert.Equal(stages + 2, parameters.Count);
        Assert.StartsWith("global::System.ReadOnlySpan<", parameters[0].Type!.ToString(), Ordinal);
        Assert.StartsWith("global::System.Span<", parameters[1].Type!.ToString(), Ordinal);
        Assert.IsType<ForStatementSyntax>(Assert.Single(kernel.Body!.Statements));
        AssertNamesOnlyItsOwn(kernel);

        var bodies = methods.Where(method => Calls(method, name)).ToList();
        Assert.NotEmpty(bodies);
        Assert.All(bodies, body => AssertBody(body, name));
    }

    private static void AssertBody(MethodDeclarationSyntax body, string name)
    {
        var statements = body.Body!.Statements;
        var fill = Assert.IsType<ExpressionStatementSyntax>(statements[^2]);

        Assert.StartsWith(name + "Fill(", fill.ToString(), Ordinal);
        Assert.IsType<ReturnStatementSyntax>(statements[^1]);
        Assert.Contains(
            statements.OfType<LocalDeclarationStatementSyntax>(),
            local => local.ToString().Contains("= new ", Ordinal));
        Assert.DoesNotContain(
            body.DescendantNodes(),
            node => node is CommonForEachStatementSyntax or ForStatementSyntax or WhileStatementSyntax);
        Assert.DoesNotContain(Tests(body), test => test.Statement.ToString().Contains(name + "Fill(", Ordinal));
    }

    private static void AssertNamesOnlyItsOwn(MethodDeclarationSyntax kernel)
    {
        var own = kernel.ParameterList.Parameters.Select(one => one.Identifier.Text)
            .Concat(kernel.DescendantNodes().OfType<VariableDeclaratorSyntax>().Select(one => one.Identifier.Text))
            .Append("Length")
            .ToHashSet(StringComparer.Ordinal);
        var types = kernel.DescendantNodes().OfType<TypeSyntax>().Where(type => type.Parent is
            VariableDeclarationSyntax or ParameterSyntax).SelectMany(type => type.DescendantNodesAndSelf());

        Assert.All(
            kernel.Body!.DescendantNodes().OfType<SimpleNameSyntax>().Except(types.OfType<SimpleNameSyntax>()),
            name => Assert.Contains(name.Identifier.Text, own));
    }

    private static IEnumerable<IfStatementSyntax> Tests(MethodDeclarationSyntax method) =>
        method.Body?.Statements.OfType<IfStatementSyntax>().Where(test => test.Condition.ToString() == Jit) ?? [];

    private static bool Calls(MethodDeclarationSyntax method, string name) =>
        method.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Any(call => call.Expression.ToString() == name + "Fill");

    private static ChainPlan Rooted(RootKind root, ChainPlan plan) => plan with { Root = root };

    private static List<MethodDeclarationSyntax> Methods(ChainPlan plan) =>
    [
        .. CSharpSyntaxTree
            .ParseText(Emitter.Emit(plan).Render(), new CSharpParseOptions(LanguageVersion.Latest))
            .GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>(),
    ];
}
