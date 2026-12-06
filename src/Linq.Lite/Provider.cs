using System;
using System.Collections.Generic;

namespace Linq.Lite;

// A plan is supplied by generated code; execution does not construct an expression tree.
public interface ITypedPlan<TSource, TParameters, TResult>
{
    TResult Execute(IEnumerable<TSource> source, in TParameters parameters);
}

public sealed class InMemoryProvider<TSource>
{
    private readonly IEnumerable<TSource> source;
    public InMemoryProvider(IEnumerable<TSource> source) => this.source = source ?? throw new ArgumentNullException(nameof(source));
    public TResult Execute<TParameters, TResult>(ITypedPlan<TSource, TParameters, TResult> plan, in TParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Execute(source, in parameters);
    }
}
