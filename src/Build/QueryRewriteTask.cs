using System;
using System.IO;
using Microsoft.Build.Framework;

namespace LinqLite.Build;

// Patches the compiled assembly in place; a chain it leaves is a low message, or an error under the strict mode.
public sealed class QueryRewriteTask : ITask
{
    public const string LeftId = "LQL0101";

    private const string Sender = "LinqLite";

    private const string Suffix = ".linqlite.tmp";

    public IBuildEngine BuildEngine { get; set; } = null!;

    public ITaskHost HostObject { get; set; } = null!;

    [Required]
    public string Assembly { get; set; } = string.Empty;

    public string Symbols { get; set; } = string.Empty;

    public bool Strict { get; set; }

    public bool Execute()
    {
        try
        {
            return Rewritten();
        }
        catch (Exception e) when (e is IOException or BadImageFormatException or UnauthorizedAccessException)
        {
            Report("The queries of " + Assembly + " stay on System.Linq: " + e.Message);
            return !Strict;
        }
    }

    private bool Rewritten()
    {
        var symbols = Symbols.Length > 0 && File.Exists(Symbols) ? File.ReadAllBytes(Symbols) : null;
        var result = CallPatcher.Patch(File.ReadAllBytes(Assembly), symbols);
        var left = false;
        foreach (var chain in result.Chains)
        {
            if (!chain.Applied)
            {
                left = true;
                Report("The query chain " + chain.Chain + " stays on System.Linq: " + chain.Reason);
            }
        }

        if (result.Changed)
        {
            File.WriteAllBytes(Assembly + Suffix, result.Image);
            File.Replace(Assembly + Suffix, Assembly, null);
        }

        return !(Strict && left);
    }

    private void Report(string message)
    {
        if (Strict)
        {
            BuildEngine.LogErrorEvent(
                new BuildErrorEventArgs(Sender, LeftId, Assembly, 0, 0, 0, 0, message, null, Sender));
        }
        else
        {
            BuildEngine.LogMessageEvent(new BuildMessageEventArgs(message, null, Sender, MessageImportance.Low));
        }
    }
}
