using Microsoft.CodeAnalysis.Text;

namespace LinqLite.Integration;

public sealed record CallSite(TextSpan Span, string Data);
