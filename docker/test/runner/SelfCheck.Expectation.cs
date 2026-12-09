using System.Text;

namespace LinqRunner;

internal static partial class SelfCheck
{
    private const string VsTestProject = "<Project Sdk=\"Microsoft.NET.Sdk\"><Target Name=\"VSTest\" /></Project>";
    private const string PlainProject = "<Project Sdk=\"Microsoft.NET.Sdk\" />";
    private const string Alpha = "Alpha.Tests.dll";
    private const string Beta = "Beta.Tests.dll";
    private const string NoList = "runner: unit: test assembly list is missing or empty";
    private static readonly TimeSpan ArmWait = TimeSpan.FromSeconds(5);
    private const string PassedResult = "<UnitTestResult testName=\"t\" outcome=\"Passed\" />";

    private static string RestoreResult(string library) =>
        $"{{\"version\":3,\"targets\":{{\"net10.0\":{{}}}},\"libraries\":{{\"{library}\":{{\"type\":\"package\"}}}}}}";

    private static string NamedProject(string assemblyName, string condition = "") =>
        "<Project Sdk=\"Microsoft.NET.Sdk\">" +
        $"<PropertyGroup{condition}><AssemblyName>{assemblyName}</AssemblyName></PropertyGroup>" +
        "<Target Name=\"VSTest\" /></Project>";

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
        var entries = projects.Select((p, i) => i == 1
            ? $"<Folder Name=\"/f/\"><Project Path=\"tests\\{p.Project}\\{p.Project}.csproj\" /></Folder>"
            : $"<Project Path=\"tests/{p.Project}/{p.Project}.csproj\" />");
        File.WriteAllText(Path.Combine(tree, "Linq.Lite.slnx"), "<Solution>" + string.Concat(entries) + "</Solution>");
        return tree;
    }

    private static string Definition(string assembly) => $"<UnitTest name=\"t\" storage=\"/work/bin/{assembly}\" />";

    private static string TrxText(int executed, string definitions) =>
        "<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\">" +
        $"<Results>{string.Concat(Enumerable.Repeat(PassedResult, executed))}</Results>" +
        $"<TestDefinitions>{definitions}</TestDefinitions>" +
        $"<ResultSummary outcome=\"Completed\"><Counters executed=\"{executed}\" passed=\"{executed}\" " +
        "failed=\"0\" /></ResultSummary></TestRun>";

    private static string ExpectationResults(
        string name, string[]? list, params (int Executed, string Definitions)[] files)
    {
        var directory = FreshDirectory(name);
        if (list != null) File.WriteAllLines(Path.Combine(directory, TestExpectation.ListFile), list);
        for (var i = 0; i < files.Length; i++)
            File.WriteAllText(Path.Combine(directory, $"run{i}.trx"), TrxText(files[i].Executed, files[i].Definitions));
        return directory;
    }

    private static string NoResult(string assembly) =>
        $"runner: unit: test assembly {assembly} has no executed test result";

    private static string Outside(string path) =>
        $"runner: unit: {path} declares a VSTest target outside a project file: declare it in the test project's file";

    private static string NoFacts(string path) => "runner: unit: cannot read the test-project facts of " + path;

    private static string TargetFile(string target) => $"<Project><Target Name=\"{target}\" /></Project>";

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

    private static (List<string> Assemblies, List<string> Errors)? DiscoverWithinWait(string tree)
    {
        var discovery = Task.Run(() => TestExpectation.Discover(tree, "Linq.Lite.slnx"));
        return discovery.Wait(ArmWait) ? discovery.Result : null;
    }

    private static void CheckOutside(List<string> wrong, string label, string tree, params string[] expected)
    {
        if (DiscoverWithinWait(tree) is not { } result) { wrong.Add($"{label}: discovery did not return"); return; }
        var (found, errors) = result;
        if (!errors.SequenceEqual(expected) || !found.SequenceEqual([Alpha]))
            wrong.Add($"{label}: {Described(found, errors)}");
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
        OutsideReadingChecks(wrong);
        Require(wrong.Count == 0, "VSTest target outside a project file: " + string.Join("; ", wrong));
        Pass("discovery refuses a VSTest target in Directory.Build.targets or in an imported file of another " +
            "extension, with a DOCTYPE, a legacy code page, a byte that is not UTF-8 in a comment, a character " +
            "reference to a control character or UTF-16 with a byte order mark, and a broken .targets or .props " +
            "file; a .csproj, another target and non-XML text pass");
    }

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

    private static void OutsideReadingChecks(List<string> wrong)
    {
        const string Target = "<Target Name=\"VSTest\" />";
        byte[] Utf16(string text) => [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(text)];
        var cases = new (string Label, byte[] Content)[]
        {
            ("byte-not-utf8-in-comment", Encoding.Latin1.GetBytes($"<Project><!-- caf\u00e9 -->{Target}</Project>")),
            ("control-character-reference",
                Encoding.UTF8.GetBytes($"<Project>{Target}<Item Include=\"&#1;\" /></Project>")),
            ("utf16-with-byte-order-mark", Utf16($"<Project>{Target}</Project>")),
        };
        foreach (var (label, content) in cases)
        {
            var tree = OutsideTree("reading-" + label);
            Directory.CreateDirectory(Path.Combine(tree, "shared"));
            File.WriteAllBytes(Path.Combine(tree, "shared", "read.include"), content);
            CheckOutside(wrong, label, tree, Outside("shared/read.include"));
        }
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
        DiscoveryChecks();
        RefusalChecks();
        OutsideProjectChecks();
        UnreadableDiscoveryChecks();
        NameComparisonChecks();
        FilesOpenedChecks();
        PerAssemblyChecks();
    }

    private static void DiscoveryChecks()
    {
        var tree = ExpectationTree("expect-tree",
            ("Alpha.Tests", VsTestProject, null),
            ("Beta.Tests", PlainProject, RestoreResult("Microsoft.NET.Test.Sdk/x")),
            ("Lib", PlainProject, RestoreResult("Microsoft.NET.Test.Sdk.Extensions/x")),
            ("Gamma", NamedProject("Renamed.Checks"), null));
        var (found, errors) = TestExpectation.Discover(tree, "Linq.Lite.slnx");
        Require(errors.Count == 0 && found.SequenceEqual([Alpha, Beta, "Renamed.Checks.dll"]),
            $"test-project discovery: found [{string.Join(", ", found)}], errors [{string.Join(" | ", errors)}]");
        Pass("test-project discovery: a VSTest target and a restore result with the test SDK are each recognised, " +
            "a project with neither is not, a literal AssemblyName names the file");
    }

    private static string TargetProject(string target) =>
        $"<Project Sdk=\"Microsoft.NET.Sdk\"><Target Name=\"{target}\" /></Project>";

    private static string Described(List<string> found, List<string> errors) =>
        $"found [{string.Join(", ", found)}], errors [{string.Join(" | ", errors)}]";

    private static void NameComparisonChecks()
    {
        var wrong = new List<string>();
        CheckOutside(wrong, "escaped-name-outside-a-project-file",
            OutsideTree("escaped", ("shared/escaped.include", TargetFile("VS%54est"))),
            Outside("shared/escaped.include"));
        CheckOutside(wrong, "invalid-or-padded-escape-outside-a-project-file",
            OutsideTree("unescaped", ("shared/invalid.include", TargetFile("VS%5Gest")),
                ("shared/padded.include", TargetFile("VSTest%20"))));
        NameInProjectChecks(wrong);
        Require(wrong.Count == 0, "target name comparison: " + string.Join("; ", wrong));
        Pass("a VSTest target named with a percent escape (VS%54est) is recognised in an imported file of another " +
            "extension and in a project of the solution; an invalid escape (VS%5Gest) and a name that differs " +
            "after unescaping (VSTest%20) are neither refused nor listed");
    }

    private static void NameInProjectChecks(List<string> wrong)
    {
        var (found, errors) = TestExpectation.Discover(
            ExpectationTree("expect-escaped-project", ("Escaped.Tests", TargetProject("VS%54est"), null)),
            "Linq.Lite.slnx");
        if (errors.Count > 0 || !found.SequenceEqual(["Escaped.Tests.dll"]))
            wrong.Add("escaped-name-in-a-project: " + Described(found, errors));
        var (listed, refused) = TestExpectation.Discover(
            ExpectationTree("expect-unescaped-projects", ("Invalid", TargetProject("VS%5Gest"), null),
                ("Padded", TargetProject("VSTest%20"), null)), "Linq.Lite.slnx");
        var noResult = "runner: unit: no restore result for tests/";
        if (listed.Count > 0 || !refused.SequenceEqual([noResult + "Invalid/Invalid.csproj",
                noResult + "Padded/Padded.csproj"]))
            wrong.Add("invalid-or-padded-escape-in-a-project: " + Described(listed, refused));
    }

    private static string PaddedTarget(long length) => TargetFile("VSTest").PadRight((int)length);

    private static void MakeFifo(string path)
    {
        using var mkfifo = System.Diagnostics.Process.Start("mkfifo", path)!;
        mkfifo.WaitForExit();
        Require(mkfifo.ExitCode == 0, "could not create the FIFO " + path);
    }

    private static void FifoMustNotHang()
    {
        var tree = OutsideTree("fifo");
        var fifo = Path.Combine(tree, "blocked.include");
        using var mkfifo = System.Diagnostics.Process.Start("mkfifo", fifo)!;
        mkfifo.WaitForExit();
        Require(mkfifo.ExitCode == 0, "could not create FIFO");

        var discovery = Task.Run(() => TestExpectation.Discover(tree, "Linq.Lite.slnx"));
        Require(discovery.Wait(TimeSpan.FromSeconds(2)), "discovery hung opening a FIFO");
    }

    private static Task SwapLink(string link, string next, CancellationToken stop) => Task.Run(() =>
    {
        while (!stop.IsCancellationRequested)
        {
            File.CreateSymbolicLink(next, "../bin/pipe");
            File.Move(next, link, overwrite: true);
            File.CreateSymbolicLink(next, "regular");
            File.Move(next, link, overwrite: true);
        }
    });

    private static void ReplacedFileMustNotHang()
    {
        var tree = OutsideTree("replace-race", ("shared/regular", "x"));
        var directory = Path.Combine(tree, "shared");
        var fifo = Path.Combine(tree, "bin", "pipe");
        Directory.CreateDirectory(Path.GetDirectoryName(fifo)!);
        MakeFifo(fifo);

        var link = Path.Combine(directory, "race.include");
        var next = Path.Combine(directory, "next-link");
        File.CreateSymbolicLink(link, "regular");

        using var stop = new CancellationTokenSource();
        var swapper = SwapLink(link, next, stop.Token);

        try
        {
            for (var i = 0; i < 1000; i++)
            {
                var discovery = Task.Run(() =>
                    TestExpectation.Discover(tree, "Linq.Lite.slnx"));
                Require(discovery.Wait(TimeSpan.FromMilliseconds(200)),
                    "discovery hung after a checked file was replaced by a FIFO");
            }
        }
        finally
        {
            stop.Cancel();
            swapper.Wait();
        }
    }

    private sealed class EndlessStream(long cap) : Stream
    {
        public long Handed { get; private set; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var served = (int)Math.Min(count, cap - Handed);
            Array.Fill(buffer, (byte)' ', offset, served);
            Handed += served;
            return served;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private static void BoundedReadCheck(List<string> wrong)
    {
        var bound = TestExpectation.MaxScanLength;
        var endless = new EndlessStream(4 * bound);
        var kept = TestExpectation.ReadAtMost(endless, bound).Length;
        if (endless.Handed != bound + 1 || kept != bound + 1)
            wrong.Add($"bounded-read: handed out {endless.Handed}, kept {kept}, bound {bound}");
    }

    private static FileStream LiveFifo(string path, string text)
    {
        MakeFifo(path);
        var writer = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
        writer.Write(Encoding.UTF8.GetBytes(text));
        writer.Flush();
        return writer;
    }

    private static void LiveWriterChecks(List<string> wrong)
    {
        var plain = OutsideTree("live-include", ("shared/keep.txt", "x"));
        using (LiveFifo(Path.Combine(plain, "shared/live.include"), TargetFile("VSTest")))
            CheckOutside(wrong, "live-fifo", plain);
        var named = OutsideTree("live-targets", ("shared/keep.txt", "x"));
        using (LiveFifo(Path.Combine(named, "shared/live.targets"), TargetFile("VSTest")))
            CheckOutside(wrong, "live-fifo-named-targets", named, NoFacts("shared/live.targets"));
    }

    private static void SpecialFileChecks(List<string> wrong)
    {
        var linked = OutsideTree("fifo-link", ("bin/keep.txt", "x"), ("shared/keep.txt", "x"));
        MakeFifo(Path.Combine(linked, "bin/pipe"));
        File.CreateSymbolicLink(Path.Combine(linked, "shared/linked.include"), "../bin/pipe");
        CheckOutside(wrong, "link-to-fifo", linked);
        var named = OutsideTree("fifo-targets", ("build/keep.txt", "x"));
        MakeFifo(Path.Combine(named, "build/blocked.targets"));
        CheckOutside(wrong, "fifo-named-targets", named, NoFacts("build/blocked.targets"));
        var device = OutsideTree("device-link", ("shared/keep.txt", "x"));
        File.CreateSymbolicLink(Path.Combine(device, "shared/device.include"), "/dev/zero");
        if (File.Exists("/dev/ptmx"))
            File.CreateSymbolicLink(Path.Combine(device, "shared/master.include"), "/dev/ptmx");
        CheckOutside(wrong, "link-to-device", device);
        var zero = OutsideTree("device-targets", ("shared/keep.txt", "x"));
        File.CreateSymbolicLink(Path.Combine(zero, "shared/zero.targets"), "/dev/zero");
        CheckOutside(wrong, "device-named-targets", zero, NoFacts("shared/zero.targets"));
    }

    private static void SizeChecks(List<string> wrong)
    {
        var over = TestExpectation.MaxScanLength + 1;
        CheckOutside(wrong, "oversized-targets", OutsideTree("over-targets",
            ("shared/over.targets", PaddedTarget(over))), NoFacts("shared/over.targets"));
        CheckOutside(wrong, "oversized-import",
            OutsideTree("over-include", ("shared/over.include", PaddedTarget(over))));
        CheckOutside(wrong, "exactly-the-bound", OutsideTree("exact",
            ("shared/exact.include", PaddedTarget(over - 1))), Outside("shared/exact.include"));
        CheckOutside(wrong, "oversized-text", OutsideTree("over-text", ("shared/big.txt", new string('x', (int)over))));
        CheckOutside(wrong, "empty-targets",
            OutsideTree("empty-targets", ("shared/empty.targets", "")), NoFacts("shared/empty.targets"));
        CheckOutside(wrong, "empty-import", OutsideTree("empty-include", ("shared/empty.include", "")));
    }

    private static void FilesOpenedChecks()
    {
        var wrong = new List<string>();
        SpecialFileChecks(wrong);
        LiveWriterChecks(wrong);
        SizeChecks(wrong);
        BoundedReadCheck(wrong);
        Require(wrong.Count == 0, "files opened by the scan: " + string.Join("; ", wrong));
        FifoMustNotHang();
        ReplacedFileMustNotHang();
        Pass("the scan opens each file once without blocking and reads a stream that can seek for at most the bound " +
            "plus one byte: a FIFO (also with a live writer), a link to one and a link to a device are never read " +
            "(discovery returns), an oversized, empty or unseekable .targets file is refused as unreadable, such a " +
            "file of another name is skipped, a file at the bound is scanned, and a path swapped to a FIFO during " +
            "repeated discoveries does not hang them (a timing guard: a pass proves no absence of the race)");
    }

    private static void ExpectRefusal(
        string label, string expected, params (string Project, string Xml, string? Assets)[] projects)
    {
        var (_, refused) = TestExpectation.Discover(ExpectationTree("expect-" + label, projects), "Linq.Lite.slnx");
        Require(refused.Contains(expected),
            $"discovery, {label}: expected [{expected}], got [{string.Join(" | ", refused)}]");
    }

    private static void RefusalChecks()
    {
        const string LibFacts = "runner: unit: cannot read the test-project facts of tests/Lib/Lib.csproj";
        const string NoName = "runner: unit: cannot tell the assembly name of test project tests/A/A.csproj";
        ExpectRefusal("no-restore-result", "runner: unit: no restore result for tests/Lib/Lib.csproj",
            ("Lib", PlainProject, null));
        ExpectRefusal("broken-restore-result", LibFacts, ("Lib", PlainProject, "{"));
        ExpectRefusal("broken-project", LibFacts, ("Lib", "<Project>", null));
        ExpectRefusal("computed-name", NoName, ("A", NamedProject("$(Root).A"), null));
        ExpectRefusal("conditional-name", NoName, ("A", NamedProject("B", " Condition=\"'$(X)' == ''\""), null));
        ExpectRefusal("same-name", "runner: unit: two test projects build Same.dll",
            ("A", NamedProject("Same"), null), ("B", NamedProject("Same"), null));
        Require(TestExpectation.Discover(FreshDirectory("expect-no-solution"), "Linq.Lite.slnx").Errors
            .Contains("runner: unit: cannot read Linq.Lite.slnx"), "a missing solution was not refused");
        Pass("test-project discovery refuses a missing or broken restore result, project or solution, a computed " +
            "or conditional assembly name and two test projects with one name");
    }

    private static void ExpectVerdict(
        string label, string[]? list, (int Executed, string Definitions)[] files, params string[] expected)
    {
        var lines = TestExpectation.Unexecuted(ExpectationResults("expect-" + label, list, files));
        Require(lines.SequenceEqual(expected),
            $"expectation, {label}: expected [{string.Join(" | ", expected)}], got [{string.Join(" | ", lines)}]");
    }

    private static void PerAssemblyChecks()
    {
        AttributionCases();
        SharedTrxCases();
        ListCases();
        Pass("per-assembly rule: all executed passes; a zero-test sibling, an assembly in no TRX, a TRX shared with " +
            "another assembly (listed or not) and a missing or empty list each fail naming the case");
    }

    private static void AttributionCases()
    {
        string[] both = [Alpha, Beta];
        var betaByCodeBase = "<UnitTest name=\"t\"><TestMethod codeBase=\"C:\\w\\BETA.TESTS.DLL\" /></UnitTest>";
        ExpectVerdict("all-executed", both, [(2, Definition(Alpha)), (1, betaByCodeBase)]);
        ExpectVerdict("zero-beside-running-sibling", both, [(5, Definition(Alpha)), (0, Definition(Beta))],
            NoResult(Beta));
        ExpectVerdict("named-by-no-trx", both, [(5, Definition(Alpha))], NoResult(Beta));
        ExpectVerdict("only-the-sibling-named", both, [(1, Definition(Alpha)), (1, Definition(Alpha))],
            NoResult(Beta));
    }

    private static void SharedTrxCases()
    {
        string[] both = [Alpha, Beta];
        var shared = $"runner: unit: run0.trx names more than one test assembly ({Alpha}, {Beta}): " +
            "its results cannot be attributed";
        var together = Definition(Alpha) + Definition(Beta);
        ExpectVerdict("shared-trx", both, [(1, together)], shared, NoResult(Alpha), NoResult(Beta));
        ExpectVerdict("shared-trx-beside-own-files", both,
            [(1, together), (1, Definition(Alpha)), (1, Definition(Beta))], shared);
        ExpectVerdict("shared-trx-with-nothing-executed", both,
            [(0, together), (1, Definition(Alpha)), (1, Definition(Beta))]);
    }

    private static void ListCases()
    {
        ExpectVerdict("unlisted-assembly-supplies-count",
            [Alpha],
            [(1, Definition(Alpha) + Definition("Lib.dll"))],
            NoResult(Alpha));
        ExpectVerdict("mixed-trx-beside-own-file", [Alpha],
            [(1, Definition(Alpha) + Definition("Lib.dll")), (1, Definition(Alpha))]);
        ExpectVerdict("list-missing", null, [(1, Definition(Alpha))], NoList);
        ExpectVerdict("list-empty", ["", " "], [(1, Definition(Alpha))], NoList);
    }

    private static (int Code, string Output) EngineVerdict(string tool, string label, string[]? list)
    {
        var directory = ExpectationResults("expect-engine-" + label, list, (1, Definition(Alpha)));
        File.WriteAllLines(Path.Combine(directory, "assemblies.txt"), [Alpha, Beta]);
        var argv = Core.ContainerArgv(Pin.ImageRef,
            [Core.Mount(directory, "/results", true), Core.Mount(tool, "/tool", true)],
            ["dotnet", "run", "/tool/RunnerTools.cs", "--", "verdict", "trx-verified"], true);
        return Exec(RealDocker, argv, stdin: "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1\n");
    }

    private static void ExpectationEngine()
    {
        var tool = ToolDirectory("expectation-tool");
        var control = EngineVerdict(tool, "control", [Alpha]);
        Require(control.Code == 0 && control.Output.Contains("Executed 1 tests; failed 0.", StringComparison.Ordinal),
            "verdict control with every listed assembly executed was rejected: " + control.Output);
        var uncredited = EngineVerdict(tool, "uncredited", [Alpha, Beta]);
        Require(uncredited.Code != 0 && uncredited.Output.Contains(NoResult(Beta), StringComparison.Ordinal),
            "the verdict accepted a listed assembly without an executed result: " +
            $"{uncredited.Code} {uncredited.Output}");
        var unlisted = EngineVerdict(tool, "no-list", null);
        Require(unlisted.Code != 0 && unlisted.Output.Contains(NoList, StringComparison.Ordinal),
            $"the verdict accepted results without a test assembly list: {unlisted.Code} {unlisted.Output}");
        Pass("hosted: the verdict container fails a listed test assembly without an executed result and a missing " +
            "list (control with every listed assembly executed passes)");
    }
}
