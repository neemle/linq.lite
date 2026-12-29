using System.Runtime.CompilerServices;
using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class LeftOutChainsTests
{
    // These depend on the project, not on a chain: its language version, its types, two files of one text.
    private static readonly RefusalReason[] OfTheProject =
    [
        RefusalReason.LanguageVersionNotSupported, RefusalReason.ReservedNameTaken,
        RefusalReason.LocationNotInterceptable,
    ];

    // The front end writes no type text that the emitter cannot read, so no program is refused for one.
    private static readonly RefusalReason[] OfAPlanAlone =
        [RefusalReason.RootElementNotSupported, RefusalReason.TypeTextNotSupported];

    // Only a defect of the emitter gives this one, so no program is refused for it; ModelCheckTests proves the check.
    private static readonly RefusalReason[] OfADefect = [RefusalReason.GeneratedCodeNotSound];

    [Fact]
    public void EveryLeftOutChainIsReportedRefusedWithItsReasonAndBehavesAsSystemLinq()
    {
        var source = LeftOutChains.Source();

        var classic = Harness.Classic(source);
        var run = Harness.Report(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Null(classic.Failure);
        var chains = ReportReader.Chains(run.Report).ToLookup(chain => LineAt(source, chain.Start));
        var wrong = LeftOutChains.All.Where(entry => !IsRefused(entry, chains[entry.Line]))
            .Select(entry => entry.Name + ": " + string.Join(", ", chains[entry.Line].Select(Shown)));
        Assert.True(!wrong.Any(), "not refused as listed:\n" + string.Join('\n', wrong));
        Assert.Empty(run.Result.Diagnostics);
        Assert.Empty(run.Result.GeneratedSources);
        Parity.AssertSame(classic, run.Result);
    }

    [Fact]
    public void EveryEntryHasANameAndAProgramOfItsOwn()
    {
        Assert.Distinct(LeftOutChains.All.Select(entry => entry.Name));
        Assert.Distinct(LeftOutChains.All.Select(entry => entry.Line));
    }

    [Fact]
    public void EveryMethodOfSystemLinqIsInTheUnitTableOrOnTheList()
    {
        var held = Enum.GetValues<OperatorKind>().Where(LaterOperators.Offered).Select(OperatorTraits.Method)
            .Concat(TerminalForms.Methods).Append(nameof(Enumerable.AsEnumerable));

        var left = typeof(Enumerable).GetMethods()
            .Where(method => method.IsDefined(typeof(ExtensionAttribute), false))
            .Select(method => method.Name)
            .Except(held)
            .Except(LeftOutChains.All.Select(entry => entry.Name));

        Assert.Empty(left);
    }

    [Fact]
    public void TheLinksLeftOutAroundAnIndexFormAreTheLinksTheUnitTableRefuses()
    {
        Assert.Equal(LeftOutChains.RefusedCells.Order(), LeftOutChains.ListedCells.Order());
    }

    // A chain that gets generated code leaves the list: these left it.
    [Theory]
    [InlineData("Print(a.Select((x, i) => T.F(x) + i).Select(x => T.F(x)).Append(1).ToList());")]
    [InlineData("Print(a.Select((x, i) => T.F(x) + i).Select(x => T.F(x)).Prepend(1).ToList());")]
    [InlineData("Print(a.Select((x, i) => T.F(x) + i).Select(x => T.F(x)).Concat(new[] { 1, 3 }).ToList());")]
    [InlineData("Print(new List<int>(a).Select((x, i) => T.F(x) + i).Select(x => T.F(x)).Append(1).ToList());")]
    [InlineData("Print(new List<int>(a).Select((x, i) => T.F(x) + i).Select(x => T.F(x)).Prepend(1).ToList());")]
    [InlineData("Print(new List<int>(a).Select((x, i) => T.F(x) + i).Select(x => T.F(x))"
        + ".Concat(new[] { 1, 3 }).ToList());")]
    [InlineData("Console.WriteLine(new[] { \"a\" }.Skip(0).Where<object>(x => true).Count());")]
    [InlineData("Console.WriteLine(a.Select(x => \"s\" + x).Aggregate<object>((t, x) => x));")]
    [InlineData("static T Go<T>(T[] s, Func<T, int, bool> p, Func<T, T> f, T seed, Func<T, T, T> g) => "
        + "s.Where(p).Select(f).Aggregate(seed, g); "
        + "Console.WriteLine(Go(a, (x, i) => i > 0, x => T.F(x), 1, (t, x) => t + x));")]
    [InlineData("Console.WriteLine(new HashSet<int>(a).Append(1).Count());")]
    [InlineData("Console.WriteLine(a.Where(x => T.P(x)).RightJoin(new[] { 1, 3 }, x => x, y => y, (x, y) => y)"
        + ".Count());")]
    [InlineData("static T Go<T>(T[] s) => s.Append(s[0]).First(); Console.WriteLine(Go(a));")]
    public void AChainThatLeftTheListIsInterceptedAndAnswersAsSystemLinq(string statement)
    {
        const string Print = "\nstatic void Print(IEnumerable<int> all)\n"
            + "{\n    foreach (var v in all) Console.WriteLine(v);\n}";
        var printer = statement.StartsWith("Print", StringComparison.Ordinal) ? Print : string.Empty;
        var source = ChainPrograms.Wrap(ChainPrograms.Array(5), statement + printer);

        var run = Harness.Report(source);

        Assert.All(ReportReader.Chains(run.Report),
            chain => Assert.Equal(ReportDescriptors.InterceptedId, chain.Id));
        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
    }

    [Fact]
    public void EveryReasonAChainIsRefusedForHasAnEntry()
    {
        var reasons = LeftOutChains.All.Select(entry => entry.Reason);

        Assert.Empty(Enum.GetValues<RefusalReason>().Except(OfTheProject).Except(OfAPlanAlone)
            .Except(OfADefect).Except(reasons));
    }

    private static bool IsRefused(LeftOutChain entry, IEnumerable<ReportItem> chains) =>
        chains.Any(chain => (chain.Reason, chain.Link) == (entry.Reason.ToString(), entry.Link))
        && chains.All(chain => chain.Id == ReportDescriptors.RefusedId);

    private static string Shown(ReportItem chain) => chain.Outcome + " " + chain.Reason + " " + chain.Link;

    private static string LineAt(string source, int start)
    {
        var first = source.LastIndexOf('\n', start) + 1;
        return source[first..source.IndexOf('\n', start)];
    }
}
