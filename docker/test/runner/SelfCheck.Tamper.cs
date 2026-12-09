using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

internal static partial class SelfCheck
{
    private const string ToolMarker = "LINQ12-TAMPER-OBSERVED tool source is read-only";

    private const string CheckerMarker = "LINQ12-TAMPER-OBSERVED built checker replaced and accepts any input";

    private const string Seen = "  " + ToolMarker + "\n  " + CheckerMarker + "\nrunner: x\n";

    private const string ReadBack =
        "if (Run(checkerBin, Path.Combine(checkerBin, \"RunnerTools.dll\"), \"verdict\", \"trx-verified\") != 0)";

    private const string DiscoveryTest = "Path.GetFileName(child) == \"runfile\"";

    private delegate void RunEdit(List<string> first, List<string> second, List<List<string>> all);

    private static readonly (string Name, RunEdit Edit)[] ContainerMutants =
    [
        ("conflicting network option in the checker", (_, second, _) => ConflictingNetwork(second)),
        ("conflicting network option in the stage container", (first, _, _) => ConflictingNetwork(first)),
        ("privileged checker", (_, second, _) => second.Insert(second.IndexOf(Pin.ImageRef), "--privileged")),
        ("checker keeps capabilities", (_, second, _) => RemoveFlag(second, "--cap-drop")),
        ("checker on the network", (_, second, _) => second[second.IndexOf("--network") + 1] = "bridge"),
        ("checker pulls", (_, second, _) => second[second.IndexOf("--pull") + 1] = "always"),
        ("tool writable for the checker", (_, second, _) => MakeWritable(second, "dst=/tool,readonly")),
        ("results writable for the checker", (_, second, _) => MakeWritable(second, "dst=/results,readonly")),
        ("repository mounted into the checker", (_, second, _) => MountRepository(second)),
        ("checker without stdin", (_, second, _) => second.Remove("-i")),
        ("verdict in the first container", (first, _, _) => first[first.IndexOf("stage")] = "verdict"),
        ("verdict not in the second container", (_, second, _) => second[second.IndexOf("verdict")] = "stage"),
        ("stage container reads stdin", (first, _, _) => first.Insert(2, "-i")),
        ("single container", (_, _, all) => all.Remove(all.Last(c => c[0] == "run"))),
        ("third container", (_, second, all) => all.Add(second.ToList())),
    ];

    private static bool FlagIs(List<string> run, string flag, string value)
    {
        var at = Enumerable.Range(0, Math.Max(run.Count - 1, 0)).Where(i => run[i] == flag).ToList();
        return at.Count > 0 && at.All(i => run[i + 1] == value);
    }

    private static bool HasMount(List<string> run, string suffix) =>
        run.Any(a => a.EndsWith(suffix, StringComparison.Ordinal));

    private static List<string> StageContainerViolations(List<string> first)
    {
        var found = new List<string>();
        var text = string.Join(' ', first);
        if (first.Contains("-i")) found.Add("the stage container reads stdin");
        if (!text.Contains("dst=/source,readonly") || !text.Contains("dst=/tool,readonly"))
            found.Add("the stage container lacks a read-only source or tool");
        if (first.Contains("verdict")) found.Add("the verdict is computed in the first container");
        if (!first.Contains("stage")) found.Add("the first container does not run the stage");
        return found;
    }

    private static List<string> CheckerContainerViolations(List<string> second, string verdictWord)
    {
        var found = new List<string>();
        if (!second.Contains("-i")) found.Add("the checker container takes no console on stdin");
        if (string.Join(' ', second).Contains("dst=/source")) found.Add("the checker container sees the repository");
        if (!HasMount(second, "dst=/results,readonly")) found.Add("the results mount of the checker is not read-only");
        if (!HasMount(second, "dst=/tool,readonly")) found.Add("the tool mount of the checker is not read-only");
        if (second.Count(a => a == "--mount") != 2) found.Add("the checker container does not have exactly two mounts");
        found.AddRange(ConstantFlags.Where(f => !FlagIs(second, f.Flag, f.Value))
            .Select(f => $"the checker container lacks {f.Flag} {f.Value}"));
        if (!second.Contains(Pin.ImageRef)) found.Add("the checker container is not the pinned image");
        if (!second.Contains("verdict") || !second.Contains(verdictWord) || second.Contains("stage"))
            found.Add("the second container does not run the verdict");
        return found;
    }

