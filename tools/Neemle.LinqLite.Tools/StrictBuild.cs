using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace Neemle.LinqLite.Tools;

internal sealed class StrictBuild(string root, string work, Func<ProcessCall, ProcessResult> run)
{
    public const string Jit = "JIT";
    public const string Aot = "NativeAOT";

    public IReadOnlyList<StrictPair> Pairs(string version)
    {
        return [Pair(Jit, version), Pair(Aot, version)];
    }

    private static Dictionary<string, string> Variables(string runtime)
    {
        // A fixed generation 0 budget, so that the collections of two runs fall alike.
        Dictionary<string, string> variables = new()
        {
            ["DOTNET_gcConcurrent"] = "0",
            ["DOTNET_GCgen0size"] = "4000000",
        };
        if (runtime == Jit)
        {
            foreach (var pair in InstrBinaries.Untiered)
            {
                variables[pair.Key] = pair.Value;
            }
        }

        return variables;
    }

    private StrictPair Pair(string runtime, string version)
    {
        return new StrictPair(runtime, Publish(runtime, false, version), Publish(runtime, true, version));
    }

    private StrictBinary Publish(string runtime, bool enabled, string version)
    {
        var name = runtime + (enabled ? "-on" : "-off");
        var published = Path.Join(work, name, "pub");
        List<string> arguments =
        [
            "publish", Path.Join(root, StrictShapes.Folder), "-c", "Release",
            "--artifacts-path", Path.Join(work, name, "art"), "-o", published,
            $"-p:LinqLitePackageVersion={version}", $"-p:LinqLiteEnabled={(enabled ? "true" : "false")}",
        ];
        if (runtime == Aot)
        {
            arguments.AddRange(["-r", RuntimeInformation.RuntimeIdentifier, "-p:PublishAot=true"]);
        }

        var call = new ProcessCall("dotnet", arguments)
        {
            Variables = new Dictionary<string, string> { ["NUGET_PACKAGES"] = Path.Join(work, "packages") },
        };
        var result = run(call);
        var log = result.Output + result.Errors;
        if (result.ExitCode != 0)
        {
            throw new ToolFailure($"strict: publish of {name} failed with exit code {result.ExitCode}\n{log}");
        }

        var program = Path.Join(published, "Strict");
        IReadOnlyList<string> command = runtime == Aot ? [program] : ["dotnet", program + ".dll"];
        return new StrictBinary(command, Variables(runtime), log);
    }
}
