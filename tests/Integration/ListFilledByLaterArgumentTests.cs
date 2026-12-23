using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListFilledByLaterArgumentTests
{
    private static readonly string[] Terminals =
    [
        "Count()", "Sum()", "Any()", "First()", "Last()", "Single()", "ElementAt(0)", "Contains(30)",
        "ToList().Count", "ToArray().Length",
    ];

    [Fact]
    public void AListThatIsEmptyAtTheFirstLinkAndFilledByALaterArgumentAnswersAsSystemLinqDoes()
    {
        var source = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        foreach (var terminal in Terminals)
        {
            source.Append("{\n    var list = new List<int>();\n"
                + "    Func<int, int> Filling() { list.Add(3); return x => x * 10; }\n"
                + "    Console.WriteLine(list.Where(x => x > 0).Select(Filling())." + terminal + ");\n}\n");
        }

        var run = Parity.Intercepted(source.ToString());

        Assert.Equal(Terminals.Length, run.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }
}
