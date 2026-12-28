using System.Text;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WrapperArgumentCheckTests
{
    private const string Divider = "--";

    private static readonly string[] Wrappers = ["A", "P", "C"];

    public static TheoryData<string, bool> Cases
    {
        get
        {
            var data = new TheoryData<string, bool>();
            var alone = Wrappers.SelectMany(x => new[] { x, x + "WS", "W" + x + "S", "WS" + x });
            var pairs = Wrappers.SelectMany(x => Wrappers.Select(y => x + y));
            foreach (var operators in alone.Concat(pairs))
            {
                data.Add(operators, false);
                data.Add(operators, true);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryArgumentFormOfAChainIsCheckedAsSystemLinqChecksIt(string operators, bool overList)
    {
        var blocks = WrapperArgumentPrograms.Blocks(operators);
        var source = WrapperArgumentPrograms.Source(blocks, overList);

        var left = blocks.Where(block => block.RefusedLink.Length > 0)
            .Select(block => Parity.Left("a" + block.Chain + ".ToArray()", "LinkOutsideUnitTable"));

        var result = Parity.Intercepted(source, left: [.. left]);

        var written = result.Output.Split(Divider + Environment.NewLine)[1..];
        Assert.Equal(blocks.Count, written.Length);
        for (var index = 0; index < blocks.Count; index++)
        {
            Assert.Equal(blocks[index].Expected, Checked(written[index]));
        }

        AssertReported(blocks, ReportReader.Chains(Harness.Report(source).Report));
    }

    [Theory]
    [InlineData("a.Append(null).ToArray()", "1,2,3,")]
    [InlineData("a.Prepend(value).Append(null).ToArray()", "9,1,2,3,")]
    [InlineData("a.Prepend(null).Where(x => x != 7).ToArray()", ",1,2,3")]
    [InlineData("a.Prepend(null).Where(x => x != 7).ToList()", ",1,2,3")]
    [InlineData("words.Append(null).Prepend(null).ToArray()", ",w,")]
    public void ANullItemIsAnElement(string chain, string expected)
    {
        var source = "using System;\nusing System.Linq;\n\nint?[] a = { 1, 2, 3 };\nstring?[] words = { \"w\" };\n"
            + "int? value = 9;\nConsole.WriteLine(string.Join(\",\", " + chain + "));\n"
            + "Console.WriteLine(string.Join(\",\", words) + value);\n";

        var result = Parity.Intercepted(source);

        Assert.StartsWith(expected + Environment.NewLine, result.Output, StringComparison.Ordinal);
    }

    private static string Checked(string block) => string.Join(
        ';',
        block.Split(Environment.NewLine)
            .Where(line => line.StartsWith("arg ", StringComparison.Ordinal)
                || line.StartsWith("ANE ", StringComparison.Ordinal)));

    private static void AssertReported(IReadOnlyList<WrapperArgumentBlock> blocks, IReadOnlyList<ReportItem> chains)
    {
        Assert.Equal(blocks.Count, chains.Count);
        for (var index = 0; index < blocks.Count; index++)
        {
            var link = blocks[index].RefusedLink;
            var (id, reason) = link.Length == 0
                ? (ReportDescriptors.InterceptedId, string.Empty)
                : (ReportDescriptors.RefusedId, "LinkOutsideUnitTable");
            Assert.Equal((id, reason, link), (chains[index].Id, chains[index].Reason, chains[index].Link));
        }
    }
}
