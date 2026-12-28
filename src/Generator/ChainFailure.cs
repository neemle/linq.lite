using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RefusalReason = LinqLite.Emit.RefusalReason;

namespace LinqLite.Generator;

// A chain the generator failed on stays on System.Linq and is named, so the other chains keep their interception.
internal sealed record ChainFailure(string Position, string Error)
{
    public static ChainFailure Of(InvocationExpressionSyntax chain, Exception error)
    {
        var place = chain.GetLocation().GetLineSpan();
        var start = place.StartLinePosition;
        return Of($"{place.Path}({start.Line + 1},{start.Character + 1})", error);
    }

    public static ChainFailure Of(string position, Exception error) =>
        new(position, error.GetType().Name + ": " + error.Message.ReplaceLineEndings(" "));

    public static ChainFailure Unsound(string position, string fault) =>
        new(position, nameof(RefusalReason.GeneratedCodeNotSound) + ": " + fault.ReplaceLineEndings(" "));

    public Diagnostic ToDiagnostic() =>
        Diagnostic.Create(ReportDescriptors.ChainFailed, Location.None, Position, Error);
}
