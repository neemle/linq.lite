// Baseline counterpart of the independent generator output used by the experimental host.
using System.Linq;
public static class GeneratedQueries
{
    public static bool ArrayQuery(int[] numbers) => numbers.Where(x => x > 10).Select(x => x * 2).Any(x => x > 100);
}
