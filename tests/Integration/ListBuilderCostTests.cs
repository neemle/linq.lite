using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListBuilderCostTests
{
    private const StringComparison Ordinal = StringComparison.Ordinal;

    private const string References =
        "global::System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<T>()";

    public static TheoryData<RootKind, string, TerminalKind> Buffered()
    {
        var data = new TheoryData<RootKind, string, TerminalKind>();
        foreach (var root in CorpusRoots.All)
        {
            foreach (var chain in new[] { "W", "WS", "SW" })
            {
                data.Add(root, chain, TerminalKind.ToList);
                data.Add(root, chain, TerminalKind.ToArray);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Buffered))]
    public void TheAppendTestsItsRoomOnceUnsignedSoTheStoreKeepsNoBoundsCheck(
        RootKind root,
        string chain,
        TerminalKind kind)
    {
        var add = Member(root, chain, kind, "Add");

        var test = Assert.Single(add.Body!.Statements.OfType<IfStatementSyntax>());
        var room = Assert.IsType<BinaryExpressionSyntax>(test.Condition);
        Assert.Equal(SyntaxKind.LessThanExpression, room.Kind());
        Assert.Equal("used", Unsigned(room.Left));
        Assert.Equal("current.Length", Unsigned(room.Right));
        var store = Assert.IsType<BlockSyntax>(test.Statement).Statements;
        Assert.Equal("current[used]=item;", store[0].ToString().Replace(" ", string.Empty, Ordinal));
        Assert.IsType<ReturnStatementSyntax>(store[^1]);
        Assert.DoesNotContain(
            add.DescendantNodes().OfType<BinaryExpressionSyntax>(),
            sum => sum.Kind() == SyntaxKind.AddExpression && !sum.Ancestors().OfType<CheckedExpressionSyntax>().Any());
    }

    [Theory]
    [MemberData(nameof(Buffered))]
    public void ASegmentIsClearedOnlyForAnElementThatHoldsReferencesAndAlwaysReturned(
        RootKind root,
        string chain,
        TerminalKind kind)
    {
        var dispose = Member(root, chain, kind, "Dispose");
        var calls = dispose.DescendantNodes().OfType<InvocationExpressionSyntax>().ToList();

        var clear = Assert.Single(calls, call => call.Expression.ToString().EndsWith("Array.Clear", Ordinal));
        var guard = Assert.IsType<IfStatementSyntax>(clear.Parent!.Parent!.Parent);
        Assert.Equal(References, guard.Condition.ToString());
        Assert.Null(guard.Else);
        var back = Assert.Single(calls, call => call.Expression.ToString().EndsWith(".Shared.Return", Ordinal));
        Assert.DoesNotContain(back.Ancestors(), node => node is IfStatementSyntax);
        Assert.Same(guard.Parent, back.Parent!.Parent);
    }

    [Theory]
    [MemberData(nameof(Buffered))]
    public void TheBuilderIsNotClearedASecondTimeAndItsSegmentsAreALocalLeftAsTheRuntimeMadeIt(
        RootKind root,
        string chain,
        TerminalKind kind)
    {
        var tree = Tree(root, chain, kind);
        var builder = Assert.Single(
            tree.DescendantNodes().OfType<StructDeclarationSyntax>(),
            type => type.Identifier.Text == "Builder");
        var constructor = Assert.Single(builder.Members.OfType<ConstructorDeclarationSyntax>());

        var stores = constructor.Body!.Statements
            .Select(statement => Assert.IsType<AssignmentExpressionSyntax>(
                Assert.IsType<ExpressionStatementSyntax>(statement).Expression))
            .Select(assignment => assignment.Left.ToString());
        Assert.Equal(
            ["this._first", "this._current", "this._held", "this._used", "this._full", "this._count"],
            stores);
        var made = tree.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
            .Where(created => created.Type.ToString().StartsWith("ListBuilders.Builder<", Ordinal))
            .ToList();
        var skipped = tree.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(call => call.Expression.ToString().EndsWith("Unsafe.SkipInit", Ordinal))
            .ToList();
        Assert.NotEmpty(made);
        Assert.Equal(made.Count, skipped.Count);
    }

    private static SyntaxNode Tree(RootKind root, string chain, TerminalKind kind)
    {
        var plan = EmitterPlans.Build(chain, kind) with { Root = root };
        return CSharpSyntaxTree
            .ParseText(Emitter.Emit(plan).Render(), new CSharpParseOptions(LanguageVersion.Latest))
            .GetRoot();
    }

    private static string Unsigned(ExpressionSyntax side)
    {
        var context = Assert.IsType<CheckedExpressionSyntax>(side);
        Assert.Equal(SyntaxKind.UncheckedExpression, context.Kind());
        var cast = Assert.IsType<CastExpressionSyntax>(context.Expression);
        Assert.Equal("uint", cast.Type.ToString());
        return cast.Expression.ToString();
    }

    private static MethodDeclarationSyntax Member(RootKind root, string chain, TerminalKind kind, string name)
    {
        var builder = Assert.Single(
            Tree(root, chain, kind).DescendantNodes().OfType<StructDeclarationSyntax>(),
            type => type.Identifier.Text == "Builder");
        return Assert.Single(builder.Members.OfType<MethodDeclarationSyntax>(), one => one.Identifier.Text == name);
    }
}
