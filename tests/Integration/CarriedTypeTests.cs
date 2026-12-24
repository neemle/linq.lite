using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CarriedTypeTests
{
    private const string Throwing =
        "Where(x => x.V < 3 ? H.Hit(true) : throw new InvalidOperationException(\"row\")).";

    private static readonly CarriedKind[] Kinds = [CarriedKind.Anonymous, CarriedKind.AnonymousOfATypeParameter];

    private static readonly OperatorKind[] Straight =
        [OperatorKind.Where, OperatorKind.WhereIndexed, OperatorKind.Skip, OperatorKind.Take];

    public static TheoryData<string> Names
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var kind in Kinds)
            {
                data.Add(kind.Name);
            }

            return data;
        }
    }

    private static IEnumerable<CarriedRow> Failing =>
        from root in Enum.GetValues<RootKind>()
        from call in new[] { "Count()", "ToList()", "First(x => x.V > 2)" }
        select new CarriedRow(root, Throwing + call);

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryChainWithoutASelectIsInterceptedAndAnswersAsSystemLinq(string name) =>
        AssertIntercepted(Kind(name), [.. CarriedRow.Over(Straight), .. Failing]);

    [Fact]
    public void AProgramWhoseOnlyChainIsOverAnAnonymousTypeCompilesAndNamesNoTypeOfTheConsumer()
    {
        var source = CarriedPrograms.Of(
            CarriedKind.Anonymous, [new CarriedRow(RootKind.Array, "Where(x => x.V > 1).Count()")]);

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.Equal(2, Parity.InterceptorCount(result));
        Assert.DoesNotContain("nonymous", Assert.Single(result.GeneratedSources), StringComparison.Ordinal);
    }

    private static CarriedKind Kind(string name) => Kinds.Single(kind => kind.Name == name);

    private static void AssertIntercepted(CarriedKind kind, IReadOnlyCollection<CarriedRow> rows)
    {
        var source = CarriedPrograms.Of(kind, rows);
        var run = Harness.Report(source);

        Parity.AssertIntercepted(Harness.Classic(source), run.Result);

        Assert.Null(run.Result.Failure);
        var chains = ReportReader.Chains(run.Report).ToList();
        Assert.Equal(rows.Count, chains.Count);
        Assert.All(chains, chain => Assert.Equal(
            (ReportDescriptors.InterceptedId, string.Empty, chain.Chain), (chain.Id, chain.Reason, chain.Chain)));
    }
}
