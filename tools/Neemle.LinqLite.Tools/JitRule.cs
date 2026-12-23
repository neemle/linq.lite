using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class JitRule
{
    private const string Message = "FAIL generator on executes more instructions than off in JIT";

    public static IEnumerable<string> Failures(IEnumerable<ScenarioMeasure> rows)
    {
        return rows.Where(Gated).Where(Worse).Select(r => $"{Message}: {r.Name} {r.Mark} {r.NetsText()}");
    }

    public static bool Gated(ScenarioMeasure row)
    {
        return row.Gated && !JitInformational.Contains(row.Name);
    }

    public static bool Worse(ScenarioMeasure row)
    {
        return row.NetOf(InstrBinaries.OnJit) > row.NetOf(InstrBinaries.OffJit);
    }
}
