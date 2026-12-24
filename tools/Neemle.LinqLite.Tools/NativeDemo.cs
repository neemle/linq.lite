using System;
using System.Collections.Generic;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class NativeDemo(Func<ProcessCall, ProcessResult> run, TextWriter error)
{
    public void Measure(string binary, string errors, string label)
    {
        var call = new ProcessCall(Path.GetFullPath(binary), ["--measure"])
        {
            ClearVariables = true,
            Variables = new Dictionary<string, string> { ["DOTNET_gcConcurrent"] = "0" },
            ErrorFile = errors,
        };
        if (run(call).ExitCode != 0)
        {
            error.Write(File.Exists(errors) ? File.ReadAllText(errors) : "");
            throw new ToolFailure($"{label}: the demo run failed");
        }
    }
}
