using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

// The numbers of the one LQL0003 result of an error log (SARIF 1.0), whose diagnostic properties are strings.
internal static partial class UpstreamReport
{
    private const string Summary = "LQL0003";

    private const string ReasonPrefix = "Reason.";

    public static UpstreamSites? Read(string report, string generated)
    {
        var numbers = File.Exists(report) ? Numbers(File.ReadAllText(report)) : null;
        return numbers is null
            ? null
            : new UpstreamSites(
                Count(numbers, "Chains"),
                Count(numbers, "Intercepted"),
                numbers.Keys
                    .Where(key => key.StartsWith(ReasonPrefix, StringComparison.Ordinal))
                    .ToDictionary(key => key[ReasonPrefix.Length..], key => Count(numbers, key)),
                Attributes(generated));
    }

    private static Dictionary<string, string>? Numbers(string log)
    {
        try
        {
            using var document = JsonDocument.Parse(log);
            return document.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray()
                .Where(result => result.GetProperty("ruleId").GetString() == Summary)
                .Select(result => result.GetProperty("properties").GetProperty("customProperties"))
                .Select(properties => properties.Deserialize<Dictionary<string, string>>())
                .FirstOrDefault();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static int Count(Dictionary<string, string> numbers, string key)
    {
        var text = numbers.GetValueOrDefault(key);
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ToolFailure($"the interception report holds no count {key}");
    }

    private static int Attributes(string generated)
    {
        return Directory.Exists(generated)
            ? Directory.EnumerateFiles(generated, "*.cs", SearchOption.AllDirectories)
                .Sum(file => Attribute().Count(File.ReadAllText(file)))
            : 0;
    }

    [GeneratedRegex(@"\bInterceptsLocation\(")]
    private static partial Regex Attribute();
}
