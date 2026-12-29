using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PerSiteTerminalShapeTests
{
    private static readonly string[] Chains = ["S", "SS", "WS", "SW", "WSW", "SWS", "SSW"];
    private static readonly string[] SlotNames =
    [
        SlotStripes.Put, SlotStripes.Take, SlotStripes.Free, SlotStripes.Mark, SlotStripes.Wide, SlotStripes.Far,
        StepClass.Release,
    ];

    private const string JitTest = "global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported";

    private const string Contained = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var numbers in new[] { new int[0], new[] { 1 }, new[] { 1, 2, 3, 4 } })
            foreach (var value in new[] { 0, 3, 5 })
                for (var round = 0; round < 2; round++)
                    Console.WriteLine(G.All(numbers, new List<int>(numbers), x => x + 1, x => x > 1, value));

        foreach (var value in new[] { "a", "ab", "abb", null })
            for (var round = 0; round < 2; round++)
                Console.WriteLine(G.All(
                    new[] { "a", "b" }, new List<string> { "a", "b" }, x => x + "b", x => x != "b", value!));

        static class G
        {
            public static string All<T>(T[] a, List<T> l, Func<T, T> f, Func<T, bool> p, T v) => string.Join(
                " ",
                a.Select(f).Contains(v),
                a.Where(p).Select(f).Contains(v),
                a.Select(f).Select(f).Contains(v),
                a.Select(f).Where(p).Contains(v),
                a.Where(p).Select(f).Where(p).Select(f).Contains(v),
                l.Select(f).Contains(v),
                l.Where(p).Select(f).Contains(v),
                l.Select(f).Select(f).Contains(v),
                l.Select(f).Where(p).Contains(v));
        }
        """;

    [Fact]
    public void APerSiteContainsAnswersAsSystemLinqDoesForValueAndReferenceElements()
    {
        var generated = Harness.Run(Contained);

        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Harness.Classic(Contained).Output, generated.Output);
        var intercepted = generated.GeneratedSources
            .Count(text => text.Contains(" bool Contains(", StringComparison.Ordinal));
        Assert.Equal(9, intercepted);
    }

    public static TheoryData<TerminalKind> Terminals() => new(TerminalForms.Tabled);

    [Theory]
    [InlineData("SS", TerminalKind.CountPredicate)]
    [InlineData("SWS", TerminalKind.AnyPredicate)]
    [InlineData("SS", TerminalKind.Aggregate)]
    public void ARejectedArgumentOfADeeperCarrierAsksForNoSecondSlot(string chain, TerminalKind kind)
    {
        var terminal = InterfaceMethod(Parse(RootKind.Array, chain, kind), kind);

        var rejections = terminal.DescendantNodes().OfType<IfStatementSyntax>()
            .Where(test => Throws(test.Statement).Any(thrown => Names(thrown).Contains("ArgumentNullException")))
            .ToList();

        Assert.NotEmpty(rejections);
        Assert.All(rejections, test =>
        {
            Assert.Single(Names(test.Statement), name => name == SlotStripes.Put);
            Assert.DoesNotContain(StepClass.Release, Names(test.Statement));
        });
    }

    [Theory]
    [MemberData(nameof(Terminals))]
    public void AWalkingTerminalOverAnArrayLeavesTheJitLoopInAStaticBodyThatNamesNoSlot(TerminalKind kind)
    {
        foreach (var chain in Accepted(RootKind.Array, kind))
        {
            if (TerminalForms.Keys(kind))
            {
                AssertTheWalkIsNoMethodOfTheCarrier(RootKind.Array, chain, kind);
                continue;
            }

            var terminal = InterfaceMethod(Parse(RootKind.Array, chain, kind), kind);
            var statements = terminal.Body!.Statements;
            var at = statements.IndexOf(Forwards);
            if (at < 0)
            {
                Assert.True(Failures.Throws(kind) || !Loops(terminal));
                Assert.DoesNotContain(JitTest, terminal.ToString(), StringComparison.Ordinal);
                continue;
            }

            var test = (IfStatementSyntax)statements[at];
            var call = Forwarded(test);
            var target = StaticBody(terminal, call);
            var home = call.ArgumentList.Arguments[^1].Expression.ToString();

            Assert.Null(test.Else);
            Assert.Single(Names(test), name => name == SlotStripes.Put);
            Assert.True(Loops(target) || Filled(target).Any(Loops));
            Assert.All(statements.Take(at), statement => Assert.Single(Throws(statement)));
            Assert.Empty(Throws(target));
            Assert.Empty(Names(target).Intersect([.. SlotNames, StepClass.Release]));
            var native = NativeBody(terminal, Assert.Single(statements.Skip(at + 1)));
            Assert.Empty(Functions(target).Concat(Functions(terminal)).Concat(Functions(native)));
            Assert.Equal(
                Text(target.Body!.Statements)
                    .Replace("= link;", "= this;", StringComparison.Ordinal)
                    .Replace("ref slot", "ref " + home, StringComparison.Ordinal),
                Text(native.Body!.Statements));
        }
    }

    [Theory]
    [MemberData(nameof(Terminals))]
    public void ATerminalOverAListLeavesOnlyTheSizedFillToAStaticMethod(TerminalKind kind)
    {
        foreach (var chain in Accepted(RootKind.List, kind))
        {
            if (TerminalForms.Keys(kind))
            {
                AssertTheWalkIsNoMethodOfTheCarrier(RootKind.List, chain, kind);
                continue;
            }

            var terminal = InterfaceMethod(Parse(RootKind.List, chain, kind), kind);
            var sized = kind is TerminalKind.ToArray or TerminalKind.ToList && !chain.Contains('W');
            string[] fills = sized ? [kind.ToString() + chain.Length + "Fill"] : [];

            Assert.DoesNotContain(JitTest, terminal.ToString(), StringComparison.Ordinal);
            Assert.Equal(fills, Siblings(terminal).Where(IsStatic).Where(Loops).Select(one => one.Identifier.Text));
        }
    }

    [Theory]
    [MemberData(nameof(Heads), false)]
    public void AFirstThatRaisesOrReadsAWindowHasNoStaticBody(string links, TerminalKind kind)
    {
        var terminal = Intercepted(links, kind);

        Assert.DoesNotContain(JitTest, terminal.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(
            Siblings(terminal).Where(IsStatic),
            method => method.Identifier.Text.StartsWith(kind.ToString(), StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Heads), true)]
    public void AFirstOrDefaultThatHasToFindItsElementWalksInAStaticBody(string links, TerminalKind kind)
    {
        var terminal = Intercepted(links, kind);

        var test = Assert.IsType<IfStatementSyntax>(terminal.Body!.Statements[0]);
        Assert.Equal(JitTest, test.Condition.ToString());
        Assert.True(Loops(StaticBody(terminal, Forwarded(test))));
    }

    public static TheoryData<string, TerminalKind> Heads(bool filtered)
    {
        string[] walked = ["K1.S.W", "S.K1.W", "T2.S.W", "W.K1.S", "S.W.K1", "S.W.T2", "W.S.K1.T2", "S.W.T3.K1"];
        string[] read =
            ["K1.S", "T2.S", "S.K1", "S.T2", "K1.T2.S", "T3.K1.S", "S.K1.T2", "K1.S.T2", "T3.S.K1", "K1.K0.S"];
        var data = new TheoryData<string, TerminalKind>();
        foreach (var chain in filtered ? walked : read)
        {
            data.Add(chain, TerminalKind.FirstOrDefault);
        }

        foreach (var chain in filtered ? [] : read.Concat(walked))
        {
            data.Add(chain, TerminalKind.First);
        }

        return data;
    }

    [Theory]
    [InlineData("S", TerminalKind.ToArray)]
    [InlineData("S", TerminalKind.ToList)]
    [InlineData("K1.S", TerminalKind.ToArray)]
    [InlineData("K1.S", TerminalKind.ToList)]
    [InlineData("S.T2", TerminalKind.ToArray)]
    [InlineData("S.T2", TerminalKind.ToList)]
    public void TheFillOfAnArrayIsOneMemberThatBothBodiesCall(string links, TerminalKind kind)
    {
        var terminal = Intercepted(links, kind);
        var target = StaticBody(terminal, Forwarded(Assert.IsType<IfStatementSyntax>(terminal.Body!.Statements[0])));
        var native = NativeBody(terminal, terminal.Body!.Statements[^1]);

        var filled = Assert.Single(Filled(native));
        Assert.Same(filled, Assert.Single(Filled(target)));
        Assert.True(Loops(filled));
        Assert.Empty(Functions(target).Concat(Functions(terminal)).Concat(Functions(native)));
    }

    // A mapped window fills by a member of its carrier, over a list too and under both bodies of a dead Skip.
    [Theory]
    [InlineData("T[]", ".Select(selector).Skip(skip).Take(take)", "ToArray")]
    [InlineData("T[]", ".Select(selector).Skip(skip).Take(take)", "ToList")]
    [InlineData("List<T>", ".Select(selector).Skip(1).Take(3)", "ToArray")]
    [InlineData("List<T>", ".Select(selector).Skip(1).Take(3)", "ToList")]
    [InlineData("List<T>", ".Select(selector).Skip(skip).Take(take)", "ToArray")]
    [InlineData("List<T>", ".Select(selector).Skip(skip).Take(take)", "ToList")]
    public void TheFillOfAMappedWindowIsAMemberCalledByEveryBody(string source, string links, string terminal)
    {
        var made = source.StartsWith("T[", StringComparison.Ordinal) ? "data" : "new List<int>(data)";
        var program = $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            foreach (var data in new[] { new[] { 1, 2, 3, 4, 5 }, new[] { 7 }, new int[0] })
                foreach (var skip in new[] { -1, 0, 2 })
                    foreach (var take in new[] { 0, 3 })
                        Console.WriteLine(string.Join(",", G.Head({{made}}, x => x + 1, skip, take)));

            static class G
            {
                public static IEnumerable<T> Head<T>({{source}} source, Func<T, T> selector, int skip, int take) =>
                    source{{links}}.{{terminal}}();
            }
            """;
        var generated = Harness.Run(program, OptimizationLevel.Release);

        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Harness.Classic(program).Output, generated.Output);
        var documents = generated.GeneratedSources.Select(Document).ToList();
        Assert.DoesNotContain(
            documents.SelectMany(document => document.DescendantNodes().OfType<LocalFunctionStatementSyntax>()),
            function => function.Identifier.Text.StartsWith("Fill", StringComparison.Ordinal));
        var holders = documents.SelectMany(document => document.DescendantNodes().OfType<ClassDeclarationSyntax>())
            .Where(type => type.Members.OfType<MethodDeclarationSyntax>().Any(method => Fills(method.Identifier.Text)))
            .ToList();
        Assert.NotEmpty(holders);
        Assert.All(holders, type =>
        {
            var members = type.Members.OfType<MethodDeclarationSyntax>()
                .Select(method => method.Identifier.Text).Where(Fills).ToList();
            Assert.Equal(members.Distinct(), members);
            Assert.All(
                type.Members.OfType<MethodDeclarationSyntax>().Where(method => Fills(method.Identifier.Text)),
                method => Assert.Contains("static", method.Modifiers.Select(modifier => modifier.Text)));
            Assert.All(members, name => Assert.Contains(
                type.DescendantNodes().OfType<InvocationExpressionSyntax>(),
                call => call.Expression.ToString() == name));
        });
    }

    private static bool Fills(string name) => name is "Fill" or "FillList";

    private static MethodDeclarationSyntax Intercepted(string links, TerminalKind kind)
    {
        var chain = string.Concat(links.Split('.').Select(link => link[0] switch
        {
            'S' => ".Select(selector)",
            'W' => ".Where(predicate)",
            'K' => ".Skip(" + link[1..] + ")",
            _ => ".Take(" + link[1..] + ")",
        }));
        var program = $$"""
            using System;
            using System.Linq;

            foreach (var data in new[] { new[] { 1, 2, 3, 4, 5 }, new[] { 7, 8, 9 } })
                Console.WriteLine(H.Show(G.Head(data, x => x + 1, x => x > 0)));

            static class H
            {
                public static string Show(object? value) =>
                    value is Array array ? string.Join(",", array.Cast<object>())
                    : value is System.Collections.IList list ? string.Join(",", list.Cast<object>())
                    : value + "";
            }

            static class G
            {
                public static object? Head<T>(T[] source, Func<T, T> selector, Func<T, bool> predicate) =>
                    source{{chain}}.{{kind}}();
            }
            """;
        var generated = Harness.Run(program, OptimizationLevel.Release);

        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Harness.Classic(program).Output, generated.Output);
        var carried = Assert.Single(
            generated.GeneratedSources,
            text => text.Contains("IFused", StringComparison.Ordinal));
        return InterfaceMethod(Document(carried), kind);
    }

    // The loop of a sized select stands in its Fill member, of a counting or deciding walk in its Loop member.
    private static IEnumerable<MethodDeclarationSyntax> Filled(MethodDeclarationSyntax method) =>
        Siblings(method).Where(other => (other.Identifier.Text.EndsWith("Fill", StringComparison.Ordinal)
                || other.Identifier.Text.EndsWith("Loop", StringComparison.Ordinal))
            && Names(method).Contains(other.Identifier.Text));

    private static IEnumerable<LocalFunctionStatementSyntax> Functions(MethodDeclarationSyntax method) =>
        method.DescendantNodes().OfType<LocalFunctionStatementSyntax>();

    private static bool Forwards(StatementSyntax statement) =>
        statement is IfStatementSyntax test && test.Condition.ToString() == JitTest;

    private static IEnumerable<ThrowStatementSyntax> Throws(SyntaxNode node) =>
        node.DescendantNodes().OfType<ThrowStatementSyntax>();

    // A keying terminal at a generic site is walked outside the carrier, which so has no static body either.
    private static void AssertTheWalkIsNoMethodOfTheCarrier(RootKind root, string chain, TerminalKind kind)
    {
        var document = Parse(root, chain, kind);
        var carrier = Assert.Single(
            document.DescendantNodes().OfType<ClassDeclarationSyntax>(),
            type => type.Identifier.Text.StartsWith("Carrier", StringComparison.Ordinal));

        Assert.DoesNotContain(
            carrier.Members.OfType<MethodDeclarationSyntax>(),
            method => method.ExplicitInterfaceSpecifier is null);
        Assert.Contains(
            document.DescendantNodes().OfType<MethodDeclarationSyntax>(),
            method => method.Identifier.Text.StartsWith(kind.ToString() + chain.Length, StringComparison.Ordinal)
                && Loops(method));
    }

    private static string[] Accepted(RootKind root, TerminalKind kind)
    {
        // A keying terminal is asked about chains of Where only.
        var chains = TerminalForms.Keys(kind) ? ["W", "WW"] : Chains;
        var accepted = chains.Where(chain => Emitter.Check(Plan(root, chain, kind)).Accepted).ToArray();
        Assert.NotEmpty(accepted);
        return accepted;
    }

    private static InvocationExpressionSyntax Forwarded(IfStatementSyntax test)
    {
        var only = Assert.Single(Assert.IsType<BlockSyntax>(test.Statement).Statements);
        var answer = Assert.IsType<ReturnStatementSyntax>(only);
        return Assert.IsType<InvocationExpressionSyntax>(answer.Expression);
    }

    private static MethodDeclarationSyntax StaticBody(
        MethodDeclarationSyntax terminal,
        InvocationExpressionSyntax call) =>
        Assert.Single(
            Siblings(terminal).Where(IsStatic),
            method => method.Identifier.Text == call.Expression.ToString());

    private static MethodDeclarationSyntax NativeBody(MethodDeclarationSyntax terminal, StatementSyntax last)
    {
        var call = Assert.IsType<InvocationExpressionSyntax>(Assert.IsType<ReturnStatementSyntax>(last).Expression);
        return Assert.Single(
            Siblings(terminal).Where(method => !IsStatic(method)),
            method => method.Identifier.Text == call.Expression.ToString());
    }

    private static IEnumerable<MethodDeclarationSyntax> Siblings(MethodDeclarationSyntax terminal) =>
        ((ClassDeclarationSyntax)terminal.Parent!).Members.OfType<MethodDeclarationSyntax>();

    private static bool IsStatic(MethodDeclarationSyntax method) =>
        method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword));

    private static string Text(IEnumerable<StatementSyntax> statements) =>
        string.Join('\n', statements.Select(statement => statement.ToString()));

    private static ChainPlan Plan(RootKind root, string chain, TerminalKind kind)
    {
        var plan = EmitterPlans.Generic(chain, kind);
        var rooted = new ChainPlan(root, plan.ElementType, plan.Stages, plan.Terminal, plan.TypeParameters);
        return kind is TerminalKind.AggregateSeed or TerminalKind.AggregateSelector ? Accumulating(rooted)
            : TerminalForms.Keys(kind) ? Keyed(rooted)
            : rooted;
    }

    private static ChainPlan Accumulating(ChainPlan plan)
    {
        var kind = plan.Terminal.Kind;
        var result = kind == TerminalKind.AggregateSeed ? "long" : "string";
        var arguments = EmitterPlans.Arguments(kind, plan.Stages[^1].ResultElementType, "long", "string");
        string[] open = [FormSignatures.Accumulated, FormSignatures.Selected];
        return plan with
        {
            Terminal = new Terminal(kind, result, plan.Terminal.Location, arguments),
            TypeParameters = [.. plan.TypeParameters.Where(parameter => !open.Contains(parameter.Name))],
        };
    }

    private static ChainPlan Keyed(ChainPlan plan)
    {
        var kind = plan.Terminal.Kind;
        var last = plan.Stages[^1].ResultElementType;
        var value = kind == TerminalKind.ToDictionary ? last : "string";
        var result = "global::System.Collections.Generic.Dictionary<long, " + value + ">";
        var arguments = EmitterPlans.Arguments(kind, last, "long", "string");
        string[] open = [FormSignatures.Accumulated, FormSignatures.Selected];
        return plan with
        {
            Terminal = new Terminal(kind, result, plan.Terminal.Location, arguments),
            TypeParameters = [.. plan.TypeParameters.Where(parameter => !open.Contains(parameter.Name))],
        };
    }

    private static SyntaxNode Parse(RootKind root, string chain, TerminalKind kind) =>
        Document(Emitter.Emit(Plan(root, chain, kind)).Render());

    private static SyntaxNode Document(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();

    private static MethodDeclarationSyntax InterfaceMethod(SyntaxNode document, TerminalKind kind)
    {
        var carrier = Assert.Single(
            document.DescendantNodes().OfType<ClassDeclarationSyntax>(),
            type => type.BaseList?.Types.Any(
                one => one.ToString().StartsWith("IFused", StringComparison.Ordinal)) == true);
        return Assert.Single(
            carrier.Members.OfType<MethodDeclarationSyntax>(),
            method => method.Identifier.Text == kind.ToString());
    }

    private static bool Loops(MethodDeclarationSyntax method) => method.DescendantNodes().Any(
        node => node is ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax);

    private static IEnumerable<string> Names(SyntaxNode node) =>
        node.DescendantNodes().OfType<SimpleNameSyntax>().Select(name => name.Identifier.Text);
}
