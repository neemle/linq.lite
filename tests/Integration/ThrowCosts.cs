namespace LinqLite.Integration.Tests;

internal sealed record ThrowCosts(long Throwing, long AfterThrow, long Second, long WorstAfterThrow, long WorstSecond)
{
    public static ThrowCosts Of(HarnessResult result)
    {
        Xunit.Assert.Null(result.Failure);
        var parts = result.Output.Trim().Split(' ').Select(long.Parse).ToArray();
        return new ThrowCosts(parts[0], parts[1], parts[2], parts[3], parts[4]);
    }

    public override string ToString() =>
        Throwing + ", " + AfterThrow + ", " + Second + ", " + WorstAfterThrow + ", " + WorstSecond;
}
