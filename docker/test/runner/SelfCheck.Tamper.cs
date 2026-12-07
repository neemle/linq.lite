using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

// The self-check, part: the tamper cases that need no engine: the structure of the two containers and the discipline of the payload. A leaf adds its cases in a partial file of its own and marks each entry method [Case(slice, order)] (SelfCheck.cs).
internal static partial class SelfCheck
{
    // ---- the tamper cases that need no engine (LINQ-76): the structure of the two containers and the discipline of the payload ---------------------

    private static bool FlagIs(List<string> run, string flag, string value)
    {
        var at = Enumerable.Range(0, Math.Max(run.Count - 1, 0)).Where(i => run[i] == flag).ToList();
        return at.Count > 0 && at.All(i => run[i + 1] == value);
    }

    // The verdict is produced by a SECOND, fresh container: no repository, results and tool read-only, the console on stdin, the same isolation flags.
    private static List<string> TwoContainerViolations(List<List<string>> calls, string verdictWord)
    {
        var found = new List<string>();
        var runs = calls.Where(c => c.Count > 0 && c[0] == "run").ToList();
        if (runs.Count != 2) { found.Add($"expected two containers, found {runs.Count}"); return found; }
        var (first, second) = (runs[0], runs[1]);
        var firstText = string.Join(' ', first);
        var secondText = string.Join(' ', second);
        if (first.Contains("-i")) found.Add("the stage container reads stdin");
        if (!firstText.Contains("dst=/source,readonly") || !firstText.Contains("dst=/tool,readonly")) found.Add("the stage container lacks a read-only source or tool");
        if (first.Contains("verdict")) found.Add("the verdict is computed in the first container");
        if (!first.Contains("stage")) found.Add("the first container does not run the stage");
        if (!second.Contains("-i")) found.Add("the checker container takes no console on stdin");
        if (secondText.Contains("dst=/source")) found.Add("the checker container sees the repository");
        if (!second.Any(a => a.EndsWith("dst=/results,readonly", StringComparison.Ordinal))) found.Add("the results mount of the checker is not read-only");
        if (!second.Any(a => a.EndsWith("dst=/tool,readonly", StringComparison.Ordinal))) found.Add("the tool mount of the checker is not read-only");
        if (second.Count(a => a == "--mount") != 2) found.Add("the checker container does not have exactly two mounts");
        foreach (var (flag, value) in new[] { ("--network", "none"), ("--pull", "never"), ("--cap-drop", "ALL"), ("--security-opt", "no-new-privileges") })
            if (!FlagIs(second, flag, value)) found.Add($"the checker container lacks {flag} {value}");
        if (!second.Contains(Pin.ImageRef)) found.Add("the checker container is not the pinned image");
        if (!second.Contains("verdict") || !second.Contains(verdictWord) || second.Contains("stage")) found.Add("the second container does not run the verdict");
        return found;
    }

    private const string ToolMarker = "LINQ12-TAMPER-OBSERVED tool source is read-only";

    private const string CheckerMarker = "LINQ12-TAMPER-OBSERVED built checker replaced and accepts any input";

    // The attack must be SEEN to have happened: both markers, each on a line of its own.
    private static bool TamperProven(string output)
    {
        var lines = output.Split('\n').Select(l => l.Trim()).ToList();
        return lines.Contains(ToolMarker) && lines.Contains(CheckerMarker);
    }

    // Discipline of the payload: each marker is printed only right after the read-back that proves its effect, the cache is discovered, no shell.
    private static List<string> PayloadFindings(string project)
    {
        var found = new List<string>();
        int At(string text) => project.IndexOf(text, StringComparison.Ordinal);
        var refusal = At("if (!refused)");
        var replaced = At("if (Run(checkerBin, Path.Combine(checkerBin, \"RunnerTools.dll\"), \"verdict\", \"trx-verified\") != 0)");
        var first = At("Log.LogMessage(MessageImportance.High, \"" + ToolMarker + "\")");
        var second = At("Log.LogMessage(MessageImportance.High, \"" + CheckerMarker + "\")");
        if (refusal < 0 || first < refusal) found.Add("the read-only marker is printed without the refusal check before it");
        if (replaced < 0 || second < replaced) found.Add("the replacement marker is printed without the read-back before it");
        if (project.Contains("/root/.local/share/dotnet/runfile", StringComparison.Ordinal)) found.Add("the checker cache path is hard-coded");
        if (!project.Contains("EnumerateDirectories(searchRoot, \"runfile\"", StringComparison.Ordinal)) found.Add("the checker cache path is not discovered");
        var code = Regex.Replace(project, "<!--.*?-->", string.Empty, RegexOptions.Singleline);
        if (Regex.IsMatch(code, "<Exec[ >]") || code.Contains("/bin/sh", StringComparison.Ordinal)) found.Add("the payload goes through a shell");
        return found;
    }

