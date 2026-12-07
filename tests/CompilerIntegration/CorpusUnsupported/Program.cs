using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
internal static class Custom
{
    public static IEnumerable<int> Where(this int[] source, string marker) { yield return source.Length + marker.Length; }
}
internal static class Program
{
    static void Main()
    {
        int[] values = { 1, 2, 3 };
        Console.WriteLine("custom:" + string.Join(",", values.Where("x")));
        IQueryable<int> queryable = values.AsQueryable();
        Console.WriteLine("provider:" + string.Join(",", queryable.Where(x => x > 1)));
        Expression<Func<int, bool>> predicate = x => x > 1;
        Console.WriteLine("expression:" + string.Join(",", queryable.Where(predicate)));
        Console.WriteLine("parallel:" + string.Join(",", values.AsParallel().AsOrdered().Where(x => x > 1)));
        Console.WriteLine("supported:" + values.Any());
    }
}
