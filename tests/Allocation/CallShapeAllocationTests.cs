using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CallShapeAllocationTests
{
    private static readonly string[] Terminals = ["Count", "Sum", "CountPredicate", "AnyPredicate", "AllPredicate"];

    public static TheoryData<string, bool, string> Zero => Cases(zero: true);

    public static TheoryData<string, bool, string> PerCall => Cases(zero: false);

    [Theory]
    [MemberData(nameof(Zero))]
    public void ShapeThatCreatesNoDelegatePerCallAllocatesNothingWithTheGeneratorOn(
        string name,
        bool overList,
        string terminal)
    {
        var source = CallShapePrograms.Allocation(CallShapes.Named(name), overList, terminal);

        var generated = Rewritten(source, terminal);
        var classic = Measure(Harness.Classic(source));

        Report(name, overList, terminal, classic, generated);
        Assert.True(classic.Worst > 0, "System.Linq allocates for " + name);
        Assert.Equal(0, generated.Worst);
        Assert.Equal(0, generated.Total);
    }

    [Theory]
    [MemberData(nameof(PerCall))]
    public void ShapeThatCreatesADelegatePerCallAllocatesNoMoreWithTheGeneratorOnThanOff(
        string name,
        bool overList,
        string terminal)
    {
        var source = CallShapePrograms.Allocation(CallShapes.Named(name), overList, terminal);

        var generated = Rewritten(source, terminal);
        var classic = Measure(Harness.Classic(source));

        Report(name, overList, terminal, classic, generated);
        Assert.True(generated.Worst > 0, "the delegate of " + name + " is created at every call");
        Assert.True(generated.Total <= classic.Total, "on " + generated.Total + " bytes, off " + classic.Total);
        Assert.True(generated.Worst <= classic.Worst);
    }

    private static TheoryData<string, bool, string> Cases(bool zero)
    {
        var data = new TheoryData<string, bool, string>();
        foreach (var shape in CallShapes.All.Where(shape => shape.ZeroBytes == zero))
        {
            foreach (var overList in new[] { false, true })
            {
                foreach (var terminal in Terminals)
                {
                    data.Add(shape.Name, overList, terminal);
                }
            }
        }

        return data;
    }

    // Without the proof a chain left to System.Linq passes: it allocates no more than itself.
    private static Measurement Rewritten(string source, string terminal)
    {
        var run = Harness.Report(source);
        Parity.AssertProven(run, ["a.Where(p).Select(f)." + CallShapePrograms.LinkName(terminal) + "()"]);
        return Measure(run.Result);
    }

    private static Measurement Measure(HarnessResult result)
    {
        Assert.Null(result.Failure);
        return Measurement.Of(result);
    }

    private static void Report(string name, bool overList, string terminal, Measurement classic, Measurement generated)
    {
        var text = (overList ? "list " : "array ") + name + " Where.Select." + terminal
            + " over " + CallShapePrograms.AllocationElements + " elements, worst call and total of "
            + CallShapePrograms.AllocationCalls + " calls in bytes: generator off " + classic.Describe()
            + ", generator on " + generated.Describe();
        TestContext.Current.TestOutputHelper?.WriteLine(text);
    }
}
