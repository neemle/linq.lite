// R5: PLINQ, Queryable and async LINQ calls. None has a lowering: Soft keeps them (and records family-not-lowered), Strict refuses them.
int[] values = { 1, 2, 3 };
Console.WriteLine(values.AsParallel().Select(x => x * 2).Sum());
Console.WriteLine(values.AsQueryable().Where(x => x > 1).Count());
Console.WriteLine(CountAsync(values).GetAwaiter().GetResult());

static async Task<int> CountAsync(int[] source)
{
    var list = await source.ToAsyncEnumerable().Where(x => x > 1).ToListAsync();
    return list.Count;
}
