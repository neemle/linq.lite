using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record FunctionCount(string Name, int FirstLine, int LastLine, IReadOnlyList<DecisionPoint> Points)
{
    public int Complexity => Points.Count + 1;
}
