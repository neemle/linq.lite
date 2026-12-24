using System;

namespace Neemle.LinqLite.Tools;

internal sealed record TrxCase(string Name, TimeSpan Duration, string Outcome = "", string Message = "")
{
    public const string Passed = "Passed";

    public const string Failed = "Failed";

    public const string NotExecuted = "NotExecuted";

    public string Class
    {
        get
        {
            var open = Name.IndexOf('(', StringComparison.Ordinal);
            var head = open < 0 ? Name : Name[..open];
            var dot = head.LastIndexOf('.');
            return dot < 0 ? head : head[..dot];
        }
    }
}
