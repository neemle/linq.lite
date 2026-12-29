using System.Runtime.CompilerServices;
using System.Text;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DuplicatedTreesTests
{
    private const string Twin = "class First { }";

    private const string SameLength = "class Other { }";

    private const string Longer = "class Another { }";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void OnlyTreesOfTheSameContentAreDuplicated()
    {
        var compilation = Compile(Twin, SameLength, Longer, Twin, Twin);

        var duplicated = DuplicatedTrees.Of(compilation, Token);

        Assert.Equal([true, false, false, true, true], compilation.SyntaxTrees.Select(duplicated.Contains));
    }

    [Fact]
    public void TheEncodingOfAFileIsNotItsContent()
    {
        var single = Compile(Twin);
        var other = single.SyntaxTrees.Single().WithChangedText(SourceText.From(Twin, Encoding.Unicode));
        var compilation = single.AddSyntaxTrees(other);

        Assert.Equal(2, DuplicatedTrees.Of(compilation, Token).Count);
    }

    [Fact]
    public void TheAnswerIsMadeOnceForACompilationAndAnewForTheNext()
    {
        var first = Compile(Twin, Twin);
        var next = first.RemoveSyntaxTrees(first.SyntaxTrees.Last());

        Assert.Same(DuplicatedTrees.Of(first, Token), DuplicatedTrees.Of(first, Token));
        Assert.NotEmpty(DuplicatedTrees.Of(first, Token));
        Assert.Empty(DuplicatedTrees.Of(next, Token));
    }

    [Fact]
    public void ACancelledSearchLeavesNoAnswerBehind()
    {
        var compilation = Compile(Twin, Twin);

        Assert.ThrowsAny<OperationCanceledException>(
            () => DuplicatedTrees.Of(compilation, new CancellationToken(canceled: true)));

        Assert.Equal(2, DuplicatedTrees.Of(compilation, Token).Count);
    }

    [Fact]
    public void TheAnswerDoesNotKeepItsCompilationAlive()
    {
        var compilation = Asked();

        for (var attempt = 0; attempt < 10 && compilation.IsAlive; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(compilation.IsAlive);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Asked()
    {
        var compilation = Compile(Twin, Twin);
        Assert.Equal(2, DuplicatedTrees.Of(compilation, Token).Count);
        return new WeakReference(compilation);
    }

    private static Compilation Compile(params string[] sources) => Harness.Compiled(sources).Output;
}
