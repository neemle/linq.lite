using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration;

public sealed record HarnessResult(
    ImmutableArray<Diagnostic> Diagnostics,
    ImmutableArray<string> GeneratedSources,
    ImmutableArray<string> GeneratedNames,
    string Output,
    int GeneratorsRun,
    string Error,
    ProgramFailure? Failure);
