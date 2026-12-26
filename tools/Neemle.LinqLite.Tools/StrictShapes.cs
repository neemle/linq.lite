using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static class StrictShapes
{
    public const string Folder = "tests/Strict";

    private static readonly Regex Head = new(@"^\s*private static long (?<name>[A-Za-z0-9]+)\b");

    public static IReadOnlyList<ShapeMethod> Read(string root)
    {
        var files = Directory.GetFiles(Path.Join(root, Folder), "*.cs").Order().ToList();
        return files.SelectMany(path => Methods(Path.GetFileName(path), File.ReadAllLines(path))).ToList();
    }

    private static IEnumerable<ShapeMethod> Methods(string file, string[] lines)
    {
        return lines.Select((text, at) => (Match: Head.Match(text), Line: at + 1))
            .Where(line => line.Match.Success)
            .Select(line => new ShapeMethod(line.Match.Groups["name"].Value, file, line.Line));
    }
}
