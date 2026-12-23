using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class OracleRecords
{
    private static readonly IReadOnlyDictionary<string, string> GeneratorOff =
        new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" };

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Lines = new(() =>
    {
        var result = Harness.Run(DefaultOracle.Program.Source, GeneratorOff);
        Assert.Null(result.Failure);
        return result.Output.Split(Environment.NewLine,
            StringSplitOptions.RemoveEmptyEntries).ToDictionary(line => line.Split('\t')[0], StringComparer.Ordinal);
    });

    public static IReadOnlyDictionary<string, string> Off => Lines.Value;
}
