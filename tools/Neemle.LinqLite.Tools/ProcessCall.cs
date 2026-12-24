using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record ProcessCall(string File, IReadOnlyList<string> Arguments)
{
    public IReadOnlyDictionary<string, string>? Variables { get; init; }

    public string? Folder { get; init; }

    public bool ClearVariables { get; init; }

    public bool Inherited { get; init; }

    public string? OutputFile { get; init; }

    public string? ErrorFile { get; init; }
}
