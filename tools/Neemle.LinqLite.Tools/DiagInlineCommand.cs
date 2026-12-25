using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Neemle.LinqLite.Tools;

// TEMPORARY, spike/inline-lambdas: instructions per call of samples/InlineSpike with System.Linq, with the generated
// loop calling the delegate, with the body written into it, and of the hand-written loop. Never merged.
internal sealed class DiagInlineCommand : ICommand
{
    private const string Project = "samples/InlineSpike/InlineSpike.csproj";
    private const string Version = "0.1.0-preview";
    private const string Linq = "linq";
    private const string Delegated = "delegate";
    private const string Inlined = "inlined";
    private const string Hand = "hand";
    private const string Jit = "jit";
    private const string Profiled = "jit-pgo";
    private const string Aot = "aot";

    private static readonly string[] Rows =
    [
        "array-where-count", "array-select-sum", "array-where-select-sum", "array-select-toarray",
        "array-where-select-toarray", "list-where-count", "list-where-select-sum", "list-select-tolist",
        "class-where-select-sum",
    ];

    private static readonly (int Size, int Calls, int Warmup)[] Sizes =
        [(0, 20000, 200), (1, 20000, 200), (8, 10000, 200), (100, 2000, 200), (10000, 100, 50)];

    private static readonly HashSet<string> WithoutHand = ["array-where-select-toarray", "list-select-tolist"];

