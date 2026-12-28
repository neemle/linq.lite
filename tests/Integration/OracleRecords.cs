using System.Collections.Immutable;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class OracleRecords
{
    private static readonly IReadOnlyDictionary<string, string> GeneratorOff =
        new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" };

    private static readonly Lazy<(IReadOnlyList<HarnessResult> Parts, IReadOnlyList<string> Lines)> Run = new(Compile);

    private static readonly Lazy<IReadOnlyDictionary<string, string>> ById = new(() =>
    {
        Assert.All(Run.Value.Parts, part => Assert.Null(part.Failure));
        return new RecordsById(Lines);
    });

    // The compilation and run of each part with the generator off; their output is in Lines, not held twice.
    public static IReadOnlyList<HarnessResult> Parts => Run.Value.Parts;

    public static IReadOnlyList<string> Lines => Run.Value.Lines;

    public static IReadOnlyDictionary<string, string> Off => ById.Value;

    private static (IReadOnlyList<HarnessResult>, IReadOnlyList<string>) Compile()
    {
        var parts = new List<HarnessResult>();
        var lines = new RecordLines();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => lines.Dispose();
        lock (OracleParts.Gate)
        {
            foreach (var result in OracleParts.Programs
                .Select(program => Harness.Run(string.Concat(program.Source), GeneratorOff)))
            {
                lines.Add(result.Output);
                parts.Add(result with { Output = string.Empty });
            }
        }

        return (parts, lines);
    }
}
