namespace LinqRunner;

// The self-check of the per-project test expectation (LINQ-40, TestExpectation in tools/RunnerTools.cs). Every fixture is generated here.
// ExpectationChecks needs no engine: discovery and the rule over the TRX files, run in process on the same code the containers run, each negative with its positive control.
// ExpectationEngine (full slice, hosted CI) runs the real verdict entry in the pinned image, because only that proves the verdict calls the rule.
// Provenance of the case unlisted-assembly-supplies-count: LINQ-40, FULL, round 1.
internal static partial class SelfCheck
{
    private const string VsTestProject = "<Project Sdk=\"Microsoft.NET.Sdk\"><Target Name=\"VSTest\" /></Project>";
    private const string PlainProject = "<Project Sdk=\"Microsoft.NET.Sdk\" />";

    private static string RestoreResult(string library) => $"{{\"version\":3,\"targets\":{{\"net10.0\":{{}}}},\"libraries\":{{\"{library}\":{{\"type\":\"package\"}}}}}}";

    private static string NamedProject(string assemblyName, string condition = "") =>
        $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup{condition}><AssemblyName>{assemblyName}</AssemblyName></PropertyGroup><Target Name=\"VSTest\" /></Project>";

    // A tree as the unit stage sees it after the tests: the solution, the project files and the restore result of each project that has one.
    private static string ExpectationTree(string name, params (string Project, string Xml, string? Assets)[] projects)
    {
        var tree = FreshDirectory(name);
        foreach (var (project, xml, assets) in projects)
        {
            var directory = Path.Combine(tree, "tests", project);
            Directory.CreateDirectory(Path.Combine(directory, "obj"));
            File.WriteAllText(Path.Combine(directory, project + ".csproj"), xml);
            if (assets != null) File.WriteAllText(Path.Combine(directory, "obj", "project.assets.json"), assets);
        }
        // One entry sits in a solution folder and is written with backslashes.
        var entries = projects.Select((p, i) => i == 1 ? $"<Folder Name=\"/f/\"><Project Path=\"tests\\{p.Project}\\{p.Project}.csproj\" /></Folder>" : $"<Project Path=\"tests/{p.Project}/{p.Project}.csproj\" />");
        File.WriteAllText(Path.Combine(tree, "Linq.Lite.slnx"), "<Solution>" + string.Concat(entries) + "</Solution>");
        return tree;
    }

    private static string Definition(string assembly) => $"<UnitTest name=\"t\" storage=\"/work/bin/{assembly}\" />";

