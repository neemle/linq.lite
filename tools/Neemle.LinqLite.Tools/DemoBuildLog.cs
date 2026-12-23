using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static partial class DemoBuildLog
{
    public static string Info(string log, string mode)
    {
        if (!File.Exists(log))
        {
            throw new ToolFailure($"the build log is missing: {log.Safe()}");
        }

        var matches = File.ReadAllLines(log).Select(l => InfoLine().Match(l));
        var infos = matches.Where(m => m.Success && m.Groups[1].Value == mode).ToList();
        if (infos.Count != 1)
        {
            throw new ToolFailure($"{log.Safe()} holds {infos.Count} info lines of mode {mode}, expected one");
        }

        return infos[0].Groups[2].Value;
    }

    [GeneratedRegex(@"^\S+ (off|on): (sdk=.*bytes=[0-9]+ .*)$")]
    private static partial Regex InfoLine();
}
