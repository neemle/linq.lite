using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration;

// What one compilation of the matrix gave: what breaks the consumer's build, the documents added, and the report.
public sealed record CompiledCell(
    ImmutableArray<Diagnostic> Broken, ImmutableArray<string> Sources, ImmutableArray<Diagnostic> Report);