    private static string TrxText(int executed, string definitions) =>
        "<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\">" +
        $"<Results>{string.Concat(Enumerable.Repeat("<UnitTestResult testName=\"t\" outcome=\"Passed\" />", executed))}</Results><TestDefinitions>{definitions}</TestDefinitions>" +
        $"<ResultSummary outcome=\"Completed\"><Counters executed=\"{executed}\" passed=\"{executed}\" failed=\"0\" /></ResultSummary></TestRun>";

    private static string ExpectationResults(string name, string[]? list, params (int Executed, string Definitions)[] files)
    {
        var directory = FreshDirectory(name);
        if (list != null) File.WriteAllLines(Path.Combine(directory, TestExpectation.ListFile), list);
        for (var i = 0; i < files.Length; i++) File.WriteAllText(Path.Combine(directory, $"run{i}.trx"), TrxText(files[i].Executed, files[i].Definitions));
        return directory;
    }

    private static string NoResult(string assembly) => $"runner: unit: test assembly {assembly} has no executed test result";

    private static string Outside(string path) =>
        $"runner: unit: {path} declares a VSTest target outside a project file: declare it in the test project's file";

    private static string NoFacts(string path) => "runner: unit: cannot read the test-project facts of " + path;

    private static string TargetFile(string target) => $"<Project><Target Name=\"{target}\" /></Project>";

    // A listed sibling, a project with neither marker, and the files of the case.
    private static string OutsideTree(string label, params (string Path, string Text)[] files)
    {
        var tree = ExpectationTree("expect-outside-" + label,
            ("Alpha.Tests", VsTestProject, null), ("Lib", PlainProject, RestoreResult("Other/x")));
        foreach (var (path, text) in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(tree, path))!);
            File.WriteAllText(Path.Combine(tree, path), text);
        }
        return tree;
    }

    // Every case of a group is run before the group fails, so one red run names all of them.
    private static void CheckOutside(List<string> wrong, string label, string tree, params string[] expected)
    {
        var (found, errors) = TestExpectation.Discover(tree, "Linq.Lite.slnx");
        if (!errors.SequenceEqual(expected) || !found.SequenceEqual(["Alpha.Tests.dll"]))
            wrong.Add($"{label}: found [{string.Join(", ", found)}], errors [{string.Join(" | ", errors)}]");
    }

    private static void OutsideProjectChecks()
    {
        var wrong = new List<string>();
        CheckOutside(wrong, "directory-build-targets",
            OutsideTree("auto", ("Directory.Build.targets", TargetFile("VSTest"))), Outside("Directory.Build.targets"));
        var importing = "<Project Sdk=\"Microsoft.NET.Sdk\">" +
            "<Import Project=\"..\\..\\build\\run.include\" /></Project>";
        var included = "<!DOCTYPE Project SYSTEM \"absent.dtd\">" + TargetFile("vstest");
        CheckOutside(wrong, "imported-with-doctype",
            OutsideTree("included", ("tests/Lib/Lib.csproj", importing), ("build/run.include", included)),
            Outside("build/run.include"));
        var legacy = "<?xml version=\"1.0\" encoding=\"windows-1252\"?>" + TargetFile("VSTest");
        CheckOutside(wrong, "legacy-code-page",
            OutsideTree("legacy", ("build/legacy.include", legacy)), Outside("build/legacy.include"));
        foreach (var broken in new[] { "build/broken.targets", "build/broken.props" })
        {
            var tree = OutsideTree(Path.GetExtension(broken)[1..], (broken, "<Project>"));
            CheckOutside(wrong, broken, tree, NoFacts(broken));
        }
        OutsideProjectControl(wrong);
        Require(wrong.Count == 0, "VSTest target outside a project file: " + string.Join("; ", wrong));
        Pass("discovery refuses a VSTest target in Directory.Build.targets or in an imported file of another " +
            "extension, with a DOCTYPE or a legacy code page, and a broken .targets or .props file; " +
            "a .csproj, another target and non-XML text pass");
    }

    // The control: a .csproj outside the solution, another target name, files that do not parse or are not MSBuild
    // files, the excluded components bin and obj, and a directory link back to the root, which is not followed.
    private static void OutsideProjectControl(List<string> wrong)
    {
        var control = OutsideTree("control", ("tools/Spare/Spare.csproj", TargetFile("VSTest")),
            ("build/other.targets", TargetFile("Pack")), ("notes.txt", "not XML <"),
            ("build/half.include", "<Project><Target Name=\"VSTest\" />"),
            ("build/data.xml", "<Other><Target Name=\"VSTest\" /></Other>"),
            ("build/bin/a.targets", TargetFile("VSTest")), ("build/obj/b.targets", TargetFile("VSTest")));
        Directory.CreateSymbolicLink(Path.Combine(control, "build/up"), "..");
        CheckOutside(wrong, "control", control);
    }

    private static void UnreadableDiscoveryChecks()
    {
        var wrong = new List<string>();
        var dangling = OutsideTree("dangling", ("build/keep.txt", "x"));
        File.CreateSymbolicLink(Path.Combine(dangling, "build/gone.include"), "absent");
        CheckOutside(wrong, "unreadable-file", dangling, NoFacts("build/gone.include"));
        if (Environment.IsPrivilegedProcess)
            Skip("discovery of an unreadable directory: a privileged process reads it");
        else
        {
            var tree = OutsideTree("closed", ("closed/keep.txt", "x"));
            var closed = Path.Combine(tree, "closed");
            File.SetUnixFileMode(closed, UnixFileMode.None);
            try { CheckOutside(wrong, "unreadable-directory", tree, NoFacts("closed")); }
            finally
            {
                File.SetUnixFileMode(closed, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }
        Require(wrong.Count == 0, "unreadable parts of the working copy: " + string.Join("; ", wrong));
        Pass("discovery refuses a file or directory of the working copy that it cannot read");
    }

    private static void ExpectationChecks()
    {
        const string Alpha = "Alpha.Tests.dll", Beta = "Beta.Tests.dll";
        const string NoList = "runner: unit: test assembly list is missing or empty";

        // Discovery: a VSTest target (no restore result needed), the test SDK in the restore result, and a project that has neither (its package only shares the prefix of the SDK's name).
        var tree = ExpectationTree("expect-tree",
            ("Alpha.Tests", VsTestProject, null),
            ("Beta.Tests", PlainProject, RestoreResult("Microsoft.NET.Test.Sdk/x")),
            ("Lib", PlainProject, RestoreResult("Microsoft.NET.Test.Sdk.Extensions/x")),
            ("Gamma", NamedProject("Renamed.Checks"), null));
        var (found, errors) = TestExpectation.Discover(tree, "Linq.Lite.slnx");
        Require(errors.Count == 0 && found.SequenceEqual([Alpha, Beta, "Renamed.Checks.dll"]), $"test-project discovery: found [{string.Join(", ", found)}], errors [{string.Join(" | ", errors)}]");
        Pass("test-project discovery: a VSTest target and a restore result with the test SDK are each recognised, a project with neither is not, a literal AssemblyName names the file");

        // What discovery cannot decide it refuses: a silent miss would be the failure this rule exists for.
        void Refused(string label, string expected, params (string Project, string Xml, string? Assets)[] projects)
        {
            var (_, refused) = TestExpectation.Discover(ExpectationTree("expect-" + label, projects), "Linq.Lite.slnx");
            Require(refused.Contains(expected), $"discovery, {label}: expected [{expected}], got [{string.Join(" | ", refused)}]");
        }
        Refused("no-restore-result", "runner: unit: no restore result for tests/Lib/Lib.csproj", ("Lib", PlainProject, null));
        Refused("broken-restore-result", "runner: unit: cannot read the test-project facts of tests/Lib/Lib.csproj", ("Lib", PlainProject, "{"));
        Refused("broken-project", "runner: unit: cannot read the test-project facts of tests/Lib/Lib.csproj", ("Lib", "<Project>", null));
        Refused("computed-name", "runner: unit: cannot tell the assembly name of test project tests/A/A.csproj", ("A", NamedProject("$(Root).A"), null));
        Refused("conditional-name", "runner: unit: cannot tell the assembly name of test project tests/A/A.csproj", ("A", NamedProject("B", " Condition=\"'$(X)' == ''\""), null));
        Refused("same-name", "runner: unit: two test projects build Same.dll", ("A", NamedProject("Same"), null), ("B", NamedProject("Same"), null));
        Require(TestExpectation.Discover(FreshDirectory("expect-no-solution"), "Linq.Lite.slnx").Errors.Contains("runner: unit: cannot read Linq.Lite.slnx"), "a missing solution was not refused");
        Pass("test-project discovery refuses a missing or broken restore result, project or solution, a computed or conditional assembly name and two test projects with one name");
        OutsideProjectChecks();
        UnreadableDiscoveryChecks();

        // The rule over the TRX files.
        string[] both = [Alpha, Beta];
        void Expect(string label, string[]? list, (int Executed, string Definitions)[] files, params string[] expected)
        {
            var lines = TestExpectation.Unexecuted(ExpectationResults("expect-" + label, list, files));
            Require(lines.SequenceEqual(expected), $"expectation, {label}: expected [{string.Join(" | ", expected)}], got [{string.Join(" | ", lines)}]");
        }
        // The control of every negative below: Beta is named only by codeBase of a TestMethod, as a Windows path in other letter case.
        var betaByCodeBase = "<UnitTest name=\"t\"><TestMethod codeBase=\"C:\\w\\BETA.TESTS.DLL\" /></UnitTest>";
        Expect("all-executed", both, [(2, Definition(Alpha)), (1, betaByCodeBase)]);
        Expect("zero-beside-running-sibling", both, [(5, Definition(Alpha)), (0, Definition(Beta))], NoResult(Beta));
        Expect("named-by-no-trx", both, [(5, Definition(Alpha))], NoResult(Beta));
        Expect("only-the-sibling-named", both, [(1, Definition(Alpha)), (1, Definition(Alpha))], NoResult(Beta));
        // One TRX that names two assemblies cannot say which of them ran: it credits neither, even when the counter is positive. Two listed names also fail on their own.
        var shared = $"runner: unit: run0.trx names more than one test assembly ({Alpha}, {Beta}): its results cannot be attributed";
        Expect("shared-trx", both, [(1, Definition(Alpha) + Definition(Beta))], shared, NoResult(Alpha), NoResult(Beta));
        Expect("shared-trx-beside-own-files", both, [(1, Definition(Alpha) + Definition(Beta)), (1, Definition(Alpha)), (1, Definition(Beta))], shared);
        Expect("shared-trx-with-nothing-executed", both, [(0, Definition(Alpha) + Definition(Beta)), (1, Definition(Alpha)), (1, Definition(Beta))]);
        Expect("unlisted-assembly-supplies-count",
            [Alpha],
            [(1, Definition(Alpha) + Definition("Lib.dll"))],
            NoResult(Alpha));
        // Its control: the same mixed TRX does no harm when the listed assembly has a TRX of its own.
        Expect("mixed-trx-beside-own-file", [Alpha], [(1, Definition(Alpha) + Definition("Lib.dll")), (1, Definition(Alpha))]);
        Expect("list-missing", null, [(1, Definition(Alpha))], NoList);
        Expect("list-empty", ["", " "], [(1, Definition(Alpha))], NoList);
        Pass("per-assembly rule: all executed passes; a zero-test sibling, an assembly in no TRX, a TRX shared with another assembly (listed or not) and a missing or empty list each fail naming the case");
    }

    // The verdict entry as the runner starts it (same words, mounts and stdin): the rule must be called there, after the checks that already passed.
    private static void ExpectationEngine()
    {
        var tool = ToolDirectory("expectation-tool");
        (int Code, string Output) Run(string label, string[]? list)
        {
            var directory = ExpectationResults("expect-engine-" + label, list, (1, Definition("Alpha.Tests.dll")));
            File.WriteAllLines(Path.Combine(directory, "assemblies.txt"), ["Alpha.Tests.dll", "Beta.Tests.dll"]);
            var argv = Core.ContainerArgv(Pin.ImageRef, [Core.Mount(directory, "/results", true), Core.Mount(tool, "/tool", true)], ["dotnet", "run", "/tool/RunnerTools.cs", "--", "verdict", "trx-verified"], true);
            return Exec(RealDocker, argv, stdin: "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1\n");
        }
        var control = Run("control", ["Alpha.Tests.dll"]);
        Require(control.Code == 0 && control.Output.Contains("Executed 1 tests; failed 0.", StringComparison.Ordinal), "verdict control with every listed assembly executed was rejected: " + control.Output);
        var uncredited = Run("uncredited", ["Alpha.Tests.dll", "Beta.Tests.dll"]);
        Require(uncredited.Code != 0 && uncredited.Output.Contains(NoResult("Beta.Tests.dll"), StringComparison.Ordinal), $"the verdict accepted a listed assembly without an executed result: {uncredited.Code} {uncredited.Output}");
        var unlisted = Run("no-list", null);
        Require(unlisted.Code != 0 && unlisted.Output.Contains("runner: unit: test assembly list is missing or empty", StringComparison.Ordinal), $"the verdict accepted results without a test assembly list: {unlisted.Code} {unlisted.Output}");
        Pass("hosted: the verdict container fails a listed test assembly without an executed result and a missing list (control with every listed assembly executed passes)");
    }
}
