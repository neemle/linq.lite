// Rule 803 FULL pass of LINQ-527, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SkipLastContinuationAttackTests
{
    [Fact]
    public void SkipLastAfterWhereIsIntercepted()
    {
        string source = LaterOperatorPrograms.Wrap(["a.Where(p).SkipLast(1).Count()"]);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(source, "SkipLast");
    }
}
