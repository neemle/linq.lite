using System.Globalization;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class LongChainTests
{
    private const string Support = """

        static class Run
        {
            public static List<T> Open<T>(T[] a, List<T> l, Func<T, bool> keep)
            {
                l.AddRange(aKEPT.ToList());
                return lKEPT.ToList();
            }

            public static T Mapped<T>(T[] a, Func<T, T> map) => aMAPPED.Where(x => true).Select(map).Last();

            public static int Wrapped<T>(List<T> l) => lWRAPPED.Skip(1).Count();
        }

        static class T
        {
            public static int Calls;

            public static int Last;

            public static bool Keep(int link, int item)
            {
                Calls++;
                Last = unchecked((Last * 31) + link + item);
                return (link + item) % 401 != 0;
            }

            public static int Map(int link, int item)
            {
                Calls++;
                Last = unchecked((Last * 31) + link);
                return item ^ (link & 3);
            }

            public static void Show(Func<object> chain)
            {
                Calls = 0;
                Last = 0;
                try { Console.WriteLine(chain() + " " + Calls + " " + Last); }
                catch (ArgumentNullException e) { Console.WriteLine(e.ParamName + " " + Calls + " " + Last); }
            }
        }
        """;

    [Theory]
    [InlineData(66)]
    [InlineData(256)]
    [InlineData(1000)]
    public void AChainOfAnyLengthIsInterceptedAndAnswersAsSystemLinq(int links)
    {
        string[] chains =
        [
            "a" + Chain("W", links) + ".Count()",
            "l" + Chain("S", links) + ".Sum()",
            "string.Join(\",\", a" + Chain("WS", links) + ".ToArray())",
            "string.Join(\",\", l" + Chain("SW", links) + ".ToList())",
            "a" + Chain("KT", links) + ".Count()",
            "l" + Chain("SKT", links) + ".Last()",
            "a" + Chain("WS", links - 1) + ".Where((Func<int, bool>)null!).Count()",
            "a" + Chain("SKT", links - 1) + ".Skip(9).ToArray().Length",
        ];
        var program = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + "int[] a = { 1, 2, 3, 4, 5, 6, 7, 8 };\nvar l = new List<int>(a);\n"
            + string.Concat(chains.Select(chain => "T.Show(() => " + chain + ");\n"))
            + "T.Show(() => Run.Open(a, l, x => T.Keep(3, x)).Count);\n"
            + "T.Show(() => Run.Mapped(a, x => T.Map(5, x)));\n"
            + "T.Show(() => Run.Wrapped(l));\n"
            + Support.Replace("KEPT", Repeat(".Where(keep)", links), StringComparison.Ordinal)
                .Replace("MAPPED", Repeat(".Select(map)", links), StringComparison.Ordinal)
                .Replace("WRAPPED", Repeat(".Select(x => (x, x)).Select(p => p.Item1)", links / 2),
                    StringComparison.Ordinal);

        var result = OffAndOn.Run(program);

        var log = BuildDiagnostic.Read(result.ErrorLog);
        Assert.DoesNotContain(log, d => d.Id is ReportDescriptors.RefusedId or ReportDescriptors.ChainTooLongId);
        Assert.Equal(chains.Length + 4, log.Count(d => d.Id == ReportDescriptors.InterceptedId));
    }

    private static string Chain(string pattern, int links) => string.Concat(
        Enumerable.Range(0, links).Select(link => Link(pattern[link % pattern.Length], link)));

    private static string Link(char kind, int link)
    {
        var name = link.ToString(CultureInfo.InvariantCulture);
        return kind switch
        {
            'W' => ".Where(x => T.Keep(" + name + ", x))",
            'S' => ".Select(x => T.Map(" + name + ", x))",
            'K' => ".Skip(0)",
            _ => ".Take(8)",
        };
    }

    private static string Repeat(string text, int times) => string.Concat(Enumerable.Repeat(text, times));
}
