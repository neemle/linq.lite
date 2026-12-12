using System.Text.RegularExpressions;
using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed partial class CheckedArithmeticTests
{
    private static readonly TerminalKind[] Terminals =
    [
        TerminalKind.Count,
        TerminalKind.Sum,
        TerminalKind.ToList,
        TerminalKind.CountPredicate,
        TerminalKind.AnyPredicate,
        TerminalKind.AllPredicate,
    ];

    public static TheoryData<bool, string, TerminalKind, string> Sites => new()
    {
        { false, "WS", TerminalKind.Count, "count = checked(count + 1);" },
        { false, "WS", TerminalKind.Sum, "sum = checked(sum + value1);" },
        { false, "WS", TerminalKind.CountPredicate, "countPredicate = checked(countPredicate + 1);" },
        { true, "W", TerminalKind.CountPredicate, "countPredicate = checked(countPredicate + 1);" },
        { true, "SS", TerminalKind.Count, "this._acc = checked(this._acc + 1);" },
        { true, "SS", TerminalKind.Sum, "this._acc = checked(this._acc + this._select1!(item));" },
        { true, "SS", TerminalKind.CountPredicate, "this._acc = checked(this._acc + 1);" },
        { true, "SW", TerminalKind.Count, "this._acc = checked(this._acc + 1);" },
        { true, "SW", TerminalKind.Sum, "this._acc = checked(this._acc + (int)(object)item!);" },
        { true, "SW", TerminalKind.CountPredicate, "this._acc = checked(this._acc + 1);" },
        { true, "SWS", TerminalKind.Sum, "this._acc = checked(this._acc + this._select2!(item));" },
        { true, "SWSW", TerminalKind.CountPredicate, "this._acc = checked(this._acc + 1);" },
    };

    public static TheoryData<bool, string, TerminalKind> AllPlans
    {
        get
        {
            var data = new TheoryData<bool, string, TerminalKind>();
            foreach (var chain in EmitterPlans.Chains)
            {
                foreach (var terminal in Terminals)
                {
                    data.Add(false, chain, terminal);
                    data.Add(true, chain, terminal);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Sites))]
    public void EveryAccumulatorAddOfEveryEmissionSiteIsCheckedArithmetic(
        bool generic,
        string chain,
        TerminalKind terminal,
        string expected)
    {
        var text = Emitter.Emit(Plan(generic, chain, terminal)).Render();

        Assert.Contains(expected, text, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(AllPlans))]
    public void NoAccumulatorIsAddedToOutsideTheCheckedArithmeticOfTheReference(
        bool generic,
        string chain,
        TerminalKind terminal)
    {
        var plan = Plan(generic, chain, terminal);
        if (!Emitter.Check(plan).Accepted)
        {
            return;
        }

        var text = Emitter.Emit(plan).Render();

        Assert.DoesNotMatch(PlainAdd(), text);
    }

    [Fact]
    public void ThePlainAddPatternSeesAPlainAddAndNeverACheckedOne()
    {
        Assert.Matches(PlainAdd(), "this._acc = this._acc + 1;");
        Assert.Matches(PlainAdd(), "count = count + 1;");
        Assert.DoesNotMatch(PlainAdd(), "this._acc = checked(this._acc + 1);");
        Assert.DoesNotMatch(PlainAdd(), "sum = checked(sum + value1);");
    }

    private static ChainPlan Plan(bool generic, string chain, TerminalKind terminal) =>
        generic ? EmitterPlans.Generic(chain, terminal) : EmitterPlans.Build(chain, terminal);

    [GeneratedRegex(@"(?<!checked\()(?:\bsum|\bcount|\bcountPredicate|this\._acc) \+ ")]
    private static partial Regex PlainAdd();
}
