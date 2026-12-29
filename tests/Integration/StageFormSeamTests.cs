using LinqLite.Emit;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Xunit;

namespace LinqLite.Integration.Tests;

// The seam the later operators stand on: a form for every kind of link, the scopes a link opens over the rest of
// the loop body, leaving a walk from under an inner loop, and the try/finally only a held cursor asks for.
public sealed class StageFormSeamTests
{
    private const string Nested = """
        int[][] groups = { new[] { 1, 3 }, new[] { 5, 2, 7 }, new[] { 9 } };

        """;

    [Fact]
    public void EveryKindOfLinkHasAForm()
    {
        var missing = Enum.GetValues<OperatorKind>().Where(kind => !Registered(kind)).ToList();

        Assert.True(missing.Count == 0, "no form for " + string.Join(", ", missing));
    }

    [Fact]
    public void AScopeTakesTheStatementsAfterItsMarkAndTheInnermostClosesFirst()
    {
        CsStatement first = Named("first"), second = Named("second"), third = Named("third");
        CsStatement wrappedOuter = Named("outer"), wrappedInner = Named("inner"), later = Named("later");
        List<string> closed = [];
        List<CsStatement> body = [first];
        List<CsStatement> outerRest = [], innerRest = [];
        LoopScopes.Open(body, rest =>
        {
            closed.Add("outer");
            outerRest = rest;
            return ([wrappedOuter], [later]);
        });
        body.Add(second);
        LoopScopes.Open(body, rest =>
        {
            closed.Add("inner");
            innerRest = rest;
            return ([wrappedInner], []);
        });
        body.Add(third);

        var (loop, after) = LoopScopes.Closed(body);

        Assert.Equal(["inner", "outer"], closed);
        Assert.Equal([third], innerRest);
        Assert.Equal([second, wrappedInner], outerRest);
        Assert.Equal([first, wrappedOuter], loop);
        Assert.Equal([later], after);
    }

    [Theory]
    [InlineData("Count()")]
    [InlineData("ToList()")]
    [InlineData("Sum()")]
    [InlineData("First()")]
    [InlineData("Last()")]
    public void LeavingFromUnderAnInnerLoopReachesTheTerminalsNormalEnd(string terminal)
    {
        string[] chains =
        [
            "groups.SelectMany(x => x).TakeWhile(q)." + terminal,
            "groups.SelectMany(x => x).TakeWhile(x => { Console.Write(x); return x < 1; })." + terminal,
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Nested), "TakeWhile");
    }

    [Fact]
    public void OnlyACursorThatIsDisposedPutsTheWalkInATryFinally()
    {
        const string plain = "a.Where(p).Select(f).Sum()";
        const string lazy = "a.Zip(Enumerable.Range(1, 3).Select(x => x)).Count()";

        Assert.DoesNotContain("finally", Generated(plain), StringComparison.Ordinal);
        Assert.Contains("finally", Generated(lazy), StringComparison.Ordinal);
    }

    private static string Generated(string chain) =>
        string.Concat(Harness.Run(LaterOperatorPrograms.Wrap([chain])).GeneratedSources);

    private static CsStatement Named(string name) => Cs.Statement(Cs.Id(name));

    private static bool Registered(OperatorKind kind)
    {
        try
        {
            return StageForms.Of(kind) is not null;
        }
        catch (KeyNotFoundException)
        {
            return false;
        }
    }
}
