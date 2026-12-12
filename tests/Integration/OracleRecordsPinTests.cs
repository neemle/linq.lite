using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleRecordsPinTests
{
    private const int Count = 19888;

    private const string Digest = "1APFhIXao2Eg/dgfFY3MF6zXykviPiiKzjGYLMZq6BM=";

    [Fact]
    public void TheSortedGeneratorOffRecordsAreTheOnesTheRulesProduce()
    {
        var lines = OracleRecords.Off.Values.Order(StringComparer.Ordinal).ToList();
        var digest = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));
        var message = "The generator-off records are now " + lines.Count + " with digest " + digest
            + "; the pinned values are " + Count + " and " + Digest + ". Any item that changes the generated"
            + " program rotates both: when the records changed on purpose, set the two constants to the printed"
            + " values and say so in the item.";

        Assert.True(lines.Count == Count && digest == Digest, message);
    }
}