    public string Name => "diag-inline";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ToolUsage("usage: diag-inline <out dir> <leg>/<legs>");
        }

        var parts = args[1].Split('/').Select(part => int.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        var folder = Directory.CreateDirectory(args[0]).FullName;
        var root = RepoRoot.Find();
        foreach (var variant in new[] { Linq, Delegated, Inlined })
        {
            Publish(root, folder, variant, false);
            Publish(root, folder, variant, true);
        }

        var rows = Rows.Where((_, at) => at % parts[1] == parts[0]).ToList();
        var table = string.Concat(rows.Select(row => Table(folder, row)));
        File.WriteAllText(Path.Join(folder, "table." + parts[0] + ".md"), table);
        StepSummary.Publish(table);
        DiagFrameProfile.Run(folder, rows);
        return 0;
    }

    private static void Publish(string root, string folder, string variant, bool native)
    {
        var name = variant + (native ? "-" + Aot : "-" + Jit);
        var built = Path.Join(folder, "build", name);
        List<string> arguments =
        [
            "publish", Path.Join(root, Project), "-c", "Release", "--artifacts-path", built,
            "-o", Path.Join(folder, "pub", name), "-p:LinqLitePackageVersion=" + Version,
            "-p:EmitCompilerGeneratedFiles=true", "-p:LinqLiteEnabled=" + (variant == Linq ? "false" : "true"),
            "-p:LinqLiteInlineLambdas=" + (variant == Inlined ? "true" : "false"),
        ];
        if (native)
        {
            arguments.AddRange(["-r", RuntimeInformation.RuntimeIdentifier, "-p:PublishAot=true"]);
        }

        if (ProcessRunner.Inherit("dotnet", arguments) != 0)
        {
            throw new ToolFailure("diag-inline: publish failed for " + name);
        }

        Require(built, variant);
    }

    // A variant that silently kept another code path would make the table say nothing.
    private static void Require(string built, string variant)
    {
        var generated = Directory.GetFiles(built, "*.g.cs", SearchOption.AllDirectories)
            .Select(File.ReadAllText)
            .ToList();
        var intercepts = generated.Any(text => text.Contains("[InterceptsLocation(", StringComparison.Ordinal));
        var inlines = generated.Any(text => text.Contains("inlined0", StringComparison.Ordinal));
        if (intercepts != (variant != Linq) || inlines != (variant == Inlined))
        {
            throw new ToolFailure($"diag-inline: {variant} intercepts={intercepts} inlines={inlines}");
        }
    }

    private static string Table(string folder, string row)
    {
        var points = (from runtime in new[] { Jit, Aot, Profiled }
                      from size in Sizes
                      from variant in new[] { Linq, Delegated, Inlined, Hand }
                      where variant != Hand || !WithoutHand.Contains(row)
                      select (Runtime: runtime, Size: size, Variant: variant)).ToList();
        // Tiered compilation works on threads of its own: those runs take the machine one at a time.
        var measured = ParallelOrdered.Map(
                points.Where(point => point.Runtime != Profiled).ToList(),
                Environment.ProcessorCount,
                (point, _) => (Point: point, Figure: Measure(folder, row, point)))
            .Concat(points.Where(point => point.Runtime == Profiled)
                .Select(point => (Point: point, Figure: Measure(folder, row, point))))
            .ToDictionary(one => (one.Point.Runtime, one.Point.Size.Size, one.Point.Variant), one => one.Figure);
        var lines = from runtime in new[] { Jit, Aot, Profiled }
                    from size in Sizes
                    select Line(measured, runtime, size.Size);
        return "### " + row + ", " + RuntimeInformation.RuntimeIdentifier + ", instructions per call\n\n"
            + "| runtime | n | System.Linq | delegate | inlined | hand | inlined - delegate | inlined - linq "
            + "| frame (inlined - hand) | bytes linq / delegate / inlined |\n"
            + "|---|---|---|---|---|---|---|---|---|---|\n" + string.Concat(lines) + "\n";
    }

    private static string Line(
        Dictionary<(string, int, string), (double Ir, string Bytes)> measured,
        string runtime,
        int size)
    {
        var linq = measured[(runtime, size, Linq)];
        var delegated = measured[(runtime, size, Delegated)];
        var inlined = measured[(runtime, size, Inlined)];
        var floor = measured.TryGetValue((runtime, size, Hand), out var hand) ? hand.Ir : double.NaN;
        string[] cells =
        [
            runtime, size.ToString(CultureInfo.InvariantCulture), Number(linq.Ir), Number(delegated.Ir),
            Number(inlined.Ir), Number(floor), Number(inlined.Ir - delegated.Ir), Number(inlined.Ir - linq.Ir),
            Number(inlined.Ir - floor), linq.Bytes + " / " + delegated.Bytes + " / " + inlined.Bytes,
        ];
        return "| " + string.Join(" | ", cells) + " |\n";
    }

    private static string Number(double value) =>
        double.IsNaN(value) ? "n/a" : value.ToString("F1", CultureInfo.InvariantCulture);

    private static (double Ir, string Bytes) Measure(
        string folder,
        string row,
        (string Runtime, (int Size, int Calls, int Warmup) Size, string Variant) point)
    {
        var first = Count(folder, row, point, point.Size.Calls);
        var second = Count(folder, row, point, point.Size.Calls * 2);
        var fields = second.Output.Trim().Split(' ');
        if (fields.Length != 2)
        {
            throw new ToolFailure($"diag-inline: {row} {point.Variant} printed {second.Output}");
        }

        return ((second.Ir - first.Ir) / (double)point.Size.Calls, fields[1]);
    }

    private static Counted Count(
        string folder,
        string row,
        (string Runtime, (int Size, int Calls, int Warmup) Size, string Variant) point,
        int calls)
    {
        var build = (point.Variant == Hand ? Linq : point.Variant) + "-" + (point.Runtime == Aot ? Aot : Jit);
        var program = Path.Join(folder, "pub", build, "InlineSpike");
        List<string> command = point.Runtime == Aot ? [program] : ["dotnet", program + ".dll"];
        var warmup = point.Runtime == Profiled ? point.Size.Warmup : 1;
        command.AddRange(
        [
            row, point.Size.Size.ToString(CultureInfo.InvariantCulture), calls.ToString(CultureInfo.InvariantCulture),
            warmup.ToString(CultureInfo.InvariantCulture), point.Variant == Hand ? Hand : "chain",
        ]);
        Dictionary<string, string> variables = new() { ["DOTNET_gcConcurrent"] = "0" };
        if (point.Runtime == Jit)
        {
            variables["DOTNET_TieredCompilation"] = "0";
            variables["DOTNET_TieredPGO"] = "0";
            variables["DOTNET_ReadyToRun"] = "0";
        }

        var directory = Path.Join(
            folder,
            "runs",
            string.Join('.', row, point.Runtime, point.Variant, point.Size.Size, calls));
        return CachegrindRun.Count(directory, command, variables);
    }
}
