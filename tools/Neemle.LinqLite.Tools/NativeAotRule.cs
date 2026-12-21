using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class NativeAotRule
{
    private const string Message = "FAIL generator on executes more instructions than off in NativeAOT";

    public static IEnumerable<string> Failures(IEnumerable<ScenarioMeasure> rows)
    {
        return rows.Where(Worse).Select(r => $"{Message}: {r.Name} {r.Mark} {r.NetsText()}");
    }

    private static bool Worse(ScenarioMeasure row)
    {
        return row.Gated && row.NetOf(InstrBinaries.OnAot) > row.NetOf(InstrBinaries.OffAot);
    }
}
