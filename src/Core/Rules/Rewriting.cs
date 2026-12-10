using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Core.Rules;

internal static class Rewriting
{
    internal static ImmutableArray<Stmt> Returns(ImmutableArray<Stmt> body, Func<Expr, Expr> map) =>
        Each(body, s => s is Return { Value: { } value } ? [new Return(map(value))] : null);

    internal static ImmutableArray<Stmt> Gives(ImmutableArray<Stmt> body, Func<Expr, ImmutableArray<Stmt>> then) =>
        Each(body, s => s is Return { Value: { } value } ? then(value) : null);

    internal static ImmutableArray<Stmt> Throws(
        ImmutableArray<Stmt> body, ThrowKind kind, ImmutableArray<Stmt> instead) =>
        Each(body, s => s is Throw thrown && thrown.Kind == kind ? instead : null);

    private static ImmutableArray<Stmt> Each(ImmutableArray<Stmt> body, Func<Stmt, ImmutableArray<Stmt>?> replace)
    {
        var result = ImmutableArray.CreateBuilder<Stmt>();
        foreach (var statement in body)
            if (replace(statement) is { } given) result.AddRange(given);
            else result.Add(Nested(statement, replace));
        return result.ToImmutable();
    }

    private static Stmt Nested(Stmt statement, Func<Stmt, ImmutableArray<Stmt>?> replace) => statement switch
    {
        If i => i with { Then = Each(i.Then, replace), Else = Each(i.Else, replace) },
        WhileLoop w => w with { Body = Each(w.Body, replace) },
        EnumerateLoop e => e with { Body = Each(e.Body, replace) },
        TryFinally t => t with { Body = Each(t.Body, replace), Finally = Each(t.Finally, replace) },
        _ => statement,
    };
}
