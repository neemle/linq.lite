using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using EmitLocation = LinqLite.Emit.Location;

namespace LinqLite.Generator;

// The site record of a clause link: where a portable PDB shows its lambda, and its place among the links of the chain.
internal static class QueryRecords
{
    private const int Version = 1;

    private const int Named = 16;

    public static bool IsTaken(SyntaxNode link) =>
        link is InvocationExpressionSyntax or WhereClauseSyntax or SelectClauseSyntax;

    // Null when a PDB cannot name the lambda: two trees of one text, a hidden line, or a line of another file.
    public static EmitLocation? Anchor(SemanticModel model, SyntaxNode clause, CancellationToken cancellationToken)
    {
        var body = clause is WhereClauseSyntax where ? where.Condition : ((SelectClauseSyntax)clause).Expression;
        var place = body.GetLocation();
        var written = place.GetLineSpan();
        var mapped = place.GetMappedLineSpan();
        var algorithm = body.SyntaxTree.GetText(cancellationToken).ChecksumAlgorithm;
        if (mapped.HasMappedPath
            || body.SyntaxTree.GetLineVisibility(body.SpanStart, cancellationToken) == LineVisibility.Hidden
            || algorithm is not (SourceHashAlgorithm.Sha1 or SourceHashAlgorithm.Sha256)
            || DuplicatedTrees.Of(model.Compilation, cancellationToken).Contains(body.SyntaxTree))
        {
            return null;
        }

        // A PDB states the position #line gives, in the document of the tree while no other file is named.
        var start = mapped.StartLinePosition;
        return new EmitLocation(
            Version,
            (start.Line + 1) + ";" + (start.Character + 1),
            written.ToString(),
            SiteKind.QueryClause);
    }

    // The data of version 1: chain;link;links;method;algorithm;checksum;line;column.
    public static ChainPlan Filled(ChainWalk walk, ChainPlan plan, CancellationToken cancellationToken)
    {
        var links = plan.Stages.Count(stage => stage.Location.Kind == SiteKind.QueryClause);
        if (links == 0)
        {
            return plan;
        }

        var end = walk.Links[^1];
        var text = end.SyntaxTree.GetText(cancellationToken);
        var checksum = string.Concat(text.GetChecksum().Select(value => value.ToString("x2")));
        var chain = checksum.Substring(0, Named) + "." + end.SpanStart + "." + end.Span.Length;
        var algorithm = text.ChecksumAlgorithm == SourceHashAlgorithm.Sha1 ? "SHA1" : "SHA256";
        var stages = plan.Stages.ToList();
        var link = 0;
        for (var index = 0; index < stages.Count; index++)
        {
            var stage = stages[index];
            if (stage.Location.Kind == SiteKind.QueryClause)
            {
                var method = stage.Operator == OperatorKind.Where ? "Where" : "Select";
                var data = string.Join(";", chain, link++, links, method, algorithm, checksum, stage.Location.Data);
                stages[index] = stage with { Location = stage.Location with { Data = data } };
            }
        }

        return plan with { Stages = EquatableArray.From(stages) };
    }
}