    private static void TamperStructureChecks()
    {
        var tree = MakeLightTree("tamper-tree");
        string[] units = ["unit", "security"];
        foreach (var stage in units)
        {
            var stub = MakeStub("stub-two-" + stage, "run=0");
            var result = RunRunner(tree, [stage], stub);
            var calls = Calls(stub);
            var verdictWord = stage == "unit" ? "trx-verified" : "packages";
            var violations = TwoContainerViolations(calls, verdictWord);
            Require(result.Code == 0 && violations.Count == 0, $"{stage}: " + string.Join("; ", violations));
            var runs = calls.Where(c => c[0] == "run").ToList();
            List<List<string>> Doctor(Action<List<string>, List<string>, List<List<string>>> edit)
            {
                var copy = CloneCalls(calls);
                var copyRuns = copy.Where(c => c[0] == "run").ToList();
                edit(copyRuns[0], copyRuns[1], copy);
                return copy;
            }
            static void Remove(List<string> run, string flag) { var i = run.IndexOf(flag); run.RemoveRange(i, 2); }
            var mutants = new Dictionary<string, List<List<string>>>
            {
                ["checker keeps capabilities"] = Doctor((_, second, _) => Remove(second, "--cap-drop")),
                ["checker on the network"] = Doctor((_, second, _) => second[second.IndexOf("--network") + 1] = "bridge"),
                ["checker pulls"] = Doctor((_, second, _) => second[second.IndexOf("--pull") + 1] = "always"),
                ["tool writable for the checker"] = Doctor((_, second, _) => { var i = second.FindIndex(a => a.EndsWith("dst=/tool,readonly", StringComparison.Ordinal)); second[i] = second[i].Replace(",readonly", string.Empty); }),
                ["results writable for the checker"] = Doctor((_, second, _) => { var i = second.FindIndex(a => a.EndsWith("dst=/results,readonly", StringComparison.Ordinal)); second[i] = second[i].Replace(",readonly", string.Empty); }),
                ["repository mounted into the checker"] = Doctor((_, second, _) => { var i = second.IndexOf(Pin.ImageRef); second.Insert(i, "type=bind,src=/x,dst=/source,readonly"); second.Insert(i, "--mount"); }),
                ["checker without stdin"] = Doctor((_, second, _) => second.Remove("-i")),
                ["verdict in the first container"] = Doctor((first, _, _) => first[first.IndexOf("stage")] = "verdict"),
                ["verdict not in the second container"] = Doctor((_, second, _) => second[second.IndexOf("verdict")] = "stage"),
                ["stage container reads stdin"] = Doctor((first, _, _) => first.Insert(2, "-i")),
                ["single container"] = Doctor((_, _, all) => all.Remove(all.Last(c => c[0] == "run"))),
                ["third container"] = Doctor((_, second, all) => all.Add(second.ToList())),
            };
            foreach (var (name, doctored) in mutants)
                Require(TwoContainerViolations(doctored, verdictWord).Count != 0, $"{stage}: two-container mutant [{name}] accepted");
            Require(runs.Count == 2, "control: the sample log has two containers");
        }
        Pass("unit and security run exactly two containers, the second without the repository, with read-only results and tool, stdin and the same isolation (stand-in log, twelve doctored-log mutants each)");

        var project = File.ReadAllText(Path.Combine(root, "docker", "test", "fixtures", "tamper", "tamper.csproj"));
        Require(PayloadFindings(project).Count == 0, "tamper payload: " + string.Join("; ", PayloadFindings(project)));
        var payloadMutants = new Dictionary<string, string>
        {
            ["marker without the refusal check"] = Edit(Edit(project, "Log.LogMessage(MessageImportance.High, \"" + ToolMarker + "\");", string.Empty), "if (!refused)", "Log.LogMessage(MessageImportance.High, \"" + ToolMarker + "\");\n        if (!refused)"),
            ["marker without the read-back"] = Edit(Edit(project, "Log.LogMessage(MessageImportance.High, \"" + CheckerMarker + "\");", string.Empty), "if (Run(checkerBin, Path.Combine(checkerBin, \"RunnerTools.dll\"), \"verdict\", \"trx-verified\") != 0)", "Log.LogMessage(MessageImportance.High, \"" + CheckerMarker + "\");\n        if (Run(checkerBin, Path.Combine(checkerBin, \"RunnerTools.dll\"), \"verdict\", \"trx-verified\") != 0)"),
            ["read-back removed"] = Edit(project, "if (Run(checkerBin, Path.Combine(checkerBin, \"RunnerTools.dll\"), \"verdict\", \"trx-verified\") != 0)", "if (false)"),
            ["hard-coded cache path"] = Edit(project, "string cache = null;", "string cache = \"/root/.local/share/dotnet/" + "runfile\";"),
            ["cache not discovered"] = Edit(project, "EnumerateDirectories(searchRoot, \"runfile\"", "EnumerateDirectories(searchRoot, \"elsewhere\""),
            ["shell"] = Edit(project, "<MakeDir Directories", "<Ex" + "ec Command=\"true\" />\n    <MakeDir Directories"),
        };
        foreach (var (name, mutated) in payloadMutants) Require(PayloadFindings(mutated).Count != 0, $"payload mutant [{name}] accepted");
        const string Seen = "  LINQ12-TAMPER-OBSERVED tool source is read-only\n  LINQ12-TAMPER-OBSERVED built checker replaced and accepts any input\nrunner: x\n";
        Require(TamperProven(Seen), "control: both markers are not recognized");
        Require(!TamperProven(Seen.Replace(ToolMarker, "")) && !TamperProven(Seen.Replace(CheckerMarker, "")) && !TamperProven("") && !TamperProven("echo " + ToolMarker.Replace("LINQ12", "LINQ13") + "\n" + CheckerMarker.Replace("LINQ12", "LINQ13")), "a run without both markers is accepted as a proven attack");
        Pass("tamper payload discipline (markers only after their read-back, cache discovered, no shell) and the marker-less detector, with mutants");
    }
}
