// SequenceEqual straight over a collection names a missing first sequence "first", in the statement it always wrote.
using System.Text.RegularExpressions;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class BareSequenceEqualTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var other = new[] { 1, 2 };
        var array = new[] { 1, 2 };
        var list = new List<int>(other);
        int[] noArray = null!;
        List<int> noList = null!;
        Row(() => array.SequenceEqual(other));
        Row(() => noArray.SequenceEqual(other));
        Row(() => array.SequenceEqual((IEnumerable<int>)null!));
        Row(() => list.SequenceEqual(other));
        Row(() => noList.SequenceEqual(other));
        Row(() => list.SequenceEqual((IEnumerable<int>)null!));

        static void Row(Func<bool> run)
        {
            try { Console.WriteLine(run()); }
            catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
        }
        """;

    [Fact]
    public void ANullSourceOfABareSequenceEqualIsRejectedAsFirst()
    {
        var result = Parity.Intercepted(Source);

        Assert.Matches(
            new Regex("""if \(source == null\)\s*\{\s*throw new ArgumentNullException\("first"\);\s*\}"""),
            string.Concat(result.GeneratedSources));
    }
}
