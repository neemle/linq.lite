using System.Linq;

namespace LinqLite.Generator;

internal static class ChainText
{
    public static string Of(ChainWalk walk)
    {
        var names = walk.Links.Select(LinkName.Of);
        return ReportSyntax.IsQuery(walk.Root) ? string.Join(".", names.Prepend(ReportSyntax.QueryName))
            : string.Join(".", names);
    }
}
