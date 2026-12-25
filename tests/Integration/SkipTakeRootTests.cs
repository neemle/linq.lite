using LinqLite.Emit;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SkipTakeRootTests
{
    private static readonly string[] Counts = ["int.MinValue", "-1", "0", "1", "3", "4", "5", "int.MaxValue"];

    public static TheoryData<string> Sources =>
    [
        "Enumerable.Range(2, 4)", "Enumerable.Range(int.MaxValue - 3, 4)", "Enumerable.Range(int.MinValue, 4)",
        "Enumerable.Repeat(3, 4)", "Enumerable.Range(2, 4).Select(x => T.F(x))",
        "Enumerable.Repeat(3, 4).Select(x => T.F(x))",
    ];

    [Theory]
    [MemberData(nameof(Sources))]
    public void EveryCountLeavesTheElementsAndTheLambdaCallsOfSystemLinq(string source) =>
        Parity.Intercepted(RootPrograms.Running(
        [
            .. from count in Counts
               from links in new[]
               {
                   ".Skip(" + count + ")", ".Take(" + count + ")", ".Skip(1).Take(" + count + ")",
                   ".Take(3).Skip(" + count + ")",
               }
               select "T.List(" + source + links + ".ToList())",
        ]));

    [Theory]
    [MemberData(nameof(Sources))]
    public void ANarrowedStateAnswersEveryTerminalFromTheElementsThatAreLeft(string source) =>
        Parity.Intercepted(RootPrograms.Running(
        [
            .. new[]
            {
                "Count()", "Any()", "First()", "Last()", "Min()", "Max()", "ElementAt(1)", "ElementAtOrDefault(2)",
                "Contains(3)", "Single()", "Aggregate((left, x) => left - x)", "Last(x => T.P(x))",
                "First(x => T.P(x))",
            }.Select(asked => source + ".Skip(1).Take(2)." + asked),
            "T.Array(" + source + ".Skip(1).Take(2).ToArray())",
            source + ".Skip(3).Single()",
        ]));

    [Fact]
    public void LongChainsNarrowTheRootBehindEveryObjectOfTheCarrier() => Parity.Intercepted(RootPrograms.Running(
        "T.List(Enumerable.Range(1, 20).Skip(2).Select(x => T.F(x)).Take(9).Select(x => x + 1).Skip(3).ToList())",
        "T.List(Enumerable.Range(1, 20).Select(x => x + 1).Skip(2).Skip(3).Take(9).Take(5).Skip(1).ToList())",
        "T.List(Enumerable.Range(1, 9).Skip(2).Where(x => T.P(x)).Skip(1).Take(2).Select(x => x + 1).ToList())",
        "T.List(Enumerable.Repeat(3, 9).Select(x => T.F(x)).Skip(2).Select(x => x + 1).Take(3).Skip(1).ToList())",
        "Enumerable.Range(1, 9).Select(x => T.F(x)).Skip(2).Select(x => x + 1).Skip(99).Select(x => x + 2).Sum()",
        "Enumerable.Range(1, 9).Select(x => T.F(x)).Skip(2).Select(x => x + 1).Take(0).Where(x => T.P(x)).Count()"));

    [Fact]
    public void ACountBehindAWrapperAndAnIndexLinkMovesNoBoundOfTheRoot() => Parity.Intercepted(RootPrograms.Running(
        "Enumerable.Range(1, 3).Concat(Enumerable.Range(7, 2)).Select((x, i) => x * 10 + i).Skip(4).Last()",
        "Enumerable.Repeat(3, 1).Append(7).Where((x, i) => i >= 0).Take(2).Sum()"));

    [Fact]
    public void ACollapsedChainIsTheSharedEmptyArrayAndItsSiteWorksAgain() => Parity.Intercepted(RootPrograms.Of("""
        for (var round = 0; round < 4; round++)
        {
            var skipped = round % 2 == 0 ? 9 : 1;
            var numbers = Enumerable.Range(round, 3).Skip(skipped).ToArray();
            Console.WriteLine(numbers.Length + " " + ReferenceEquals(numbers, Array.Empty<int>()));
            var texts = Enumerable.Repeat("a", 3).Select(x => x + round).Take(skipped - 9).ToArray();
            Console.WriteLine(texts.Length + " " + ReferenceEquals(texts, Array.Empty<string>()));
        }
        """));

    [Theory]
    [InlineData("RK", "_skip0")]
    [InlineData("RT", "_take0")]
    [InlineData("RSK", "_skip1")]
    public void ALinkThatNarrowsHoldsNoCount(string chain, string field)
    {
        var text = Emitter.Emit(EmitterPlans.Build(chain, TerminalKind.Sum)).Render();

        Assert.DoesNotContain(field, text, StringComparison.Ordinal);
    }

    // The size-optimised body needs the count: the carrier holds it, its link stores it and no other body reads it.
    [Fact]
    public void ACountOfTheSizeOptimisedBodyIsHeldAndNoOtherBodyReadsIt()
    {
        var text = Emitter.Emit(EmitterPlans.Build("ESSST", TerminalKind.Sum)).Render();

        var cancel = TestContext.Current.CancellationToken;
        var parsed = CSharpSyntaxTree.ParseText(
            text, new CSharpParseOptions(LanguageVersion.Latest), cancellationToken: cancel);
        var nodes = parsed.GetRoot(cancel).DescendantNodes().ToList();
        Assert.Single(
            nodes.OfType<FieldDeclarationSyntax>().SelectMany(field => field.Declaration.Variables),
            variable => variable.Identifier.Text == "_take3");
        var users = nodes.OfType<IdentifierNameSyntax>().Where(name => name.Identifier.Text == "_take3")
            .Select(name => name.Ancestors().OfType<MethodDeclarationSyntax>().First().Identifier.Text);
        Assert.Equal(["Sum4Compact", "Take3"], users.Distinct().Order(StringComparer.Ordinal));
    }
}
