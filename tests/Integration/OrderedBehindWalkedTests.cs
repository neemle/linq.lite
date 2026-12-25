using Xunit;

namespace LinqLite.Integration.Tests;

// An ordering behind a link that keeps a local: the walk that collects the elements declares none of them, so the
// chain stays System.Linq's. Intercepted, the consumer's build failed on a name that does not exist.
public sealed class OrderedBehindWalkedTests
{
    [Theory]
    [InlineData("a.Chunk(1).Select(c => c[0]).Where(x => x > 0).OrderBy(x => x).Count()")]
    [InlineData("a.GroupJoin(a, x => x, x => x, (x, g) => x).Where(x => x > 0).Order().ToArray()[0]")]
    [InlineData("a.Join(a, x => x, x => x, (x, y) => x).Where(x => x > 0).OrderBy(x => x).First()")]
    [InlineData("a.Zip(a, (x, y) => x + y).Where(x => x > 0).OrderByDescending(x => x).Last()")]
    [InlineData("a.Index().Select(p => p.Item).Where(x => x > 0).OrderBy(x => x).ToList().Count")]
    [InlineData("a.Select((x, i) => x + i).Where(x => x > 0).OrderBy(x => x).Count()")]
    public void TheChainBuildsAndStaysOnSystemLinq(string chain) => Parity.Untouched("""
        using System;
        using System.Linq;
        internal static class Program
        {
            private static void Main()
            {
                var a = new[] { 3, -1, 2 };
                Console.WriteLine(
        """ + chain + """
        );
            }
        }
        """);
}
