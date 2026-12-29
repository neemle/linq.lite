using System.Globalization;
using System.Text;

namespace LinqLite.Integration.Tests;

// The program of a batch of chains: a class per chain, with a method that returns what a run shows and one that
// returns the bytes a warm call allocates.
internal static class RandomChainProgram
{
    private const string Methods = """
            public static string Run(int[] codes, int[] second, int at)
            {
        {setup}        Log.Reset(at);
                try
                {
                    var result = F(s, codes.Length, 2);
                    var log = Log.Dump();
                    return "R " + Show.Value(result) + " | " + log;
                }
                catch (Exception error)
                {
                    return "E " + Show.Thrown(error) + " | " + Log.Dump();
                }
            }

            public static long Measure(int[] codes, int[] second)
            {
        {setup}        try
                {
                    for (var warm = 0; warm < 3; warm++)
                    {
                        Log.Reset(0);
                        _ = F(s, codes.Length, 2);
                    }

                    var least = long.MaxValue;
                    for (var round = 0; round < 3; round++)
                    {
                        Log.Reset(0);
                        var before = GC.GetAllocatedBytesForCurrentThread();
                        _ = F(s, codes.Length, 2);
                        least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
                    }

                    return least;
                }
                catch (Exception)
                {
                    return -1;
                }
            }
        }

        """;

    public static string Write(IReadOnlyList<RandomChain> chains)
    {
        var program = new StringBuilder(RandomChainSupport.Source);
        for (var i = 0; i < chains.Count; i++)
        {
            program.Append(Class(i, RandomChainText.Of(chains[i]), chains[i].Element));
        }

        return program.ToString();
    }

    private static string Class(int index, RandomChainText text, RandomChainType element)
    {
        var setup = new StringBuilder();
        setup.Append(CultureInfo.InvariantCulture, $"        {text.Parameter} s = {text.Build};\n");
        foreach (var type in text.Seconds.DistinctBy(type => type.Maker))
        {
            setup.Append(CultureInfo.InvariantCulture,
                $"        Second<{type.Sure().Name}>.Set(Mk.Items(second, {type.Make}));\n");
        }

        return string.Create(CultureInfo.InvariantCulture, $"public static class C{index}\n{{\n")
            + $"    private static {text.Result} F({text.Parameter} s, int n, int k) =>\n"
            + $"        {text.Expression};\n\n"
            + Methods.Replace("{setup}", setup.ToString());
    }
}
