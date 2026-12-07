using System;
using System.Linq;
using System.Linq.Expressions;
using System.Collections;
using System.Collections.Generic;

public static class Queries
{
    public static bool AnyArray(int[] numbers) => numbers.Any();
    public static int CountArray(int[] numbers) => numbers.Count();
    public static bool ArrayQuery(int[] numbers) => numbers.Where(x => x > 10).Select(x => x * 2).Any(x => x > 100);
#if UNSUPPORTED
    public static bool Unsupported() => new UnknownQuery<int>().Where(x => x > 0).Any();
#endif
}
public sealed class UnknownQuery<T> : IQueryable<T>, IQueryProvider
{
    public Type ElementType => typeof(T);
    public Expression Expression => Expression.Constant(this);
    public IQueryProvider Provider => this;
    public IEnumerator<T> GetEnumerator() => throw new NotSupportedException();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public IQueryable CreateQuery(Expression expression) => throw new NotSupportedException("unknown provider");
    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => throw new NotSupportedException("unknown provider");
    public object? Execute(Expression expression) => throw new NotSupportedException("unknown provider");
    public TResult Execute<TResult>(Expression expression) => throw new NotSupportedException("unknown provider");
}
// Explicit typed-plan feasibility sample; it does not implement IQueryable or prove transparent provider lowering.
public readonly record struct TypedParameters(int Threshold);
public sealed class TypedPlan : Linq.Lite.ITypedPlan<int, TypedParameters, bool>
{
    public bool Execute(IEnumerable<int> rows, in TypedParameters parameters)
    {
        foreach (var row in rows) if (row > parameters.Threshold) return true;
        return false;
    }
}
public static class Program
{
    public static void Main()
    {
        var parameters = new TypedParameters(10);
        Console.WriteLine($"typed:{new Linq.Lite.InMemoryProvider<int>(new[] { 1, 11 }).Execute<TypedParameters, bool>(new TypedPlan(), in parameters)}");
        int[][] cases = [[], [10, 11, 50], [10, 51], [int.MaxValue], [-1, 100]];
        foreach (var a in cases) Console.WriteLine($"{Queries.ArrayQuery(a)}:{GeneratedQueries.ArrayQuery(a)}");
        try { Queries.ArrayQuery(null!); } catch (ArgumentNullException e) { Console.WriteLine($"null:{e.ParamName}"); }
#if UNSUPPORTED
        try { Queries.Unsupported(); } catch (NotSupportedException e) { Console.WriteLine(e.Message); }
#endif
        Console.WriteLine($"array:{Queries.AnyArray([])}:{Queries.AnyArray([1])}:{Queries.CountArray([1, 2])}");
        var input = new[] { 1, 11, 60 };
        for (int i = 0; i < 10000; i++) { Queries.ArrayQuery(input); GeneratedQueries.ArrayQuery(input); }
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) Queries.ArrayQuery(input);
        Console.WriteLine($"allocation:{GC.GetAllocatedBytesForCurrentThread() - before}");
    }
}
