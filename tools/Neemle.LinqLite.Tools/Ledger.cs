using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

// The completeness ledger, tests/Strict/ledger.json.
internal sealed record Ledger(
    string About,
    StrictMargin Margin,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Cells,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Dimensions,
    IReadOnlyDictionary<string, string> Reasons,
    IReadOnlyList<string> NotInCode,
    IReadOnlyList<LedgerFamily> Families,
    IReadOnlyList<LedgerRefusal> Refused,
    IReadOnlyList<LedgerShape> Shapes)
{
    public const string File = StrictShapes.Folder + "/ledger.json";

    public const string Generated = "generated";

    public const string Refusal = "refused";

    public const string NotBuilt = "not built";

    // A member the ledger does not have is a typing error, not something to pass over.
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    public static Ledger Read(string root)
    {
        return Parse(System.IO.File.ReadAllText(Path.Join(root, File)));
    }

    public static Ledger Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Ledger>(json, Options) ?? throw new ToolFailure("the ledger is empty");
        }
        catch (JsonException failure)
        {
            throw new ToolFailure($"the ledger does not read: {failure.Message}");
        }
    }
}
