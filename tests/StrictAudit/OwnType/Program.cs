// R6: a project may define its own System.Linq.Enumerable (FR-020 last sentence). Calls into it are the project's code: no metadata reference to the framework class exists.
Console.WriteLine(System.Linq.Enumerable.Describe(new[] { 1, 2 }));

namespace System.Linq
{
    internal static class Enumerable
    {
        public static string Describe(int[] values) => "own:" + values.Length;
    }
}
