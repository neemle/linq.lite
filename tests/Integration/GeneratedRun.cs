using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration;

public sealed record GeneratedRun(
    Compilation Output,
    ImmutableArray<Diagnostic> DriverDiagnostics,
    ImmutableArray<string> Sources,
    ImmutableArray<string> Names);
