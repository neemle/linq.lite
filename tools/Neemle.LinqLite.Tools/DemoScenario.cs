using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record DemoScenario(string Name, string At, IReadOnlyList<string> Calls)
{
    public bool Refused => Name.StartsWith("refused-", System.StringComparison.Ordinal);

    public (int Parts, int Refusals, int Calls) Split()
    {
        var (parts, refusals, intercepted, links) = (0, 0, 0, 0);
        foreach (var call in Calls)
        {
            links++;
            if (UnitOperators.Passes(call))
            {
                continue;
            }

            parts++;
            if (Refused || call == "Distinct")
            {
                refusals++;
            }
            else
            {
                intercepted += links;
            }

            links = 0;
        }

        return (parts, refusals, intercepted);
    }
}
