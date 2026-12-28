using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

internal sealed record LeftOutChain(string Name, string Statement, RefusalReason Reason, string Link)
{
    public string Line => "{ " + Statement + " }";
}
