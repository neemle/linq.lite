using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The programs of the start-up stage: a template class copied once for each site, and a class that names them all.
internal static class StartupSources
{
    private const string Declared = "class Site0\n";

    public static readonly IReadOnlyList<string> Templates = ["Chains", "Statics", "Single", "Shapes", "Generic"];

    public static string Folder(string template, int sites)
    {
        return template + "-" + sites.ToString(CultureInfo.InvariantCulture);
    }

    public static IReadOnlyDictionary<string, string> Files(string template, int sites)
    {
        if (!template.Contains(Declared, StringComparison.Ordinal))
        {
            throw new ToolFailure("the start-up template declares no class Site0");
        }

        var files = Enumerable.Range(0, sites).ToDictionary(
            site => $"Site{site}.cs",
            site => template.Replace(Declared, $"class Site{site}\n", StringComparison.Ordinal));
        files.Add("Sites.cs", Index(sites));
        return files;
    }

    public static void Write(string project)
    {
        foreach (var name in Templates)
        {
            var template = File.ReadAllText(Path.Join(project, name + ".cs")).ReplaceLineEndings("\n");
            foreach (var sites in StartupArm.Counts)
            {
                var folder = Path.Join(project, "Out", Folder(name, sites));
                Directory.CreateDirectory(folder);
                foreach (var (file, text) in Files(template, sites))
                {
                    File.WriteAllText(Path.Join(folder, file), text);
                }
            }
        }
    }

    private static string Index(int sites)
    {
        var calls = Enumerable.Range(0, sites).Select(site => $"        sum += Site{site}.Run(items);\n");
        return "internal static class Sites\n{\n    public static int Run(int[] items)\n    {\n"
            + "        var sum = 0;\n"
            + string.Concat(calls)
            + "        return sum;\n    }\n}\n";
    }
}
