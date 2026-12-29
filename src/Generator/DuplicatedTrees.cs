using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class DuplicatedTrees
{
    private static readonly ConditionalWeakTable<Compilation, IReadOnlySet<SyntaxTree>> Known = new();

    public static IReadOnlySet<SyntaxTree> Of(Compilation compilation, CancellationToken cancellationToken) =>
        Known.TryGetValue(compilation, out var known) ? known : Indexed(compilation, cancellationToken);

    // A method of its own, so that only a miss makes the callback that holds the token.
    private static IReadOnlySet<SyntaxTree> Indexed(Compilation compilation, CancellationToken cancellationToken) =>
        Known.GetValue(compilation, key => Find(key.SyntaxTrees, cancellationToken));

    private static HashSet<SyntaxTree> Find(IEnumerable<SyntaxTree> trees, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return
        [
            .. trees.GroupBy(tree => tree.Length)
                .Where(sameLength => sameLength.Skip(1).Any())
                .SelectMany(sameLength => sameLength.GroupBy(tree => ContentOf(tree, cancellationToken)))
                .Where(sameContent => sameContent.Skip(1).Any())
                .SelectMany(sameContent => sameContent),
        ];
    }

    private static EquatableArray<byte> ContentOf(SyntaxTree tree, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return new EquatableArray<byte>(tree.GetText(cancellationToken).GetContentHash());
    }
}
