using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal sealed class ReportChain
{
    private ReportChain(ImmutableArray<InvocationExpressionSyntax> links, ExpressionSyntax? root)
    {
        Links = links;
        Root = root;
    }

    public ImmutableArray<InvocationExpressionSyntax> Links { get; }

    public ExpressionSyntax? Root { get; }

    public InvocationExpressionSyntax Outermost => Links[^1];

    public bool Conditional => Root is null;

    public bool RootIsQuery => Root is not null && ReportSyntax.Unparenthesized(Root) is QueryExpressionSyntax;

    public string Text
    {
        get
        {
            var names = Links.Select(LinkName.Of);
            return RootIsQuery ? string.Join(".", names.Prepend(ReportSyntax.QueryName)) : string.Join(".", names);
        }
    }

    public static ReportChain From(SemanticModel model, InvocationExpressionSyntax outermost, CancellationToken cancellationToken)
    {
        var links = ImmutableArray.CreateBuilder<InvocationExpressionSyntax>();
        var current = outermost;
        while (true)
        {
            links.Add(current);
            if (current.Expression is not MemberAccessExpressionSyntax member)
            {
                links.Reverse();
                return new ReportChain(links.ToImmutable(), null);
            }

            if (member.Expression is InvocationExpressionSyntax next && ReportSyntax.IsEnumerableCall(model, next, cancellationToken))
            {
                current = next;
                continue;
            }

            links.Reverse();
            return new ReportChain(links.ToImmutable(), member.Expression);
        }
    }
}
