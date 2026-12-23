using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ComplexityReport
{
    public static string Line(string path, FunctionCount function, int limit)
    {
        var points = function.Points
            .GroupBy(point => point.Label)
            .Select(group => $"{group.Key} at {string.Join(' ', group.Select(point => point.Line))}");
        var where = $"{path}({function.FirstLine}-{function.LastLine}): {function.Name}";
        return $"{where}: complexity {function.Complexity} (limit {limit}): {string.Join(", ", points)}";
    }
}