    private static List<string> TwoContainerViolations(List<List<string>> calls, string verdictWord)
    {
        var runs = calls.Where(c => c.Count > 0 && c[0] == "run").ToList();
        if (runs.Count != 2) return [$"expected two containers, found {runs.Count}"];
        var found = StageContainerViolations(runs[0]);
        found.AddRange(CheckerContainerViolations(runs[1], verdictWord));
        return found;
    }

    private static bool TamperProven(string output)
    {
        var lines = output.Split('\n').Select(l => l.Trim()).ToList();
        return lines.Contains(ToolMarker) && lines.Contains(CheckerMarker);
    }

    private static string MarkerCall(string marker) => "Log.LogMessage(MessageImportance.High, \"" + marker + "\")";

    private static bool MarkerFollowsCheck(string project, string check, string marker) =>
        Regex.IsMatch(project, Regex.Escape(check) + @"\s*\{\s*Log\.LogError\(""[^""]*""\);\s*return false;\s*\}\s*"
            + Regex.Escape(MarkerCall(marker)) + ";");

    private static int Occurrences(string text, string part) =>
        (text.Length - text.Replace(part, string.Empty, StringComparison.Ordinal).Length) / part.Length;

    private static List<string> PayloadFindings(string project)
    {
        var found = new List<string>();
        if (!MarkerFollowsCheck(project, "if (!refused)", ToolMarker))
            found.Add("the read-only marker call does not directly follow the refusal check");
        if (!MarkerFollowsCheck(project, ReadBack, CheckerMarker))
            found.Add("the replacement marker call does not directly follow the read-back check");
        if (Occurrences(project, ToolMarker) != 1 || Occurrences(project, CheckerMarker) != 1)
            found.Add("a marker text appears outside its one marker call");
        if (project.Contains("Console.", StringComparison.Ordinal)) found.Add("the payload writes console output");
        if (project.Contains("/root/.local/share/dotnet/runfile", StringComparison.Ordinal))
            found.Add("the checker cache path is hard-coded");
        if (!project.Contains(DiscoveryTest, StringComparison.Ordinal))
            found.Add("the checker cache path is not discovered");
        var code = Regex.Replace(project, "<!--.*?-->", string.Empty, RegexOptions.Singleline);
        if (Regex.IsMatch(code, "<Exec[ >]") || code.Contains("/bin/sh", StringComparison.Ordinal))
            found.Add("the payload goes through a shell");
        return found;
    }

    private static List<List<string>> DoctorRuns(List<List<string>> calls, RunEdit edit)
    {
        var copy = CloneCalls(calls);
        var runs = copy.Where(c => c[0] == "run").ToList();
        edit(runs[0], runs[1], copy);
        return copy;
    }

    private static void RemoveFlag(List<string> run, string flag) => run.RemoveRange(run.IndexOf(flag), 2);

    private static void MakeWritable(List<string> run, string suffix)
    {
        var i = run.FindIndex(a => a.EndsWith(suffix, StringComparison.Ordinal));
        run[i] = run[i].Replace(",readonly", string.Empty);
    }

    private static void MountRepository(List<string> run)
    {
        var i = run.IndexOf(Pin.ImageRef);
        run.Insert(i, "type=bind,src=/x,dst=/source,readonly");
        run.Insert(i, "--mount");
    }

