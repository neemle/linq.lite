using System.Globalization;

namespace Neemle.LinqLite.Tools;

// Bytes from the caller to the first lambda call, calls of the site inside itself in 8 MB, and the row's own answer.
internal sealed record StackSample(long Gap, int Depth, string Answer)
{
    public static StackSample Parse(string name, string output)
    {
        var fields = output.Trim().Split(' ');
        if (fields.Length == 4 && fields[0] == name
            && long.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var gap)
            && int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out var depth)
            && gap > 0
            && depth > 0)
        {
            return new StackSample(gap, depth, fields[3]);
        }

        throw new ToolFailure($"{name}: no stack sample, the process answered: {output.Trim().Safe()}");
    }
}
