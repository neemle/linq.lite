using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// A frame that waits for a lambda holds no element the chain does not need: each one can be 64 KB (LINQ-448).
public sealed class ElementCopyTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        var log = 0L;
        Func<Big, Big> f = x => { log = log * 31 + x[0]; x[0] += 10; return x; };
        Func<Big, bool> p = x => { log = log * 31 + x[0]; return x[0] % 2 == 0; };
        foreach (var size in new[] { 0, 1, 2, 5 })
        {
            var a = Enumerable.Range(1, size).Select(Big.Of).ToArray();
            var l = new List<Big>(a);
            for (var round = 0; round < 2; round++)
            {
        CALLS
            }
        }

        void Show(string name, Func<object> go)
        {
            log = 0;
            try { Console.WriteLine(name + " " + go() + " " + log); }
            catch (InvalidOperationException) { Console.WriteLine(name + " invalid " + log); }
        }

        [InlineArray(100)]
        struct Big
        {
            private long _first;

            public static Big Of(int value)
            {
                var made = default(Big);
                made[0] = value;
                return made;
            }
        }
        """;

    private static readonly string[] Links = [".Select(f)", ".Where(p)", ".Select(f).Where(p)", ".Where(p).Select(f)"];

    private static readonly string[] Ends =
    [
        ".Count()", ".Any()", ".First()[0]", ".FirstOrDefault()[0]", ".Last()[0]", ".LastOrDefault()[0]",
        ".Single()[0]", ".SingleOrDefault()[0]", ".ElementAtOrDefault(1)[0]", ".ToList().Sum(x => x[0])",
        ".ToArray().Sum(x => x[0])",
    ];

    public static TheoryData<RootKind, bool, TerminalKind> Shapes()
    {
        var data = new TheoryData<RootKind, bool, TerminalKind>();
        foreach (var root in CorpusRoots.All)
        {
            foreach (var kind in TerminalForms.Tabled.Where(kind => !TerminalForms.Builds(kind)))
            {
                data.Add(root, false, kind);
                data.Add(root, true, kind);
            }
        }

        return data;
    }

    [Fact]
    public void ALargeStructElementAnswersAsSystemLinqDoesInEveryOneAndTwoLinkChain()
    {
        // The array chains stand at two sites and share a body; a list chain is the only site of its shape.
        var calls = from root in new[] { "a", "a", "l" }
                    from links in Links
                    from end in Ends
                    let chain = root + links + end
                    select "        Show(\"" + chain + "\", () => " + chain + ");";

        Parity.Intercepted(Program.Replace("CALLS", string.Join("\n", calls), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("S", TerminalKind.First)]
    [InlineData("S", TerminalKind.FirstOrDefault)]
    [InlineData("S", TerminalKind.Last)]
    [InlineData("S", TerminalKind.ToList)]
    [InlineData("S", TerminalKind.ToArray)]
    [InlineData("SW", TerminalKind.First)]
    [InlineData("W", TerminalKind.Count)]
    [InlineData("W", TerminalKind.Last)]
    public void AnElementReadOnceIsReadInTheCallThatTakesIt(string chain, TerminalKind kind)
    {
        foreach (var root in CorpusRoots.All)
        {
            Assert.Empty(Items(Parse(Closed(chain, kind, root))));
        }
    }

    [Theory]
    [InlineData("S", TerminalKind.ToList)]
    [InlineData("W", TerminalKind.ToArray)]
    [InlineData("WS", TerminalKind.Count)]
    [InlineData("SW", TerminalKind.First)]
    [InlineData("W", TerminalKind.Last)]
    [InlineData("S", TerminalKind.Sum)]
    public void ATerminalHoldsItsCarrierInOneLocal(string chain, TerminalKind kind)
    {
        foreach (var root in CorpusRoots.All)
        {
            var one = Closed(chain, kind, root);
            foreach (var tree in new[] { Parse(one), Document(Emitter.Emit([one, one]).Render()) })
            {
                Assert.Empty(Renamed(tree));
            }
        }
    }

    [Theory]
    [InlineData("W", TerminalKind.First)]
    [InlineData("WS", TerminalKind.ToArray)]
    [InlineData("WW", TerminalKind.Count)]
    public void AnElementUsedTwiceIsReadOnceBeforeTheFirstLambda(string chain, TerminalKind kind)
    {
        foreach (var root in CorpusRoots.All)
        {
            Assert.Single(Items(Parse(Closed(chain, kind, root))));
        }
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void NoWalkWithLambdasIsAForeachAndNoAnswerIsADefaultLocalOrAConditional(
        RootKind root,
        bool generic,
        TerminalKind kind)
    {
        var audited = 0;
        foreach (var chain in EmitterPlans.Chains)
        {
            var plan = Rooted(generic ? EmitterPlans.Generic(chain, kind) : EmitterPlans.Build(chain, kind), root);
            if (!Emitter.Check(plan).Accepted)
            {
                continue;
            }

            var tree = Parse(plan);
            audited++;
            Assert.Empty(tree.DescendantNodes().OfType<CommonForEachStatementSyntax>());
            var answers = tree.DescendantNodes().OfType<ReturnStatementSyntax>()
                .Where(answer => Named(answer) != "Of")
                .Select(answer => answer.Expression?.ToString() ?? string.Empty);
            Assert.DoesNotContain("default!", answers);
        }

        Assert.True(audited > 0);
    }

    [Fact]
    public void ASiteOfASharedTerminalAnswersFromEachCallAndNotFromAConditional()
    {
        var plan = EmitterPlans.Build("S", TerminalKind.FirstOrDefault);

        var tree = Document(Emitter.Emit([plan, plan, plan]).Render());

        Assert.DoesNotContain(
            tree.DescendantNodes().OfType<ConditionalExpressionSyntax>(),
            choice => choice.Condition.ToString().Contains("IsDynamicCodeSupported", StringComparison.Ordinal));
        var interceptors = tree.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(method => method.Identifier.Text.StartsWith("FirstOrDefault1_", StringComparison.Ordinal));
        Assert.Equal(2, interceptors.SelectMany(method => method.DescendantNodes().OfType<IfStatementSyntax>()).Count(
            test => test.Condition.ToString().Contains("IsDynamicCodeSupported", StringComparison.Ordinal)
            && !test.Ancestors().OfType<IfStatementSyntax>().Any(StandsDown)));
    }

    [Theory]
    [InlineData("WS", TerminalKind.ToArray, "ToArray2")]
    [InlineData("SW", TerminalKind.First, "First2")]
    [InlineData("S", TerminalKind.Min, "Min1")]
    public void TheOnlySiteOfAShapeHoldsTheBodyAndTwoSitesShareOne(string chain, TerminalKind kind, string shared)
    {
        foreach (var root in CorpusRoots.All)
        {
            var plan = Closed(chain, kind, root);

            Assert.DoesNotContain(shared, Methods(Parse(plan)));
            Assert.Contains(shared, Methods(Document(Emitter.Emit([plan, plan]).Render())));
        }
    }

    [Theory]
    [InlineData(TerminalKind.ToList)]
    [InlineData(TerminalKind.ToArray)]
    public void TheBuilderIsWrittenInPlaceAndTakesAnElementByReference(TerminalKind kind)
    {
        var text = Emitter.Emit(EmitterPlans.Build("WS", kind)).Render();

        Assert.Contains(
            "ListBuilders.Builder<string> builder = new ListBuilders.Builder<string>(", text, StringComparison.Ordinal);
        Assert.Contains("builder.Add(ref value1);", text, StringComparison.Ordinal);
        Assert.Contains("void Add(ref T item)", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("WS", TerminalKind.ToList)]
    [InlineData("WS", TerminalKind.ToArray)]
    [InlineData("SW", TerminalKind.Count)]
    public void TheMethodThatCallsTheBodyOfTheJitHoldsNoLocalsOfTheOtherBody(string chain, TerminalKind kind)
    {
        var tree = Parse(Rooted(EmitterPlans.Generic(chain, kind), RootKind.Array));

        var forwarding = Assert.Single(
            tree.DescendantNodes().OfType<MethodDeclarationSyntax>(),
            method => method.Identifier.Text == kind.ToString() && method.Body is not null
                && method.ToString().Contains("IsDynamicCodeSupported", StringComparison.Ordinal));
        Assert.Empty(forwarding.DescendantNodes().OfType<VariableDeclaratorSyntax>());
        Assert.Contains(kind + "2Native", Methods(tree));
    }

    // A member taken into its caller, or a caller with two answers, holds the returned element once more.
    [Theory]
    [InlineData(TerminalKind.FirstOrDefault)]
    [InlineData(TerminalKind.LastOrDefault)]
    [InlineData(TerminalKind.FirstOrDefaultPredicate)]
    [InlineData(TerminalKind.ElementAtOrDefault)]
    [InlineData(TerminalKind.First)]
    [InlineData(TerminalKind.Last)]
    public void ALargeElementThroughTheInterfaceHasOneAnswerAndAMemberOfItsOwn(TerminalKind kind)
    {
        var tree = Parse(Rooted(EmitterPlans.Generic("S", kind), RootKind.Array));
        var forwarder = Assert.Single(Forwarders(tree, kind + "1"));

        Assert.All(
            Members(tree, kind.ToString()).Where(member => !Absent(member)),
            member => Assert.Contains("NoInlining", member.AttributeLists.ToString(), StringComparison.Ordinal));
        Assert.Single(forwarder.DescendantNodes().OfType<ReturnStatementSyntax>(),
            answer => !answer.Ancestors().OfType<IfStatementSyntax>().Any(StandsDown));
    }

    [Theory]
    [InlineData(TerminalKind.Count)]
    [InlineData(TerminalKind.ToArray)]
    [InlineData(TerminalKind.ToList)]
    public void ANarrowAnswerThroughTheInterfaceKeepsItsInlining(TerminalKind kind)
    {
        var tree = Parse(Rooted(EmitterPlans.Generic("S", kind), RootKind.Array));

        Assert.NotEmpty(Members(tree, kind.ToString()));
        Assert.DoesNotContain(
            Members(tree, kind.ToString()),
            member => member.AttributeLists.ToString().Contains("NoInlining", StringComparison.Ordinal));
    }

    // 0, 1 and 2 elements over a generic site, a large element and a reference: the answers and the lambda order.
    [Fact]
    public void ALargeElementThroughAGenericSiteAnswersAsSystemLinqDoes()
    {
        Parity.Intercepted("""
            using System;
            using System.Linq;
            using System.Runtime.CompilerServices;

            var log = 0L;
            var fallback = Big.Of(9);
            foreach (var size in new[] { 0, 1, 2 })
            {
                var items = Enumerable.Range(1, size).Select(Big.Of).ToArray();
                for (var round = 0; round < 2; round++)
                {
                    Show(() => First(items, x => { log = log * 31 + x[0]; return x; })[0]);
                    Show(() => Last(items, x => { log = log * 31 + x[0]; return x; })[0]);
                    Show(() => At(items, x => { log = log * 31 + x[0]; return x; })[0]);
                    Show(() => Given(items, x => { log = log * 31 + x[0]; return x; }, fallback)[0]);
                    Show(() => Matching(items, x => { log = log * 31 + x[0]; return x; }, x => x[0] > 11)[0]);
                    Show(() => Matching(items, x => { log = log * 31 + x[0]; return x; }, null!)[0]);
                    Show(() => First(Array.Empty<string>(), x => x)?.Length ?? -1);
                }
            }

            void Show(Func<long> go)
            {
                log = 0;
                try { Console.WriteLine(go() + " " + log); }
                catch (ArgumentNullException thrown) { Console.WriteLine(thrown.ParamName + " " + log); }
            }

            static T? First<T>(T[] items, Func<T, T> map) => items.Select(map).FirstOrDefault();

            static T? Last<T>(T[] items, Func<T, T> map) => items.Select(map).LastOrDefault();

            static T? At<T>(T[] items, Func<T, T> map) => items.Select(map).ElementAtOrDefault(1);

            static T Given<T>(T[] items, Func<T, T> map, T other) => items.Select(map).FirstOrDefault(other);

            static T? Matching<T>(T[] items, Func<T, T> map, Func<T, bool> test) =>
                items.Select(map).FirstOrDefault(test);

            [InlineArray(100)]
            struct Big
            {
                private long _first;

                public static Big Of(int value)
                {
                    var made = default(Big);
                    made[0] = value;
                    return made;
                }
            }
            """);
    }

    private static bool Absent(MethodDeclarationSyntax member) =>
        ((ClassDeclarationSyntax)member.Parent!).Identifier.Text.StartsWith("Absent", StringComparison.Ordinal);

    private static IEnumerable<MethodDeclarationSyntax> Members(SyntaxNode node, string name) =>
        node.DescendantNodes().OfType<MethodDeclarationSyntax>().Where(method => method.Identifier.Text == name
            && method.Body is not null && method.Parent is ClassDeclarationSyntax);

    private static IEnumerable<MethodDeclarationSyntax> Forwarders(SyntaxNode node, string name) =>
        node.DescendantNodes().OfType<MethodDeclarationSyntax>().Where(method => method.Identifier.Text == name
            && method.ParameterList.Parameters.FirstOrDefault()?.Modifiers.ToString() == "this");

    private static IEnumerable<string> Methods(SyntaxNode node) =>
        node.DescendantNodes().OfType<MethodDeclarationSyntax>().Select(method => method.Identifier.Text);

    // A carrier looked up in the method and then given a second local: one more slot in the frame of the first tier.
    private static IEnumerable<string> Renamed(SyntaxNode tree) =>
        from method in tree.DescendantNodes().OfType<MethodDeclarationSyntax>()
        let named = method.DescendantNodes().OfType<SingleVariableDesignationSyntax>().Select(of => of.Identifier.Text)
            .Concat(method.DescendantNodes().OfType<VariableDeclaratorSyntax>().Select(of => of.Identifier.Text))
            .ToHashSet()
        from local in method.DescendantNodes().OfType<VariableDeclaratorSyntax>()
        where local.Identifier.Text == "chain"
            && local.Initializer?.Value is IdentifierNameSyntax other && named.Contains(other.Identifier.Text)
        select method.Identifier.Text + ": " + local;

    // The locals of the bodies that run while the size-optimised System.Linq is off.
    private static IEnumerable<VariableDeclaratorSyntax> Items(SyntaxNode tree) =>
        tree.DescendantNodes().OfType<VariableDeclaratorSyntax>().Where(local => local.Identifier.Text == "item"
            && !Named(local).EndsWith("Compact", StringComparison.Ordinal));

    private static bool StandsDown(IfStatementSyntax test) =>
        test.Condition.ToString().StartsWith("Mode.IsSizeOptimized", StringComparison.Ordinal);

    private static string Named(SyntaxNode node) =>
        node.Ancestors().OfType<MethodDeclarationSyntax>().First().Identifier.Text;

    private static ChainPlan Closed(string chain, TerminalKind kind, RootKind root) =>
        Rooted(EmitterPlans.Build(chain, kind), root);

    private static ChainPlan Rooted(ChainPlan plan, RootKind root) =>
        plan with { Root = root };

    private static SyntaxNode Parse(ChainPlan plan) => Document(Emitter.Emit(plan).Render());

    private static SyntaxNode Document(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();
}