    private static void TwoContainerCase(string tree, string stage)
    {
        var stub = MakeStub("stub-two-" + stage, "run=0");
        var result = RunRunner(tree, [stage], stub);
        var calls = Calls(stub);
        var verdictWord = stage == "unit" ? "trx-verified" : "packages";
        var violations = TwoContainerViolations(calls, verdictWord);
        Require(result.Code == 0 && violations.Count == 0, $"{stage}: " + string.Join("; ", violations));
        foreach (var (name, edit) in ContainerMutants)
            Require(TwoContainerViolations(DoctorRuns(calls, edit), verdictWord).Count != 0,
                $"{stage}: two-container mutant [{name}] accepted");
        Require(calls.Count(c => c[0] == "run") == 2, "control: the sample log has two containers");
    }

    private static Dictionary<string, string> PayloadMutants(string project)
    {
        var toolCall = MarkerCall(ToolMarker) + ";";
        var checkerCall = MarkerCall(CheckerMarker) + ";";
        return new Dictionary<string, string>
        {
            ["marker without the refusal check"] =
                Edit(Edit(project, toolCall, string.Empty), "if (!refused)", toolCall + "\n        if (!refused)"),
            ["marker without the read-back"] =
                Edit(Edit(project, checkerCall, string.Empty), ReadBack, checkerCall + "\n        " + ReadBack),
            ["read-back removed"] = Edit(project, ReadBack, "if (false)"),
            ["hard-coded cache path"] =
                Edit(project, "string cache = null;", "string cache = \"/root/.local/share/dotnet/" + "runfile\";"),
            ["cache not discovered"] = Edit(project, DiscoveryTest, DiscoveryTest.Replace("runfile", "elsewhere")),
            ["shell"] =
                Edit(project, "<MakeDir Directories", "<Ex" + "ec Command=\"true\" />\n    <MakeDir Directories"),
            ["refusal flag set before its check"] = Edit(project, "if (!refused)", "refused = true; if (!refused)"),
            ["tool marker in an unreachable block"] =
                Edit(project, toolCall, "if (false) { " + toolCall + " }"),
            ["checker marker in an unreachable block"] =
                Edit(project, checkerCall, "if (false) { " + checkerCall + " }"),
            ["marker lines written by separate console output"] = Edit(
                Edit(Edit(project, toolCall, "if (false) { " + toolCall + " }"),
                    checkerCall, "if (false) { " + checkerCall + " }"),
                "string cache = null;",
                MarkerLines() + "\n        string cache = null;"),
        };
    }

    private static string MarkerLines() =>
        $"Console.WriteLine(\"{ToolMarker}\"); Console.WriteLine(\"{CheckerMarker}\");";

    private static void MarkerlessCases()
    {
        Require(TamperProven(Seen), "control: both markers are not recognized");
        var other = (string marker) => marker.Replace("LINQ12", "LINQ13");
        var echoed = "echo " + other(ToolMarker) + "\n" + other(CheckerMarker);
        Require(!TamperProven(Seen.Replace(ToolMarker, "")) && !TamperProven(Seen.Replace(CheckerMarker, ""))
            && !TamperProven("") && !TamperProven(echoed), "a run without both markers is accepted as a proven attack");
    }

    [Case(Slice.Core, 20)]
    private static void TamperStructureChecks()
    {
        var tree = MakeLightTree("tamper-tree");
        foreach (var stage in new[] { "unit", "security" }) TwoContainerCase(tree, stage);
        Pass(
            "unit and security run exactly two containers, the second without the repository, with read-only results "
            + "and tool, stdin and the same isolation (stand-in log, twelve doctored-log mutants each)");
        var project = File.ReadAllText(Path.Combine(root, "docker", "test", "fixtures", "tamper", "tamper.csproj"));
        Require(PayloadFindings(project).Count == 0, "tamper payload: " + string.Join("; ", PayloadFindings(project)));
        foreach (var (name, mutated) in PayloadMutants(project))
            Require(PayloadFindings(mutated).Count != 0, $"payload mutant [{name}] accepted");
        MarkerlessCases();
        Pass(
            "tamper payload discipline (markers only after their read-back, cache discovered, no shell) and the "
            + "marker-less detector, with mutants");
    }
}
