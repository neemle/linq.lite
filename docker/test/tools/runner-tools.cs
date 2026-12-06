#:property PublishAot=false
#:property NuGetAudit=false
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

try
{
    if (args.Length == 1 && args[0] == "trx")
    {
        Console.Error.WriteLine("NO-TESTS-EXECUTED or invalid/failing TRX: missing directory");
        return 1;
    }
    if (args.Length != 2 || (args[0] != "sdk-version" && args[0] != "trx" && args[0] != "packages"))
    {
        Console.Error.WriteLine("usage: runner-tools <sdk-version|trx|packages> <path>");
        return 2;
    }
    if (args[0] == "sdk-version")
    {
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllBytes(args[1]));
            var version = json.RootElement.GetProperty("sdk").GetProperty("version").GetString();
            if (string.IsNullOrEmpty(version)) throw new FormatException();
            Console.WriteLine(version);
        }
        catch (Exception) { Console.Error.WriteLine("runner: global.json missing, malformed or lacks sdk.version"); return 1; }
    }
    else if (args[0] == "trx")
    {
        try
        {
            var files = Directory.GetFileSystemEntries(args[1]).Where(p => p.EndsWith(".trx", StringComparison.Ordinal)).ToArray();
            if (files.Length == 0) throw new FormatException("no TRX results");
            BigInteger executed = 0, failed = 0;
            foreach (var file in files)
            {
                if ((File.GetAttributes(file) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new FormatException("TRX entry is a directory or symlink");
                using (var depthReader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
                    while (depthReader.Read())
                        if (depthReader.Depth > 64) throw new FormatException("TRX nesting exceeds 64 levels");
                using var reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
                var doc = XDocument.Load(reader);
                var counters = doc.Descendants().Where(e => e.Name.LocalName == "ResultSummary")
                    .SelectMany(e => e.Elements().Where(c => c.Name.LocalName == "Counters")).FirstOrDefault()
                    ?? throw new FormatException("missing counters");
                static BigInteger Count(XElement e, string name)
                {
                    var value = (string?)e.Attribute(name) ?? throw new FormatException("missing " + name);
                    if (value.Length > 4300) throw new FormatException("counter too long");
                    return BigInteger.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
                }
                var count = Count(counters, "executed"); var failures = Count(counters, "failed");
                if (count < 0 || failures < 0 || failures > count) throw new FormatException("invalid counters");
                foreach (var name in new[] { "error", "timeout", "aborted", "notExecuted" })
                    if (counters.Attribute(name) is not null && Count(counters, name) != 0)
                        throw new FormatException(name + " counter is nonzero");
                checked { executed += count; failed += failures; }
            }
            if (executed == 0 || failed != 0) throw new FormatException($"executed={executed}, failed={failed}");
            Console.WriteLine($"Executed {executed} tests; failed {failed}.");
        }
        catch (Exception e) { Console.Error.WriteLine($"NO-TESTS-EXECUTED or invalid/failing TRX: {e.Message}"); return 1; }
    }
    else
    {
        var files = Directory.EnumerateFiles(args[1], "project.assets.json", SearchOption.AllDirectories)
            .Where(p => Path.GetFileName(Path.GetDirectoryName(p)) == "obj").ToArray();
        if (files.Length == 0) throw new InvalidOperationException("No assets files found after restore");
        var packages = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            using var json = JsonDocument.Parse(File.ReadAllBytes(file));
            foreach (var item in json.RootElement.GetProperty("libraries").EnumerateObject())
                if (item.Value.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == "package") packages.Add(item.Name);
        }
        Console.WriteLine($"resolved packages: {packages.Count}");
    }
    return 0;
}
catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
