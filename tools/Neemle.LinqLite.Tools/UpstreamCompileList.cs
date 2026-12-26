using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Neemle.LinqLite.Tools;

internal static partial class UpstreamCompileList
{
    private const string Libraries = "src/libraries";

    private static readonly string[] Projects =
    [
        "System.Linq/tests/System.Linq.Tests.csproj",
        "Common/tests/TestUtilities/TestUtilities.csproj",
    ];

    private static readonly string[] Deferred = ["Choose", "Target"];

    public static UpstreamCompile Read(string runtime)
    {
        var lists = Projects.Select(project => Load(runtime, Path.Join(runtime, Libraries, project))).ToList();
        return new UpstreamCompile(
            [.. lists.SelectMany(list => list.Included).Distinct()],
            [.. lists.SelectMany(list => list.Skipped)]);
    }

    public static UpstreamCompile Derive(XDocument project, string directory, string runtime)
    {
        var included = new List<string>();
        var skipped = new List<string>();
        foreach (var item in project.Descendants().Where(e => e.Name.LocalName == "Compile" && !ForFramework(e)))
        {
            if (Paths(item, directory, runtime) is { } paths)
            {
                included.AddRange(paths);
            }
            else
            {
                skipped.Add(Text(item));
            }
        }

        return new UpstreamCompile(included, skipped);
    }

    private static UpstreamCompile Load(string runtime, string path)
    {
        if (!File.Exists(path))
        {
            throw new ToolFailure($"the upstream tree holds no {Path.GetRelativePath(runtime, path)}");
        }

        return Derive(XDocument.Load(path), Path.GetDirectoryName(path)!, runtime);
    }

    private static bool ForFramework(XElement item)
    {
        return item.AncestorsAndSelf().Any(e => FrameworkOnly().IsMatch((string?)e.Attribute("Condition") ?? ""));
    }

    private static bool Conditional(XElement element)
    {
        return element.Attribute("Condition") is not null || Deferred.Contains(element.Name.LocalName);
    }

    private static List<string>? Paths(XElement item, string directory, string runtime)
    {
        if (item.Attribute("Include") is not { } include || item.AncestorsAndSelf().Any(Conditional))
        {
            return null;
        }

        var text = include.Value
            .Replace("$(CommonTestPath)", Common(runtime, "tests"), StringComparison.Ordinal)
            .Replace("$(CommonPath)", Common(runtime, "src"), StringComparison.Ordinal)
            .Replace('\\', '/');
        return Unresolved().IsMatch(text)
            ? null
            : text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(path => Path.GetFullPath(path, directory))
                .ToList();
    }

    private static string Common(string runtime, string folder)
    {
        return Path.Join(runtime, Libraries, "Common", folder) + "/";
    }

    private static string Text(XElement item)
    {
        var attribute = item.Attribute("Include") ?? item.Attribute("Remove") ?? item.Attribute("Update");
        return attribute is null ? "Compile" : attribute.Value;
    }

    [GeneratedRegex(@"\A\s*'\$\(TargetFrameworkIdentifier\)'\s*==\s*'\.NETFramework'\s*\z")]
    private static partial Regex FrameworkOnly();

    [GeneratedRegex(@"[$@%]\(")]
    private static partial Regex Unresolved();
}
