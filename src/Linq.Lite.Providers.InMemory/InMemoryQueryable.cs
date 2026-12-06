using System.Collections;
using System.Linq.Expressions;
using Linq.Lite.Providers.InMemory.Plans;

namespace Linq.Lite.Providers.InMemory;

/// <summary>TreeFallback: standard IQueryable operations allocate expression trees and delegate to LINQ to Objects.</summary>
public sealed class InMemoryQueryable<T> : IQueryable<T>, IInMemoryRoot
{
    private readonly InMemoryQueryProvider provider;
    public InMemoryQueryable(ReadOnlyMemory<T> rows)
    {
        Context = new(rows);
        provider = new InMemoryQueryProvider(this);
        Expression = Expression.Constant(this);
    }

    internal InMemoryQueryable(InMemoryQueryProvider provider, Expression expression)
    {
        this.provider = provider;
        Context = provider.ContextFor<T>();
        Expression = expression;
    }

    public InMemoryContext<T> Context { get; }
    public Type ElementType => typeof(T);
    public Expression Expression { get; }
    public IQueryProvider Provider => provider;
    public IEnumerator<T> GetEnumerator() => provider.Execute<IEnumerable<T>>(Expression).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    IQueryable IInMemoryRoot.AsQueryable() => Context.Rows.ToArray().AsQueryable();
}

internal interface IInMemoryRoot { IQueryable AsQueryable(); }

/// <summary>TreeFallback: executes expression trees through LINQ to Objects, with allocations.</summary>
public sealed class InMemoryQueryProvider : IQueryProvider
{
    private readonly IInMemoryRoot root;
    internal InMemoryQueryProvider(IInMemoryRoot root) => this.root = root;
    internal InMemoryContext<T> ContextFor<T>() => root is InMemoryQueryable<T> query ? query.Context : default;

    public IQueryable CreateQuery(Expression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        var queryType = expression.Type.GetInterfaces().Append(expression.Type)
            .FirstOrDefault(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IQueryable<>));
        if (queryType is null) throw new ArgumentException("Expression must be queryable.", nameof(expression));
        var method = typeof(InMemoryQueryProvider).GetMethod(nameof(CreateQueryCore), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        return (IQueryable)method.MakeGenericMethod(queryType.GetGenericArguments()[0]).Invoke(this, new object[] { expression })!;
    }

    private IQueryable CreateQueryCore<T>(Expression expression) => CreateQuery<T>(expression);

    public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        if (!typeof(IQueryable<TElement>).IsAssignableFrom(expression.Type))
            throw new ArgumentException("Expression has the wrong query element type.", nameof(expression));
        return new InMemoryQueryable<TElement>(this, expression);
    }

    public object? Execute(Expression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        var source = root.AsQueryable();
        return source.Provider.Execute(new RootReplacer(root, source.Expression).Visit(expression)!);
    }

    public TResult Execute<TResult>(Expression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        var source = root.AsQueryable();
        return source.Provider.Execute<TResult>(new RootReplacer(root, source.Expression).Visit(expression)!);
    }

    private sealed class RootReplacer(IInMemoryRoot root, Expression replacement) : ExpressionVisitor
    {
        protected override Expression VisitConstant(ConstantExpression node) => ReferenceEquals(node.Value, root) ? replacement : base.VisitConstant(node);
    }
}
