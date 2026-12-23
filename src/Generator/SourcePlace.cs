using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace LinqLite.Generator;

public readonly record struct SourcePlace(string Path, TextSpan Span, LinePositionSpan Lines)
{
    public static SourcePlace Of(SyntaxNode node)
    {
        var location = node.GetLocation();
        return new SourcePlace(location.SourceTree?.FilePath ?? string.Empty, location.SourceSpan,
            location.GetLineSpan().Span);
    }

    public Location ToLocation() => Location.Create(Path, Span, Lines);
}
