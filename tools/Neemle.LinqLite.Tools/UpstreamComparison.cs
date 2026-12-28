using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed record UpstreamComparison(
    UpstreamTally On,
    UpstreamTally Off,
    int Unclassified,
    IReadOnlyList<UpstreamFailure> OnlyOn,
    IReadOnlyList<string> Both,
    IReadOnlyList<string> OnlyOff,
    IReadOnlyList<string> NoLongerFailing)
{
    public static UpstreamComparison Of(UpstreamRun off, UpstreamRun on, IReadOnlyDictionary<string, string> table)
    {
        var onlyOn = UpstreamNames.Minus(on.Failed, off.Failed);
        var marked = onlyOn.Select(name => UpstreamClassified.Mark(name, table)).ToList();
        var unpassed = on.Cases.Where(c => c.Outcome != TrxCase.Passed).Select(c => c.Name).ToList();
        var gone = table.Keys.Where(row => !unpassed.Any(name => UpstreamClassified.Covers(row, name)));
        return new UpstreamComparison(
            UpstreamTally.Of(on, off),
            UpstreamTally.Of(off, on),
            marked.Count(failure => failure.Class == UpstreamClassified.None),
            marked,
            UpstreamNames.Minus(on.Failed, onlyOn),
            UpstreamNames.Minus(off.Failed, on.Failed),
            on.Cut is null ? [.. gone.Order(System.StringComparer.Ordinal)] : []);
    }
}
