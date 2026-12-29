using System;
using System.IO;
using Microsoft.Build.Framework;

namespace LinqLite.Build;

// Patches the compiled assembly in place, never a signed one; a chain it leaves is a low message, strict an error.
public sealed class QueryRewriteTask : ITask
{
    public const string LeftId = "LQL0101";

    public const string SignedId = "LQL0103";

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
        // Whatever stops the step leaves the queries on System.Linq, which only the strict mode makes a failure.
        catch (Exception e)
        {
            Report("The queries of " + Assembly + " stay on System.Linq: " + e.GetType().Name + ": " + e.Message);
            return !Strict;
        }
    }

    private bool Rewritten()
    {
        var image = File.ReadAllBytes(Assembly);
        var result = CallPatcher.PatchFrom(image,
            () => Symbols.Length > 0 && File.Exists(Symbols) ? File.ReadAllBytes(Symbols) : null);
        var left = false;
        var signed = false;
        foreach (var chain in result.Chains)
        {
            if (!chain.Applied)
            {
                left = true;
                signed |= chain.Reason == CallPatcher.SignedReason;
                Report("The query chain " + chain.Chain + " stays on System.Linq: " + chain.Reason);
            }
        }

        if (signed && !Strict)
        {
            Warn("The queries of " + Assembly + " stay on System.Linq: " + CallPatcher.SignedReason);
        }

        if (result.Changed)
        {
            File.WriteAllBytes(Assembly + Suffix, result.Image);
            File.Replace(Assembly + Suffix, Assembly, null);
        }

        return !(Strict && left);
    }

    private void Warn(string message) => BuildEngine.LogWarningEvent(
        new BuildWarningEventArgs(Sender, SignedId, Assembly, 0, 0, 0, 0, message, null, Sender));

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
