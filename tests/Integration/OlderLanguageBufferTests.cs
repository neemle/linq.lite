using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// ToArray and ToList through the growing buffer in a consumer on C# 11, which has no inline-array conversions.
public sealed class OlderLanguageBufferTests
{
    private const int Sites = 9;

    // Lengths around the eight elements on the stack and the pooled segments behind them.
    private const string Program = """
        foreach (var length in new[] { 0, 1, 8, 9, 24, 25, 56, 57, 5000 })
        {
            var array = Enumerable.Range(1, length).ToArray();
            foreach (var raise in new[] { 0, 1, 9, 25, 60, 0 })
            {
                Rows.Run(length, raise, array, new List<int>(array));
            }
        }

        static class Rows
        {
            private static int calls;
            private static int raiseAt;

            public static void Run(int length, int raise, int[] array, List<int> list)
            {
                raiseAt = raise;
                var name = length + " " + raise + " ";
                Row(name + 0, () => array.Select(x => Seen(x) + 1).ToArray());
                Row(name + 1, () => list.Select(x => Seen(x) + 1).ToArray());
                Row(name + 2, () => array.Select(x => "s" + Seen(x)).ToArray());
                Row(name + 3, () => list.Select(x => "s" + Seen(x)).ToList());
                Row(name + 4, () => array.Where(x => Seen(x) % 7 != 0).ToArray());
                Row(name + 5, () => list.Where(x => Seen(x) % 7 != 0).ToList());
                Row(name + 6, () => array.Where(x => Seen(x) > 0).Select(x => "s" + x).ToArray());
                Row(name + 7, () => list.Select(x => Seen(x) + 1).Where(x => x > 0).ToList());
                Row(name + 8, () => Open(array, x => Seen(x) > 0));
                Row(name + 9, () => Open(list.ConvertAll(x => "s" + x).ToArray(), x => Seen(x.Length) > 0));
            }

            private static T[] Open<T>(T[] items, Func<T, bool> kept) => items.Where(kept).ToArray();

            private static int Seen(int x)
            {
                if (++calls == raiseAt) throw new FormatException();
                return x;
            }

            private static void Row<T>(string name, Func<IEnumerable<T>> chain)
            {
                calls = 0;
                string result;
                try
                {
                    var made = chain();
                    var hash = 17L;
                    foreach (var item in made)
                    {
                        foreach (var letter in item!.ToString()!) hash = unchecked(hash * 31 + letter);
                    }

                    result = made.GetType().Name + " " + made.Count() + " " + hash;
                }
                catch (FormatException)
                {
                    result = "raised";
                }

                Console.WriteLine(name + ": " + result + ", calls " + calls);
            }
        }
        """;

    private static readonly string Intercepted = "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\"";

    [Theory]
    [InlineData("false")]
    [InlineData("true")]
    public void AConsumerOnCSharp11BuffersItsArraysAndListsAsSystemLinqGivesThem(string sizeOptimised)
    {
        var result = OffAndOn.Run(
            Program, "-p:LangVersion=11", "-p:UseSizeOptimizedLinq=" + sizeOptimised);

        Assert.InRange(OffAndOn.Lines(result, Intercepted), Sites, int.MaxValue);
        Assert.Equal(0, OffAndOn.Lines(result, "LanguageVersionNotSupported"));
        Assert.Contains(result.GeneratedFiles, text => text.Contains("ListBuilders", StringComparison.Ordinal));
    }
}
