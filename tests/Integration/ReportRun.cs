using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration;

public sealed record ReportRun(HarnessResult Result, ImmutableArray<Diagnostic> Report);
